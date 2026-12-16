using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Zeiterfassung.Core;

namespace Zeiterfassung.App;

record IntervalRow(WorkInterval Src, string Start, string End, string Gross, string Break, string Net, string Note, bool IsOpen = false);
record BreakRow(BreakEntry Src, string Start, string End, string Duration, string Note);
record ReportRow(DateOnly Date, bool IsMonth, string Label, string Intervals, string Gross, string Break, string Source, string Net);

public partial class MainWindow : Window
{
    AppSettings _settings;
    SqlStore _store;
    DateOnly _day = DateOnly.FromDateTime(DateTime.Today);
    Period _period = Period.Of(PeriodKind.Month, DateOnly.FromDateTime(DateTime.Today));
    List<WorkInterval> _nearIntervals = [];
    List<BreakEntry> _dayBreaks = [];
    UpdateRelease? _update;
    WorkInterval? _editW;
    OpenStamp? _open;        // offene „Kommt“-Buchung (höchstens eine)
    bool _editOpen;          // Formular bearbeitet gerade die offene Buchung
    BreakEntry? _editB;
    TextBox? _popupBox;

    static string Dur(int m) => TimeInput.FormatDuration(m);
    static string Hm(TimeOnly t) => TimeInput.FormatTime(t);
    static string Hours(int m) => $"= {(m / 60.0).ToString("0.00", Period.German)} Std.";
    /// <summary>Farbe als dynamische Ressource binden, damit sie beim Umschalten hell/dunkel mitwechselt.</summary>
    static void Paint(Control c, AvaloniaProperty p, string key) => c.Bind(p, c.GetResourceObservable(key));

    // Für den XAML-Designer/-Loader nötig
    public MainWindow() : this(new AppSettings(), null!, false) { }

    public MainWindow(AppSettings settings, SqlStore store, bool temporaryLocal)
    {
        _settings = settings;
        _store = store;
        InitializeComponent();
        UpdateStoreInfo(temporaryLocal);
        VersionText.Text = $"Version {typeof(MainWindow).Assembly.GetName().Version?.ToString(3)}";
        PasswordHint.Text = OperatingSystem.IsWindows()
            ? "Das Passwort wird mit Windows-Datenschutz (DPAPI) verschlüsselt und kann nur von deinem Windows-Benutzer entschlüsselt werden."
            : "Das Passwort wird in settings.json gespeichert, die nur für deinen Benutzer lesbar ist (Dateirechte 600).";
        foreach (var box in new[] { WStart, WEnd, BStart, BEnd })
        {
            box.LostFocus += (_, _) => CompleteTime(box);
            box.TextChanged += (_, _) => { if (_popupBox == box) HideTimeError(); };
        }
        // Popup folgt dem Fenster nicht – beim Verschieben/Verlassen schließen
        PositionChanged += (_, _) => HideTimeError();
        Deactivated += (_, _) => HideTimeError();
        if (store is null) return;
        DayPicker.SelectedDate = _day.ToDateTime(TimeOnly.MinValue);
        PeriodPicker.SelectedDate = DateTime.Today;
        PeriodKindBox.SelectedIndex = (int)PeriodKind.Month;
        LoadSettingsForm();
        DarkSwitch.IsChecked = settings.DarkMode;
        Updater.CleanUp();
        Opened += async (_, _) => await RemindMissingGeht();
        if (settings.CheckForUpdates) Opened += async (_, _) => await CheckForUpdate(manual: false);
    }

    void DarkSwitch_Changed(object? sender, RoutedEventArgs e)
    {
        var dark = DarkSwitch.IsChecked == true;
        App.ApplyTheme(dark);
        if (_settings.DarkMode == dark) return;
        _settings.DarkMode = dark;
        Try(() => _settings.Save());
    }

    // ---------- Updates ----------

    async Task CheckForUpdate(bool manual)
    {
        try
        {
            _update = await Updater.CheckAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            if (manual) SetMsg(UpdateMsg, $"Keine Verbindung zu GitHub: {ex.Message}", "Error");
            return; // beim Start still: offline ist kein Fehler
        }
        if (_update is null)
        {
            if (manual) SetMsg(UpdateMsg, $"Du hast die neueste Version ({Updater.Current}).", "Accent");
            return;
        }
        UpdateTitle.Text = $"Version {_update.Version} ist verfügbar (installiert: {Updater.Current}).";
        UpdateStatus.IsVisible = false;
        UpdateBtn.IsEnabled = true;
        UpdateCard.IsVisible = true;
        if (manual) SetMsg(UpdateMsg, $"Version {_update.Version} ist verfügbar – siehe Hinweis links.", "Accent");
    }

    static void SetMsg(TextBlock t, string text, string brush)
    {
        t.Text = text;
        Paint(t, TextBlock.ForegroundProperty, brush);
    }

    async void UpdateCheck_Click(object? sender, RoutedEventArgs e)
    {
        SetMsg(UpdateMsg, "Suche …", "Muted");
        await CheckForUpdate(manual: true);
    }

    void CheckUpdates_Changed(object? sender, RoutedEventArgs e)
    {
        if (_store is null || CheckUpdatesBox.IsChecked == _settings.CheckForUpdates) return;
        _settings.CheckForUpdates = CheckUpdatesBox.IsChecked == true;
        _settings.Save();
    }

