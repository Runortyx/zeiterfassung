using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public class PeriodTests
{
    static readonly DateOnly Wed = new(2026, 12, 16);

    [Fact]
    public void Woche_geht_von_Montag_bis_Sonntag()
    {
        var p = Period.Of(PeriodKind.Week, Wed);
        Assert.Equal(new DateOnly(2026, 12, 14), p.From);
        Assert.Equal(new DateOnly(2026, 12, 20), p.To);
        Assert.Contains("KW 51", p.Label);
    }

    [Fact]
    public void Monat_und_Jahr()
    {
        Assert.Equal((new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)), Period.Of(PeriodKind.Month, new(2026, 2, 10)) is var m ? (m.From, m.To) : default);
        var y = Period.Of(PeriodKind.Year, Wed);
        Assert.Equal(new DateOnly(2026, 1, 1), y.From);
        Assert.Equal(new DateOnly(2026, 12, 31), y.To);
    }

    [Fact]
    public void Verschieben()
    {
        Assert.Equal(new DateOnly(2027, 1, 1), Period.Of(PeriodKind.Month, Wed).Shift(1).From);
        Assert.Equal(new DateOnly(2026, 12, 7), Period.Of(PeriodKind.Week, Wed).Shift(-1).From);
        Assert.Equal(Wed.AddDays(1), Period.Of(PeriodKind.Day, Wed).Shift(1).From);
    }

    [Fact]
    public void Zeitraum_Auswertung_summiert_Tage()
    {
        var mon = new DateOnly(2026, 12, 14);
        WorkInterval[] w =
        [
            new(1, mon, new(8, 0), new(16, 30)),                 // 510 - 30 Standard = 480
            new(2, mon.AddDays(1), new(8, 0), new(12, 0)),       // 240 + 240, Lücke 60 => 480
            new(3, mon.AddDays(1), new(13, 0), new(17, 0)),
            new(4, mon.AddDays(2), new(22, 0), new(6, 0)),       // 480 - 45 Pause = 435
            new(5, mon.AddDays(7), new(8, 0), new(9, 0)),        // außerhalb der Woche
        ];
        BreakEntry[] b = [new(10, mon.AddDays(2), new(2, 0), new(2, 45))];

        var s = PeriodSummary.Calculate(Period.Of(PeriodKind.Week, Wed), w, b, new BreakRules());

        Assert.Equal(3, s.Days.Count);
        Assert.Equal(3, s.WorkDays);
        Assert.Equal(510 + 480 + 480, s.GrossMinutes);
        Assert.Equal(480 + 480 + 435, s.NetMinutes);
        Assert.Equal(30 + 45, s.DeductedMinutes);
    }
}
