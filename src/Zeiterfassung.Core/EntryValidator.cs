namespace Zeiterfassung.Core;

/// <summary>Liefert null, wenn der Eintrag gültig ist, sonst eine verständliche Fehlermeldung.</summary>
public static class EntryValidator
{
    static (DateTime S, DateTime E) Abs(DateOnly d, TimeOnly s, TimeOnly e)
    {
        var start = d.ToDateTime(s);
        return (start, start.AddMinutes(TimeCalculator.Minutes(s, e)));
    }

    /// <param name="nearby">Intervalle vom Vortag bis Folgetag (das bearbeitete Intervall selbst darf enthalten sein).</param>
    public static string? ValidateInterval(WorkInterval c, IEnumerable<WorkInterval> nearby)
    {
        if (c.Start == c.End)
            return "Beginn und Ende sind gleich. Bitte ein Ende nach dem Beginn eingeben.";

        var (s, e) = Abs(c.Date, c.Start, c.End);
        foreach (var o in nearby.Where(o => o.Id != c.Id))
        {
            var (os, oe) = Abs(o.Date, o.Start, o.End);
            if (s < oe && os < e)
                return $"Das Intervall überschneidet sich mit {o.Date:dd.MM.yyyy} {TimeInput.FormatTime(o.Start)}–{TimeInput.FormatTime(o.End)}.";
        }
        return null;
    }

    /// <summary>„Kommt“ darf nicht in einem bereits erfassten Intervall liegen.</summary>
    public static string? ValidateClockIn(OpenStamp c, IEnumerable<WorkInterval> nearby)
    {
        var t = c.StartedAt;
        foreach (var o in nearby)
        {
            var (os, oe) = Abs(o.Date, o.Start, o.End);
            if (os <= t && t < oe)
                return $"Um {TimeInput.FormatTime(c.Start)} läuft bereits das Intervall {o.Date:dd.MM.yyyy} {TimeInput.FormatTime(o.Start)}–{TimeInput.FormatTime(o.End)}.";
        }
        return null;
    }

    public static string? ValidateBreak(BreakEntry c, IEnumerable<WorkInterval> dayIntervals, IEnumerable<BreakEntry> dayBreaks, int minBreakMinutes)
    {
        if (c.Start == c.End)
            return "Pausenbeginn und -ende sind gleich.";

        var len = TimeCalculator.Minutes(c.Start, c.End);
        if (!dayIntervals.Any(w => TimeCalculator.BreakOverlap(TimeCalculator.Span(w.Start, w.End), c.Start, c.End) == len))
            return "Die Pause muss vollständig innerhalb eines Arbeitsintervalls dieses Tages liegen. "
                 + $"Lücken ab {minBreakMinutes} min zwischen zwei Intervallen zählen automatisch als Pause.";

        if (len < minBreakMinutes
            && !dayBreaks.Any(o => o.Id != c.Id && TimeCalculator.Minutes(o.Start, o.End) >= minBreakMinutes)
            && !TimeCalculator.Gaps(dayIntervals).Any(g => g >= minBreakMinutes))
            return $"Eine Pause muss mindestens {minBreakMinutes} Minuten dauern. Kürzere Pausen sind nur zusätzlich "
                 + $"zu einer Pause von mindestens {minBreakMinutes} Minuten möglich – bitte zuerst diese erfassen.";

        foreach (var o in dayBreaks.Where(o => o.Id != c.Id))
        {
            var (os, oe) = TimeCalculator.Span(o.Start, o.End);
            if (TimeCalculator.BreakOverlap((os, oe), c.Start, c.End) > 0)
                return $"Die Pause überschneidet sich mit der Pause {TimeInput.FormatTime(o.Start)}–{TimeInput.FormatTime(o.End)}.";
        }
        return null;
    }
}