    void UpdateLater_Click(object? sender, RoutedEventArgs e) => UpdateCard.IsVisible = false;

    async void UpdateNotes_Click(object? sender, RoutedEventArgs e)
    {
        if (_update is { PageUrl.Length: > 0 }) await Launcher.LaunchUriAsync(new Uri(_update.PageUrl));
    }

    async void UpdateInstall_Click(object? sender, RoutedEventArgs e)
    {
        if (_update is not { } u) return;
        if (!await Confirm($"Version {u.Version} herunterladen und installieren?\n\nVorher wird eine Sicherung deiner Daten im Ordner „Sicherungen“ angelegt. "
                           + "Danach startet die App neu." + (Updater.Package == UpdatePackage.LinuxDeb ? "\n\nFür die Installation fragt Linux nach deinem Passwort." : ""),
                           "Update installieren"))
            return;
        if (!Try(() => AutoBackup(_store, "vor-Update"))) return;

        UpdateBtn.IsEnabled = false;
        UpdateStatus.IsVisible = true;
        SetMsg(UpdateStatus, "Wird heruntergeladen und installiert …", "Muted");
        try
        {
            var (restart, debFile) = await Updater.InstallAsync(u);
            if (restart)
            {
                Close();
                return;
            }
            SetMsg(UpdateStatus, $"Bitte das Paket mit der Softwareverwaltung installieren:\n{debFile}", "Warn");
            await Launcher.LaunchFileInfoAsync(new FileInfo(debFile));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            UpdateBtn.IsEnabled = true;
            SetMsg(UpdateStatus, ex is UnauthorizedAccessException
                ? "Keine Schreibrechte im Programmordner. Bitte die neue Version über „Was ist neu?“ herunterladen."
                : $"Update fehlgeschlagen: {ex.Message}", "Error");
        }
    }

    // ---------- Speicher ----------

    /// <summary>Öffnet den eingestellten Speicher. Ist MariaDB nicht erreichbar, kann lokal weitergearbeitet werden. null = App beenden.</summary>
    public static async Task<(SqlStore Store, bool TemporaryLocal)?> OpenStore(AppSettings settings)
    {
        if (settings.UseMariaDb)
        {
            try { return (SqlStore.MariaDb(settings.MariaDbConnectionString()), false); }
            catch (Exception ex)
            {
                if (!await Dialogs.Confirm(null, $"Die MariaDB-Datenbank ist nicht erreichbar:\n{ex.Message}\n\n"
                        + "Ja = vorübergehend LOKAL weiterarbeiten (neue Einträge landen in der lokalen Datei, nicht in MariaDB).\n"
                        + "Nein = App beenden.", "Zeiterfassung – Datenbank nicht erreichbar"))
                    return null;
            }
        }
        try
        {
            Directory.CreateDirectory(AppSettings.Folder);
            return (SqlStore.Sqlite(AppSettings.LocalDbPath), settings.UseMariaDb);
        }
        catch (Exception ex)
        {
            await Dialogs.Message(null, $"Die lokale Datendatei kann nicht geöffnet werden:\n{AppSettings.LocalDbPath}\n\n{ex.Message}",
                "Zeiterfassung", Dialogs.Kind.Error);
            return null;
        }
    }

    void UpdateStoreInfo(bool temporaryLocal = false) =>
        StoreInfo.Text = temporaryLocal ? "Speicher: LOKAL (MariaDB nicht erreichbar)" : _settings.UseMariaDb ? $"Speicher: MariaDB\n{_settings.DbHost}/{_settings.DbName}" : "Speicher: lokal";

    /// <summary>Führt eine Datenbankaktion aus und zeigt Fehler verständlich an, statt abzustürzen.</summary>
    bool Try(Action a)
    {
        try { a(); return true; }
        catch (Exception ex)
        {
            _ = Dialogs.Message(this, $"Die Aktion konnte nicht ausgeführt werden:\n{ex.Message}", "Zeiterfassung", Dialogs.Kind.Error);
            return false;
        }
    }

    Task<bool> Confirm(string text, string title = "Bitte bestätigen") => Dialogs.Confirm(this, text, title);

    // ---------- Navigation ----------

    void Nav_Changed(object? sender, RoutedEventArgs e)
    {
        if (DayView is null || ReportView is null || DataView is null) return;
        // Auch beim Abwählen neu setzen: Der neue Knopf meldet sich, bevor der alte abgewählt ist.
        DayView.IsVisible = NavDay.IsChecked == true;
        ReportView.IsVisible = NavReport.IsChecked == true;
        DataView.IsVisible = NavData.IsChecked == true;
        if (sender is not RadioButton { IsChecked: true } || _store is null) return;
        HideTimeError();
        if (NavDay.IsChecked == true) RefreshDay();
        if (NavReport.IsChecked == true) RefreshReport();
        if (NavData.IsChecked == true) LoadSettingsForm();
    }

    // ---------- Erfassen ----------

