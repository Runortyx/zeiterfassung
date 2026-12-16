namespace Zeiterfassung.Core;

/// <summary>
/// Pausenregel (eindeutig, ohne Doppelabzug), Mindestpause M = <see cref="BreakRules.DefaultBreakMinutes"/> (30 min):
/// 1. Erfasste Pausen werden dem Intervall abgezogen, in dem sie liegen (Überlappung in Minuten).
/// 2. Jeder Arbeitstag braucht eine Hauptpause von mindestens M: eine erfasste Pause ≥ M oder eine Lücke ≥ M
///    zwischen zwei Intervallen (Lücken sind ohnehin keine Arbeitszeit, es wird nichts zusätzlich abgezogen).
/// 3. Fehlt die Hauptpause (und übersteigt die Bruttozeit die Schwelle), wird M als Standardpause genau einmal
///    vom längsten Intervall abgezogen. Kürzere erfasste Pausen kommen dann zusätzlich dazu.
/// Intervalle über Mitternacht gehören zum Tag ihres Beginns.
/// </summary>
public static class TimeCalculator
{
    const int Day = 24 * 60;

    /// <summary>Zeitspanne in Minuten ab 0:00 des Tages; Ende &lt;= Beginn heißt „am Folgetag“.</summary>
    public static (int Start, int End) Span(TimeOnly start, TimeOnly end)
    {
        int s = start.Hour * 60 + start.Minute, e = end.Hour * 60 + end.Minute;
        return (s, e <= s ? e + Day : e);
    }

    public static int Minutes(TimeOnly start, TimeOnly end) => Span(start, end) is var (s, e) ? e - s : 0;

    static int Overlap((int S, int E) a, int s, int e) => Math.Max(0, Math.Min(a.E, e) - Math.Max(a.S, s));

    /// <summary>Überlappung einer Pause mit einem Intervall; Pausen nach Mitternacht (Nachtschicht) werden um einen Tag versetzt geprüft.</summary>
    public static int BreakOverlap((int S, int E) interval, TimeOnly start, TimeOnly end)
    {
        var (ps, pe) = Span(start, end);
        return Math.Max(Overlap(interval, ps, pe), Overlap(interval, ps + Day, pe + Day));
    }

    /// <summary>Längen der Lücken zwischen den Intervallen eines Tages (in Minuten, nur positive).</summary>
    public static List<int> Gaps(IEnumerable<WorkInterval> dayIntervals)
    {
        var spans = dayIntervals.OrderBy(i => i.Start).Select(i => Span(i.Start, i.End)).ToList();
        var result = new List<int>();
        for (int i = 1, lastEnd = spans.Count > 0 ? spans[0].End : 0; i < spans.Count; i++)
        {
            if (spans[i].Start > lastEnd) result.Add(spans[i].Start - lastEnd);
            lastEnd = Math.Max(lastEnd, spans[i].End);
        }
        return result;
    }

    public static DayResult CalculateDay(DateOnly date, IEnumerable<WorkInterval> intervals, IEnumerable<BreakEntry> breaks, BreakRules rules)
    {
        var ws = intervals.Where(i => i.Date == date).OrderBy(i => i.Start).ToList();
        var bs = breaks.Where(b => b.Date == date).OrderBy(b => b.Start).ToList();
        var spans = ws.Select(w => Span(w.Start, w.End)).ToList();
        var gross = spans.Select(s => s.End - s.Start).ToArray();
        var deduct = new int[ws.Count];
        var warnings = new List<string>();

        int manual = 0;
        foreach (var b in bs)
        {
            int got = 0;
            for (int i = 0; i < ws.Count; i++)
            {
                var ov = Math.Min(BreakOverlap(spans[i], b.Start, b.End), gross[i] - deduct[i]);
                deduct[i] += ov;
                got += ov;
            }
            manual += got;
            if (got < Minutes(b.Start, b.End))
                warnings.Add($"Pause {TimeInput.FormatTime(b.Start)}–{TimeInput.FormatTime(b.End)} liegt "
                    + $"{(got == 0 ? "" : "teilweise ")}außerhalb der Arbeitsintervalle – abgezogen: {TimeInput.FormatDuration(got)}.");
        }

        var min = rules.DefaultBreakMinutes;
        var gaps = Gaps(ws).Where(g => g >= min).Sum();
        var hasMainBreak = gaps > 0 || bs.Any(b => Minutes(b.Start, b.End) >= min);

        int totalGross = gross.Sum(), dflt = 0, dfltIdx = -1;
        if (!hasMainBreak && totalGross > rules.DefaultThresholdMinutes && min > 0)
        {
            dfltIdx = Array.IndexOf(gross, gross.Max());
            dflt = Math.Min(min, gross[dfltIdx] - deduct[dfltIdx]);
            deduct[dfltIdx] += dflt;
            if (bs.Count > 0)
                warnings.Add($"Keine Pause von mindestens {min} min erfasst – Standardpause {min} min zusätzlich zu den kurzen Pausen abgezogen.");
        }

        var results = ws.Select((w, i) => new IntervalResult(w, gross[i], deduct[i], i == dfltIdx, gross[i] - deduct[i])).ToList();
        return new DayResult(date, results, bs, totalGross, manual, gaps, dflt, results.Sum(r => r.NetMinutes), warnings);
    }
}
