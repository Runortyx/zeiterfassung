using System.Globalization;

namespace Zeiterfassung.Core;

public static class TimeInput
{
    /// <summary>Akzeptiert „08:30“, „8:30“, „8.30“, „0830“, „830“ und „8“.</summary>
    public static bool TryParse(string? text, out TimeOnly time, out string error)
    {
        time = default;
        error = "";
        var t = (text ?? "").Trim().Replace('.', ':');
        if (t.Length == 0)
        {
            error = "Bitte eine Uhrzeit eingeben (z. B. 08:30).";
            return false;
        }

        int h = -1, m = -1;
        var parts = t.Split(':');
        if (parts.Length == 2 && parts[1].Length == 2 && Digits(parts[0]) && Digits(parts[1]))
        {
            h = int.Parse(parts[0], CultureInfo.InvariantCulture);
            m = int.Parse(parts[1], CultureInfo.InvariantCulture);
        }
        else if (parts.Length == 1 && Digits(t) && t.Length <= 4)
        {
            h = int.Parse(t.Length <= 2 ? t : t[..^2], CultureInfo.InvariantCulture);
            m = t.Length <= 2 ? 0 : int.Parse(t[^2..], CultureInfo.InvariantCulture);
        }

        var shown = text?.Trim();
        error = h < 0 ? $"„{shown}“ ist keine Uhrzeit. Bitte z. B. 8, 830 oder 08:30 eingeben."
            : h > 23 ? $"„{shown}“: Stunde {h} gibt es nicht – erlaubt sind 0 bis 23 (00:00 bis 23:59)."
            : m > 59 ? $"„{shown}“: Minute {m} gibt es nicht – erlaubt sind 00 bis 59."
            : "";
        if (error.Length > 0) return false;
        time = new TimeOnly(h, m);
        return true;
    }

    static bool Digits(string s) => s.Length is > 0 and <= 4 && s.All(char.IsAsciiDigit);

    /// <summary>Minuten als „h:mm“, z. B. 510 → „8:30“.</summary>
    public static string FormatDuration(int minutes)
    {
        var a = Math.Abs(minutes);
        return $"{(minutes < 0 ? "-" : "")}{a / 60}:{a % 60:00}";
    }

    public static string FormatTime(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
}