    void DayPicker_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (DayPicker.SelectedDate is not { } d || _store is null) return;
        _day = DateOnly.FromDateTime(d);
        ResetIntervalForm();
        ResetBreakForm();
        RefreshDay();
    }

    void DayPrev_Click(object? sender, RoutedEventArgs e) => DayPicker.SelectedDate = _day.AddDays(-1).ToDateTime(TimeOnly.MinValue);
    void DayNext_Click(object? sender, RoutedEventArgs e) => DayPicker.SelectedDate = _day.AddDays(1).ToDateTime(TimeOnly.MinValue);
    void DayToday_Click(object? sender, RoutedEventArgs e) => DayPicker.SelectedDate = DateTime.Today;

    void RefreshDay()
    {
        List<BreakEntry> breaks = [];
        if (!Try(() => (_nearIntervals, breaks) = _store.Load(_day.AddDays(-1), _day.AddDays(1)))) return;
        _dayBreaks = breaks.Where(b => b.Date == _day).ToList();
        if (!Try(() => _open = _store.LoadOpen())) return;
        UpdateStampStatus();
        var d = TimeCalculator.CalculateDay(_day, _nearIntervals, _dayBreaks, _settings.Rules);
        var r = _settings.Rules;

        DayTitle.Text = _day.ToString("dddd, d. MMMM yyyy", Period.German);
        var rows = d.Intervals.Select(i => new IntervalRow(i.Interval, Hm(i.Interval.Start),
            Hm(i.Interval.End) + (i.EndsNextDay ? " (+1 Tag)" : ""), Dur(i.GrossMinutes),
            i.BreakMinutes == 0 ? "–" : Dur(i.BreakMinutes) + (i.DefaultBreakApplied ? " (Standard)" : " (erfasst)"),
            Dur(i.NetMinutes), i.Interval.Note)).ToList();
        if (_open is { } o && o.Date == _day)
            rows.Add(new IntervalRow(new WorkInterval(0, o.Date, o.Start, o.Start, o.Note), Hm(o.Start), "offen", "–", "–", "–", o.Note, IsOpen: true));
        IntervalGrid.ItemsSource = rows;
        BreakGrid.ItemsSource = d.Breaks.Select(b => new BreakRow(b, Hm(b.Start), Hm(b.End), Dur(TimeCalculator.Minutes(b.Start, b.End)), b.Note)).ToList();

        DayGross.Text = Dur(d.GrossMinutes);
        DayBreak.Text = Dur(d.DeductedMinutes);
        DayNet.Text = Dur(d.NetMinutes);
        DayNetHours.Text = Hours(d.NetMinutes);

        var (text, fg, bg) = d.Source switch
        {
            BreakSource.Manual => ("Erfasste Pause" + (d.GapMinutes > 0 ? $" + Unterbrechung {Dur(d.GapMinutes)}" : ""), "Accent", "AccentSoft"),
            BreakSource.Gap => ($"Unterbrechung {Dur(d.GapMinutes)} zwischen Intervallen – keine Standardpause", "Info", "InfoSoft"),
            BreakSource.Default => ($"Standardpause {d.DefaultBreakMinutes} min – keine Pause ab {r.DefaultBreakMinutes} min erfasst"
                                    + (d.ManualBreakMinutes > 0 ? $" (+ {Dur(d.ManualBreakMinutes)} kurze Pausen)" : ""), "Warn", "WarnSoft"),
            _ => (d.GrossMinutes == 0 ? "Noch keine Einträge" : "Keine Pause (Tag unter der Schwelle)", "Muted", "Bg"),
        };
        DayBreakBadgeText.Text = text;
        Paint(DayBreakBadgeText, TextBlock.ForegroundProperty, fg);
        Paint(DayBreakBadge, Border.BackgroundProperty, bg);
        var warnings = d.Warnings.ToList();
        if (_open is { } op && op.Date == _day)
            warnings.Add($"Kommt um {Hm(op.Start)} ohne Geht – zählt erst nach der Geht-Buchung zur Arbeitszeit.");
        DayWarnings.Text = string.Join("\n", warnings.Select(w => "⚠ " + w));

        BreakRuleHint.Text = $"Eine Pause muss mindestens {r.DefaultBreakMinutes} min dauern; kürzere Pausen nur zusätzlich. "
            + $"Ohne Pause oder Lücke ab {r.DefaultBreakMinutes} min werden {r.DefaultBreakMinutes} min Standardpause abgezogen"
            + (r.DefaultThresholdMinutes > 0 ? $" (erst ab {Dur(r.DefaultThresholdMinutes)} Std. brutto)" : "")
            + ". Pausen nach Mitternacht beim Tag des Schichtbeginns eintragen.";
    }

    void ResetIntervalForm()
    {
        _editW = null;
        _editOpen = false;
        HideTimeError();
        WStart.Text = WEnd.Text = WNote.Text = WError.Text = "";
        WSaveBtn.Content = "Intervall hinzufügen";
        WCancel.IsVisible = false;
        WDelete.IsEnabled = false;
        IntervalGrid.SelectedItem = null;
    }

    void IntervalGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (IntervalGrid.SelectedItem is not IntervalRow row) return;
        _editOpen = row.IsOpen;
        _editW = row.IsOpen ? null : row.Src;
        WStart.Text = Hm(row.Src.Start);
        WEnd.Text = row.IsOpen ? "" : Hm(row.Src.End);
        WNote.Text = row.Src.Note;
        WError.Text = "";
        WSaveBtn.Content = "Änderung speichern";
        WCancel.IsVisible = true;
        WDelete.IsEnabled = true;
    }

    /// <summary>Leere Felder bleiben ohne Meldung; gültige werden ergänzt („8“ → „08:00“), ungültige zeigen das Fehler-Popup.</summary>
    void CompleteTime(TextBox box)
    {
        if ((box.Text ?? "").Trim().Length == 0) return;
        if (TimeInput.TryParse(box.Text, out var t, out var err)) box.Text = Hm(t);
        else ShowTimeError(box, err);
    }

    void ShowTimeError(TextBox box, string message)
    {
        HideTimeError();
        _popupBox = box;
        TimePopupText.Text = message;
        TimePopup.PlacementTarget = box;
        TimePopup.IsOpen = true;
        box.Classes.Add("invalid");
        AutomationProperties.SetHelpText(box, message);
    }

    void HideTimeError()
    {
        if (_popupBox is { } old)
        {
            old.Classes.Remove("invalid");
            old.ClearValue(AutomationProperties.HelpTextProperty);
        }
        _popupBox = null;
        TimePopup.IsOpen = false;
    }

    /// <summary>Liest eine Uhrzeit aus dem Feld; bei Fehler Popup am Feld und Fokus dorthin.</summary>
    bool ReadTime(TextBox box, out TimeOnly time)
    {
        if (TimeInput.TryParse(box.Text, out time, out var err)) return true;
        box.Focus();
        ShowTimeError(box, err);
        return false;
    }

    void Now_Click(object? sender, RoutedEventArgs e)
    {
        var box = (sender as Button)?.Tag as string == "start" ? WStart : WEnd;
        box.Text = DateTime.Now.ToString("HH:mm");
    }

    // ---------- Kommt / Geht ----------

    static string StampText(OpenStamp o) => $"{o.Date.ToString("ddd, dd.MM.yyyy", Period.German)} um {Hm(o.Start)}";

    static DateTime NowMinute()
    {
        var n = DateTime.Now;
        return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, 0);
    }

    void UpdateStampStatus()
    {
        var overdue = _open?.IsOverdue(DateTime.Now) == true;
        StampStatus.Text = _open is { } o
            ? (overdue ? $"Geht fehlt! Kommt am {StampText(o)}" : $"Anwesend seit {StampText(o)}")
            : "Abwesend";
        Paint(StampStatus, TextBlock.ForegroundProperty, overdue ? "Error" : _open is null ? "Muted" : "Accent");
    }

    void ShowDay(DateOnly day)
    {
        if (_day == day) RefreshDay();
        else DayPicker.SelectedDate = day.ToDateTime(TimeOnly.MinValue);
    }

    /// <summary>Wechselt zum Tag der offenen Buchung und lädt sie ins Formular, damit das Ende nachgetragen werden kann.</summary>
    void EditOpenStamp(OpenStamp o)
    {
        NavDay.IsChecked = true;
        ShowDay(o.Date);
        IntervalGrid.SelectedItem = (IntervalGrid.ItemsSource as IEnumerable<IntervalRow>)?.FirstOrDefault(r => r.IsOpen);
        WEnd.Focus();
    }

    async Task RemindMissingGeht()
    {
        if (!Try(() => _open = _store.LoadOpen()) || _open is not { } o || !o.IsOverdue(DateTime.Now)) return;
        await Dialogs.Message(this, $"Es fehlt eine Geht-Buchung: Kommt wurde am {StampText(o)} gebucht, Geht nicht.\n\n"
            + "Bitte trage unter „Ende“ ein, wann du gegangen bist, und speichere.", "Geht-Buchung fehlt", Dialogs.Kind.Warning);
        EditOpenStamp(o);
    }

    async void Kommt_Click(object? sender, RoutedEventArgs e)
    {
        if (!Try(() => _open = _store.LoadOpen())) return;
        if (_open is { } o)
        {
            await Dialogs.Message(this, $"Du bist bereits seit {StampText(o)} anwesend. Buche zuerst „Geht“.", "Kommt nicht möglich", Dialogs.Kind.Warning);
            return;
        }
        var now = NowMinute();
        var stamp = new OpenStamp(DateOnly.FromDateTime(now), TimeOnly.FromDateTime(now));
        List<WorkInterval> near = [];
        if (!Try(() => near = _store.Load(stamp.Date.AddDays(-1), stamp.Date).Intervals)) return;
        if (EntryValidator.ValidateClockIn(stamp, near) is { } msg)
        {
            await Dialogs.Message(this, msg, "Kommt nicht möglich", Dialogs.Kind.Warning);
            return;
        }
        if (!Try(() => _store.SaveOpen(stamp))) return;
        ShowDay(stamp.Date);
    }

    async void Geht_Click(object? sender, RoutedEventArgs e)
    {
        if (!Try(() => _open = _store.LoadOpen())) return;
        if (_open is not { } o)
        {
            await Dialogs.Message(this, "Es gibt keine offene Kommt-Buchung. Buche zuerst „Kommt“ oder trage das Intervall unten mit Beginn und Ende ein.",
                "Geht nicht möglich", Dialogs.Kind.Warning);
            return;
        }
        var now = NowMinute();
        if (o.CloseAt(now) is not { } w)
        {
            await Dialogs.Message(this, $"Die Kommt-Buchung vom {StampText(o)} liegt 24 Stunden oder länger zurück. Bitte trage das Ende von Hand ein.",
                "Geht von Hand eintragen", Dialogs.Kind.Warning);
            EditOpenStamp(o);
            return;
        }
        List<WorkInterval> near = [];
        if (!Try(() => near = _store.Load(o.Date.AddDays(-1), o.Date.AddDays(1)).Intervals)) return;
        if (EntryValidator.ValidateInterval(w, near) is { } msg)
        {
            await Dialogs.Message(this, msg + "\n\nBitte das Ende von Hand eintragen.", "Geht nicht möglich", Dialogs.Kind.Warning);
            EditOpenStamp(o);
            return;
        }
        var mins = TimeCalculator.Minutes(w.Start, w.End);
        if (o.IsOverdue(now) && !await Confirm($"Kommt war am {StampText(o)}. Mit Geht jetzt wären das {Dur(mins)} Std.\n\n"
                                               + "Stimmt das? Mit „Nein“ kannst du das Ende von Hand eintragen."))
        {
            EditOpenStamp(o);
            return;
        }
        if (!Try(() => _store.CloseOpen(w))) return;
        ResetIntervalForm();
        ShowDay(o.Date);
    }

    void IntervalForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) IntervalSave_Click(sender, e);
        if (e.Key == Key.Escape) ResetIntervalForm();
    }

    void IntervalCancel_Click(object? sender, RoutedEventArgs e) => ResetIntervalForm();

    async void IntervalSave_Click(object? sender, RoutedEventArgs e)
    {
        WError.Text = "";
        if (!ReadTime(WStart, out var s)) return;
        var note = (WNote.Text ?? "").Trim();

        // Nur Beginn = „Kommt“ buchen, Geht folgt später
        if (string.IsNullOrWhiteSpace(WEnd.Text))
        {
            if (_editW is not null) { WError.Text = "Ein gespeichertes Intervall braucht ein Ende."; return; }
            if (_open is { } other && !_editOpen)
            {
                WError.Text = $"Es gibt schon eine offene Kommt-Buchung ({StampText(other)}). Bitte dort zuerst das Ende eintragen.";
                return;
            }
            var o = new OpenStamp(_day, s, note);
            if (EntryValidator.ValidateClockIn(o, _nearIntervals) is { } m) { WError.Text = m; return; }
            if (!Try(() => _store.SaveOpen(o))) return;
            ResetIntervalForm();
            RefreshDay();
            return;
        }
        if (!ReadTime(WEnd, out var en)) return;

        var c = new WorkInterval(_editW?.Id ?? 0, _day, s, en, note);
        if (EntryValidator.ValidateInterval(c, _nearIntervals) is { } msg) { WError.Text = msg; return; }

        var mins = TimeCalculator.Minutes(s, en);
        if (mins > 12 * 60 && !await Confirm($"Das Intervall {Hm(s)}–{Hm(en)} dauert {Dur(mins)} Std.{(en <= s ? " und endet am Folgetag" : "")}.\n\nIst das richtig?"))
            return;

        var closing = _editOpen;
        if (!Try(() => { if (closing) _store.CloseOpen(c); else _store.Save(c); })) return;
        ResetIntervalForm();
        RefreshDay();
        WStart.Focus();
    }

    async void IntervalDelete_Click(object? sender, RoutedEventArgs e)
    {
        if (_editOpen && _open is { } o)
        {
            if (!await Confirm($"Offene Kommt-Buchung {StampText(o)} löschen?")) return;
            Try(() => _store.SaveOpen(null));
            ResetIntervalForm();
            RefreshDay();
            return;
        }
        if (_editW is not { } w) return;
        var span = TimeCalculator.Span(w.Start, w.End);
        var inside = _dayBreaks.Where(b => TimeCalculator.BreakOverlap(span, b.Start, b.End) > 0).ToList();
        if (!await Confirm($"Intervall {Hm(w.Start)}–{Hm(w.End)} am {w.Date:dd.MM.yyyy} löschen?"
                           + (inside.Count > 0 ? $"\n\nDarin liegende Pausen ({inside.Count}) werden ebenfalls gelöscht." : "")))
            return;
        Try(() =>
        {
            foreach (var b in inside) _store.DeleteBreak(b.Id);
            _store.DeleteInterval(w.Id);
        });
        ResetIntervalForm();
        ResetBreakForm();
        RefreshDay();
    }

    void ResetBreakForm()
    {
        _editB = null;
        HideTimeError();
        BStart.Text = BEnd.Text = BNote.Text = BError.Text = "";
        BSaveBtn.Content = "Pause hinzufügen";
        BCancel.IsVisible = false;
        BDelete.IsEnabled = false;
        BreakGrid.SelectedItem = null;
    }

    void BreakGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (BreakGrid.SelectedItem is not BreakRow row) return;
        _editB = row.Src;
        BStart.Text = Hm(row.Src.Start);
        BEnd.Text = Hm(row.Src.End);
        BNote.Text = row.Src.Note;
        BError.Text = "";
        BSaveBtn.Content = "Änderung speichern";
        BCancel.IsVisible = true;
        BDelete.IsEnabled = true;
    }

    void BreakForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) BreakSave_Click(sender, e);
        if (e.Key == Key.Escape) ResetBreakForm();
    }

    void BreakCancel_Click(object? sender, RoutedEventArgs e) => ResetBreakForm();

    void BreakSave_Click(object? sender, RoutedEventArgs e)
    {
        BError.Text = "";
        if (!ReadTime(BStart, out var s) || !ReadTime(BEnd, out var en)) return;

        var c = new BreakEntry(_editB?.Id ?? 0, _day, s, en, (BNote.Text ?? "").Trim());
        if (EntryValidator.ValidateBreak(c, _nearIntervals.Where(w => w.Date == _day), _dayBreaks, _settings.Rules.DefaultBreakMinutes) is { } msg)
        {
            BError.Text = msg;
            return;
        }

        if (!Try(() => _store.Save(c))) return;
        ResetBreakForm();
        RefreshDay();
        BStart.Focus();
    }

    async void BreakDelete_Click(object? sender, RoutedEventArgs e)
    {
        if (_editB is not { } b) return;
        if (!await Confirm($"Pause {Hm(b.Start)}–{Hm(b.End)} löschen?")) return;
        Try(() => _store.DeleteBreak(b.Id));
        ResetBreakForm();
        RefreshDay();
    }

    // ---------- Auswertung ----------

    void PeriodKind_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_store is null || PeriodKindBox.SelectedIndex < 0) return;
        _period = Period.Of((PeriodKind)PeriodKindBox.SelectedIndex, _period.From);
        RefreshReport();
    }

    void PeriodPrev_Click(object? sender, RoutedEventArgs e) { _period = _period.Shift(-1); RefreshReport(); }
    void PeriodNext_Click(object? sender, RoutedEventArgs e) { _period = _period.Shift(1); RefreshReport(); }
    void PeriodToday_Click(object? sender, RoutedEventArgs e) { _period = Period.Of(_period.Kind, DateOnly.FromDateTime(DateTime.Today)); RefreshReport(); }

    void PeriodPicker_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (PeriodPicker.SelectedDate is not { } d || _store is null) return;
        _period = Period.Of(_period.Kind, DateOnly.FromDateTime(d));
        RefreshReport();
    }

    PeriodSummary? LoadSummary()
    {
        PeriodSummary? s = null;
        Try(() =>
        {
            var (w, b) = _store.Load(_period.From, _period.To);
            s = PeriodSummary.Calculate(_period, w, b, _settings.Rules);
        });
        return s;
    }

    void RefreshReport()
    {
        PeriodLabel.Text = _period.Label;
        if (LoadSummary() is not { } s) return;

        RDays.Text = s.WorkDays.ToString();
        RGross.Text = Dur(s.GrossMinutes);
        RBreak.Text = Dur(s.DeductedMinutes);
        RNet.Text = Dur(s.NetMinutes);
        RNetHours.Text = Hours(s.NetMinutes);
        RAvg.Text = s.WorkDays == 0 ? "–" : Dur(s.NetMinutes / s.WorkDays);

        ReportGrid.ItemsSource = _period.Kind == PeriodKind.Year
            ? s.Days.GroupBy(d => d.Date.Month).Select(g =>
            {
                var first = new DateOnly(_period.From.Year, g.Key, 1);
                var defaults = g.Count(d => d.Source == BreakSource.Default);
                return new ReportRow(first, true, first.ToString("MMMM", Period.German), $"{g.Count(d => d.GrossMinutes > 0)} Arbeitstage",
                    Dur(g.Sum(d => d.GrossMinutes)), Dur(g.Sum(d => d.DeductedMinutes)),
                    defaults > 0 ? $"{defaults}× Standardpause" : "", Dur(g.Sum(d => d.NetMinutes)));
            }).ToList()
            : s.Days.Select(d => new ReportRow(d.Date, false, d.Date.ToString("ddd, dd.MM.yyyy", Period.German),
                string.Join(", ", d.Intervals.Select(i => $"{Hm(i.Interval.Start)}–{Hm(i.Interval.End)}{(i.EndsNextDay ? " (+1)" : "")}")),
                Dur(d.GrossMinutes), Dur(d.DeductedMinutes), CsvExporter.SourceText(d) + (d.Warnings.Count > 0 ? " ⚠" : ""), Dur(d.NetMinutes))).ToList();
    }

    void ReportGrid_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ReportGrid.SelectedItem is not ReportRow row) return;
        if (row.IsMonth)
        {
            _period = Period.Of(PeriodKind.Month, row.Date);
            PeriodKindBox.SelectedIndex = (int)PeriodKind.Month; // löst RefreshReport aus
            return;
        }
        DayPicker.SelectedDate = row.Date.ToDateTime(TimeOnly.MinValue);
        NavDay.IsChecked = true;
    }

    async Task<string?> PickSavePath(string title, string fileName, string typeName, string pattern)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = fileName,
            DefaultExtension = Path.GetExtension(fileName).TrimStart('.'),
            FileTypeChoices = [new FilePickerFileType(typeName) { Patterns = [pattern] }],
        });
        return file?.TryGetLocalPath();
    }

    async void ExportCsv_Click(object? sender, RoutedEventArgs e)
    {
        if (LoadSummary() is not { } s) return;
        if (await PickSavePath("CSV exportieren", $"Zeiterfassung_{_period.From:yyyy-MM-dd}_bis_{_period.To:yyyy-MM-dd}.csv", "CSV-Datei", "*.csv") is not { } path)
            return;
        try
        {
            File.WriteAllText(path, CsvExporter.Create(s), new UTF8Encoding(true)); // BOM, damit Excel Umlaute erkennt
            await Dialogs.Message(this, $"Export gespeichert:\n{path}\n\n{s.Days.Count} Tage, Netto {Dur(s.NetMinutes)} Std.", "CSV-Export");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await Dialogs.Message(this, $"Die Datei konnte nicht geschrieben werden (ist sie z. B. in Excel geöffnet?):\n{ex.Message}", "CSV-Export", Dialogs.Kind.Error);
        }
    }

    // ---------- Daten & Einstellungen ----------

    void LoadSettingsForm()
    {
        var r = _settings.Rules;
        RuleDefault.Text = r.DefaultBreakMinutes.ToString();
        RuleThreshold.Text = r.DefaultThresholdMinutes.ToString();
        RuleMsg.Text = "";
        CheckUpdatesBox.IsChecked = _settings.CheckForUpdates;
        StoreLocal.IsChecked = !_settings.UseMariaDb;
        StoreMaria.IsChecked = _settings.UseMariaDb;
        LocalPathText.Text = AppSettings.LocalDbPath;
        DbHost.Text = _settings.DbHost;
        DbPort.Text = _settings.DbPort.ToString();
        DbName.Text = _settings.DbName;
        DbUser.Text = _settings.DbUser;
        DbPassword.Text = "";
    }

    static bool ParseInt(string? text, int min, int max, string name, out int value, out string error)
    {
        error = "";
        if (int.TryParse((text ?? "").Trim(), out value) && value >= min && value <= max) return true;
        error = $"{name}: bitte eine ganze Zahl von {min} bis {max} eingeben.";
        return false;
    }

    void RulesSave_Click(object? sender, RoutedEventArgs e)
    {
        Paint(RuleMsg, TextBlock.ForegroundProperty, "Error");
        if (!ParseInt(RuleDefault.Text, 0, 240, "Mindestpause", out var d, out var err)
            || !ParseInt(RuleThreshold.Text, 0, 1440, "Schwelle", out var t, out err))
        {
            RuleMsg.Text = err;
            return;
        }
        _settings.Rules = new BreakRules(d, t);
        _settings.Save();
        Paint(RuleMsg, TextBlock.ForegroundProperty, "Accent");
        RuleMsg.Text = "Gespeichert. Alle Auswertungen werden mit den neuen Regeln berechnet.";
    }

    /// <summary>Schreibt eine Sicherung des angegebenen Speichers in den Sicherungsordner und gibt den Pfad zurück.</summary>
    string AutoBackup(SqlStore store, string reason)
    {
        Directory.CreateDirectory(AppSettings.BackupFolder);
        var path = Path.Combine(AppSettings.BackupFolder, $"{reason}_{DateTime.Now:yyyyMMdd-HHmmss}.json");
        WriteBackup(store, path);
        return path;
    }

    (int Intervals, int Breaks) WriteBackup(SqlStore store, string path)
    {
        var (w, b) = store.LoadAll();
        var open = store.LoadOpen();
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, new BackupData(BackupData.CurrentVersion, DateTime.UtcNow, _settings.Rules, w, b, open).Serialize(), new UTF8Encoding(false));
        File.Move(tmp, path, overwrite: true);
        return (w.Count, b.Count);
    }

    async void Backup_Click(object? sender, RoutedEventArgs e)
    {
        if (await PickSavePath("Sicherung erstellen", $"Zeiterfassung-Sicherung_{DateTime.Now:yyyy-MM-dd}.json", "Zeiterfassungs-Sicherung", "*.json") is not { } path)
            return;
        if (Try(() =>
            {
                var (w, b) = WriteBackup(_store, path);
                BackupMsg.Text = $"Sicherung gespeichert: {path} ({w} Intervalle, {b} Pausen).";
            }))
            Paint(BackupMsg, TextBlock.ForegroundProperty, "Accent");
    }

    async void Restore_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Sicherung wiederherstellen",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Zeiterfassungs-Sicherung") { Patterns = ["*.json"] }],
        });
        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } file) return;

        BackupData data;
        try { data = BackupData.Deserialize(File.ReadAllText(file)); }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            await Dialogs.Message(this, ex.Message, "Wiederherstellen nicht möglich", Dialogs.Kind.Error);
            return;
        }

        (List<WorkInterval> w, List<BreakEntry> b) current = ([], []);
        if (!Try(() => current = _store.LoadAll())) return;
        var range = data.Intervals.Count == 0 ? "" : $" aus dem Zeitraum {data.Intervals.Min(i => i.Date):dd.MM.yyyy}–{data.Intervals.Max(i => i.Date):dd.MM.yyyy}";

        if (!await Confirm($"Die Sicherung vom {data.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm} enthält {data.Intervals.Count} Intervalle und {data.Breaks.Count} Pausen{range}.\n\n"
                           + $"Aktuell gespeichert ({_settings.StoreDescription}): {current.w.Count} Intervalle, {current.b.Count} Pausen.\n\n"
                           + "ACHTUNG: Beim Wiederherstellen werden ALLE aktuellen Daten und die Pausenregeln durch die Sicherung ersetzt.\n"
                           + "Vorher wird automatisch eine Sicherheitskopie der aktuellen Daten im Ordner „Sicherungen“ angelegt.\n\nJetzt wiederherstellen?",
                           "Daten werden überschrieben"))
            return;

        string safety = "";
        if (!Try(() => safety = AutoBackup(_store, "vor-Wiederherstellung"))) return; // ohne Sicherheitskopie kein Überschreiben
        if (!Try(() => _store.ReplaceAll(data.Intervals, data.Breaks, data.Open))) return;
        _settings.Rules = data.Rules;
        _settings.Save();
        LoadSettingsForm();
        Paint(BackupMsg, TextBlock.ForegroundProperty, "Accent");
        BackupMsg.Text = $"Wiederhergestellt: {data.Intervals.Count} Intervalle, {data.Breaks.Count} Pausen. Sicherheitskopie der vorherigen Daten: {safety}";
    }

    async void OpenBackupFolder_Click(object? sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(AppSettings.BackupFolder);
        if (!await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(AppSettings.BackupFolder)))
            await Dialogs.Message(this, $"Der Ordner konnte nicht geöffnet werden:\n{AppSettings.BackupFolder}", "Sicherungsordner");
    }

    /// <summary>Einstellungen mit den MariaDB-Feldern aus dem Formular; leeres Passwortfeld = gespeichertes Passwort behalten.</summary>
    AppSettings? MariaFromForm()
    {
        Paint(StoreMsg, TextBlock.ForegroundProperty, "Error");
        if (!ParseInt(DbPort.Text, 1, 65535, "Port", out var port, out var err)) { StoreMsg.Text = err; return null; }
        if (string.IsNullOrWhiteSpace(DbHost.Text) || string.IsNullOrWhiteSpace(DbName.Text) || string.IsNullOrWhiteSpace(DbUser.Text))
        {
            StoreMsg.Text = "Bitte Server, Datenbank und Benutzer angeben.";
            return null;
        }
        var s = new AppSettings
        {
            Rules = _settings.Rules, CheckForUpdates = _settings.CheckForUpdates, UseMariaDb = true, DbHost = DbHost.Text.Trim(), DbPort = port, DbName = DbName.Text.Trim(),
            DbUser = DbUser.Text.Trim(), DbPasswordProtected = _settings.DbPasswordProtected,
        };
        if (!string.IsNullOrEmpty(DbPassword.Text)) s.Password = DbPassword.Text;
        return s;
    }

    SqlStore? ConnectMaria(AppSettings s)
    {
        try { return SqlStore.MariaDb(s.MariaDbConnectionString()); }
        catch (Exception ex)
        {
            Paint(StoreMsg, TextBlock.ForegroundProperty, "Error");
            StoreMsg.Text = $"Verbindung fehlgeschlagen: {ex.Message}";
            return null;
        }
    }

    void DbTest_Click(object? sender, RoutedEventArgs e)
    {
        if (MariaFromForm() is not { } s || ConnectMaria(s) is not { } m) return;
        if (!Try(() =>
            {
                var (w, b) = m.LoadAll();
                StoreMsg.Text = $"Verbindung erfolgreich. In der Datenbank: {w.Count} Intervalle, {b.Count} Pausen.";
            })) return;
        Paint(StoreMsg, TextBlock.ForegroundProperty, "Accent");
    }

    void StoreApply_Click(object? sender, RoutedEventArgs e)
    {
        if (StoreLocal.IsChecked == true)
        {
            if (!Try(() => _store = SqlStore.Sqlite(AppSettings.LocalDbPath))) return;
            _settings.UseMariaDb = false;
        }
        else
        {
            if (MariaFromForm() is not { } s || ConnectMaria(s) is not { } m) return;
            _store = m;
            _settings = s;
        }
        _settings.Save();
        UpdateStoreInfo();
        Paint(StoreMsg, TextBlock.ForegroundProperty, "Accent");
        StoreMsg.Text = $"Aktiver Speicher: {_settings.StoreDescription}";
        DbPassword.Text = "";
    }

    async void CopyToMaria_Click(object? sender, RoutedEventArgs e)
    {
        if (MariaFromForm() is not { } s || ConnectMaria(s) is not { } maria) return;
        (List<WorkInterval> w, List<BreakEntry> b) local = ([], []), target = ([], []);
        OpenStamp? localOpen = null;
        if (!Try(() =>
            {
                var l = SqlStore.Sqlite(AppSettings.LocalDbPath);
                local = l.LoadAll();
                localOpen = l.LoadOpen();
                target = maria.LoadAll();
            })) return;

        var hasTarget = target.w.Count + target.b.Count > 0;
        if (!await Confirm($"Aus der lokalen Datei werden {local.w.Count} Intervalle und {local.b.Count} Pausen nach MariaDB ({s.DbHost}/{s.DbName}) kopiert."
                           + (hasTarget ? $"\n\nACHTUNG: Die in MariaDB vorhandenen {target.w.Count} Intervalle und {target.b.Count} Pausen werden ersetzt. "
                                          + "Vorher wird eine Sicherheitskopie im Ordner „Sicherungen“ angelegt." : "")
                           + "\n\nDie lokale Datei bleibt unverändert. Fortfahren?", "Daten nach MariaDB kopieren"))
            return;

        string? safety = null;
        if (!Try(() =>
            {
                safety = hasTarget ? AutoBackup(maria, "vor-Kopie-nach-MariaDB") : null;
                maria.ReplaceAll(local.w, local.b, localOpen);
            })) return;
        Paint(StoreMsg, TextBlock.ForegroundProperty, "Accent");
        StoreMsg.Text = $"Kopiert: {local.w.Count} Intervalle, {local.b.Count} Pausen."
            + (safety is null ? "" : $" Sicherheitskopie: {safety}.")
            + " Um MariaDB zu nutzen: „MariaDB-Server“ wählen und „Speicherort übernehmen“.";
    }
}
