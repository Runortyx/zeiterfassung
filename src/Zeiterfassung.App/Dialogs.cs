using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Zeiterfassung.App;

/// <summary>Einfache Meldungs- und Rückfragefenster (Avalonia hat keine eingebaute MessageBox).</summary>
public static class Dialogs
{
    public enum Kind { Info, Warning, Error }

    public static Task Message(Window? owner, string text, string title, Kind kind = Kind.Info) =>
        Show(owner, text, title, kind, ("OK", true));

    /// <summary>Ja/Nein-Rückfrage. „Nein“ hat den Fokus, damit Enter nichts überschreibt.</summary>
    public static Task<bool> Confirm(Window? owner, string text, string title = "Bitte bestätigen") =>
        Show(owner, text, title, Kind.Warning, ("Ja", true), ("Nein", false));

    static async Task<bool> Show(Window? owner, string text, string title, Kind kind, params (string Label, bool Result)[] buttons)
    {
        var result = false;
        var win = new Window
        {
            Title = title,
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            ShowInTaskbar = owner is null,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            Icon = owner?.Icon,
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new(0, 20, 0, 0) };
        Button? last = null;
        foreach (var (label, value) in buttons)
        {
            var b = new Button { Content = label, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
            if (value && buttons.Length == 1 || !value) b.Classes.Add("accent");
            b.Click += (_, _) => { result = value; win.Close(); };
            row.Children.Add(b);
            last = b;
        }

        var color = kind switch { Kind.Error => "Error", Kind.Warning => "Warn", _ => "Accent" };
        var heading = new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold, Margin = new(0, 0, 0, 10) };
        heading.Bind(TextBlock.ForegroundProperty, heading.GetResourceObservable(color));   // folgt hell/dunkel
        win.Bind(Window.BackgroundProperty, win.GetResourceObservable("Card"));
        win.Bind(Window.ForegroundProperty, win.GetResourceObservable("Ink"));
        win.Content = new StackPanel
        {
            Margin = new(24),
            Children =
            {
                heading,
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 480 },
                row,
            },
        };
        win.Opened += (_, _) => last?.Focus();

        if (owner is not null) await win.ShowDialog(owner);
        else
        {
            var closed = new TaskCompletionSource();
            win.Closed += (_, _) => closed.SetResult();
            win.Show();
            await closed.Task;
        }
        return result;
    }
}
