using System.Globalization;

namespace Zeiterfassung.Core;

public enum PeriodKind { Day, Week, Month, Year }

public record Period(PeriodKind Kind, DateOnly From, DateOnly To)
{
    public static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

    public static Period Of(PeriodKind kind, DateOnly anchor) => kind switch
    {
        PeriodKind.Day => new(kind, anchor, anchor),
        PeriodKind.Week => new(kind, anchor.AddDays(-(((int)anchor.DayOfWeek + 6) % 7)), anchor.AddDays(6 - (((int)anchor.DayOfWeek + 6) % 7))),
        PeriodKind.Month => new(kind, new(anchor.Year, anchor.Month, 1), new DateOnly(anchor.Year, anchor.Month, 1).AddMonths(1).AddDays(-1)),
        _ => new(kind, new(anchor.Year, 1, 1), new(anchor.Year, 12, 31)),
    };

    public Period Shift(int steps) => Of(Kind, Kind switch
    {
        PeriodKind.Day => From.AddDays(steps),
        PeriodKind.Week => From.AddDays(7 * steps),
        PeriodKind.Month => From.AddMonths(steps),
        _ => From.AddYears(steps),
    });

    public string Label => Kind switch
    {
        PeriodKind.Day => From.ToString("ddd, dd.MM.yyyy", German),
        PeriodKind.Week => $"KW {ISOWeek.GetWeekOfYear(From.ToDateTime(TimeOnly.MinValue))}/{ISOWeek.GetYear(From.ToDateTime(TimeOnly.MinValue))} · {From:dd.MM.}–{To:dd.MM.yyyy}",
        PeriodKind.Month => From.ToString("MMMM yyyy", German),
        _ => From.Year.ToString(CultureInfo.InvariantCulture),
    };
}

public record PeriodSummary(Period Period, IReadOnlyList<DayResult> Days)
{
    public int WorkDays => Days.Count(d => d.GrossMinutes > 0);
    public int GrossMinutes => Days.Sum(d => d.GrossMinutes);
    public int NetMinutes => Days.Sum(d => d.NetMinutes);
    public int DeductedMinutes => Days.Sum(d => d.DeductedMinutes);

    public static PeriodSummary Calculate(Period p, IEnumerable<WorkInterval> intervals, IEnumerable<BreakEntry> breaks, BreakRules rules)
    {
        var w = intervals.Where(i => i.Date >= p.From && i.Date <= p.To).ToList();
        var b = breaks.Where(x => x.Date >= p.From && x.Date <= p.To).ToList();
        var days = w.Select(i => i.Date).Concat(b.Select(x => x.Date)).Distinct().Order()
            .Select(d => TimeCalculator.CalculateDay(d, w, b, rules)).ToList();
        return new(p, days);
    }
}
