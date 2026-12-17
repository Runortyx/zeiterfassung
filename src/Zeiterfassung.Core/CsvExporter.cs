using System.Text;

namespace Zeiterfassung.Core;

/// <summary>Semikolon-CSV im deutschen Excel-Format (Dezimalkomma). Datei mit UTF-8-BOM speichern.</summary>
public static class CsvExporter
{
    public static string Create(PeriodSummary s)
    {
        var sb = new StringBuilder();
        void Row(params string[] f) => sb.Append(string.Join(';', f.Select(Esc))).Append("\r\n");
        static string T(TimeOnly t) => TimeInput.FormatTime(t);
        static string D(int m) => TimeInput.FormatDuration(m);
        static string H(int m) => (m / 60.0).ToString("0.00", Period.German);

        Row("Zeitraum", s.Period.From.ToString("dd.MM.yyyy"), s.Period.To.ToString("dd.MM.yyyy"), s.Period.Label);
        Row();
        Row("Datum", "Typ", "Beginn", "Ende", "Brutto", "Pause", "Netto", "Netto (Std.)", "Pausenart", "Notiz");

        foreach (var d in s.Days)
        {
            var date = d.Date.ToString("dd.MM.yyyy");
            foreach (var i in d.Intervals)
                Row(date, "Arbeit", T(i.Interval.Start), T(i.Interval.End) + (i.EndsNextDay ? " (+1)" : ""),
                    D(i.GrossMinutes), D(i.BreakMinutes), D(i.NetMinutes), H(i.NetMinutes),
                    i.DefaultBreakApplied ? "Standardpause" : i.BreakMinutes > 0 ? "erfasst" : "", i.Interval.Note);
            foreach (var b in d.Breaks)
                Row(date, "Pause", T(b.Start), T(b.End), "", D(TimeCalculator.Minutes(b.Start, b.End)), "", "", "erfasst", b.Note);
            Row(date, "Tagessumme", "", "", D(d.GrossMinutes), D(d.DeductedMinutes), D(d.NetMinutes), H(d.NetMinutes), SourceText(d),
                string.Join(" ", d.Warnings));
        }

        Row("Gesamt", "", "", "", D(s.GrossMinutes), D(s.DeductedMinutes), D(s.NetMinutes), H(s.NetMinutes), $"{s.WorkDays} Arbeitstage", "");
        return sb.ToString();
    }

    public static string SourceText(DayResult d) => d.Source switch
    {
        BreakSource.Manual => "erfasste Pause",
        BreakSource.Gap => $"Unterbrechung {TimeInput.FormatDuration(d.GapMinutes)} (nicht gearbeitet)",
        BreakSource.Default => d.ManualBreakMinutes > 0 ? "Standardpause + kurze Pausen" : "Standardpause",
        _ => "",
    };

    static string Esc(string f) =>
        f.IndexOfAny([';', '"', '\r', '\n']) >= 0 ? $"\"{f.Replace("\"", "\"\"")}\"" : f;
}
