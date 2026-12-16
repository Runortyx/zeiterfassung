namespace Zeiterfassung.Core;

/// <summary>Arbeitsintervall. Gehört immer zum Datum seines Beginns; Ende &lt;= Beginn bedeutet „endet am Folgetag“.</summary>
public record WorkInterval(long Id, DateOnly Date, TimeOnly Start, TimeOnly End, string Note = "");

/// <summary>Tatsächlich erfasste Pause (von–bis) an einem Arbeitstag.</summary>
public record BreakEntry(long Id, DateOnly Date, TimeOnly Start, TimeOnly End, string Note = "");

/// <param name="DefaultBreakMinutes">Mindestpause: Jeder Arbeitstag braucht eine Pause (oder Lücke zwischen Intervallen) mindestens dieser Länge,
/// sonst wird sie als Standardpause abgezogen. Kürzere Pausen sind nur zusätzlich möglich.</param>
/// <param name="DefaultThresholdMinutes">Standardpause erst, wenn die Bruttozeit des Tages diesen Wert übersteigt (0 = immer).</param>
public record BreakRules(int DefaultBreakMinutes = 30, int DefaultThresholdMinutes = 0);

public enum BreakSource { None, Manual, Gap, Default }

public record IntervalResult(WorkInterval Interval, int GrossMinutes, int BreakMinutes, bool DefaultBreakApplied, int NetMinutes)
{
    public bool EndsNextDay => Interval.End <= Interval.Start;
}

public record DayResult(
    DateOnly Date,
    IReadOnlyList<IntervalResult> Intervals,
    IReadOnlyList<BreakEntry> Breaks,
    int GrossMinutes,
    int ManualBreakMinutes,
    int GapMinutes,
    int DefaultBreakMinutes,
    int NetMinutes,
    IReadOnlyList<string> Warnings)
{
    /// <summary>Tatsächlich von der Arbeitszeit abgezogene Minuten (Lücken sind ohnehin keine Arbeitszeit).</summary>
    public int DeductedMinutes => GrossMinutes - NetMinutes;

    public BreakSource Source =>
        DefaultBreakMinutes > 0 ? BreakSource.Default
        : Breaks.Count > 0 ? BreakSource.Manual
        : GapMinutes > 0 ? BreakSource.Gap
        : BreakSource.None;
}
