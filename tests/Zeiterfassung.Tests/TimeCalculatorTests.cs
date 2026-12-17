using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public class TimeCalculatorTests
{
    static readonly DateOnly D = new(2026, 12, 14);
    static readonly BreakRules Rules = new();
    static long _id;

    static WorkInterval W(string s, string e) => new(++_id, D, TimeOnly.Parse(s), TimeOnly.Parse(e));
    static BreakEntry B(string s, string e) => new(++_id, D, TimeOnly.Parse(s), TimeOnly.Parse(e));
    static DayResult Calc(WorkInterval[] w, BreakEntry[]? b = null, BreakRules? r = null) =>
        TimeCalculator.CalculateDay(D, w, b ?? [], r ?? Rules);

    [Fact]
    public void Leerer_Tag_ergibt_null()
    {
        var d = Calc([]);
        Assert.Equal(0, d.GrossMinutes);
        Assert.Equal(0, d.NetMinutes);
        Assert.Equal(BreakSource.None, d.Source);
    }

    [Fact]
    public void Ohne_Pause_wird_Standardpause_abgezogen_und_markiert()
    {
        var d = Calc([W("08:00", "16:30")]);
        Assert.Equal(510, d.GrossMinutes);
        Assert.Equal(30, d.DefaultBreakMinutes);
        Assert.Equal(480, d.NetMinutes);
        Assert.Equal(BreakSource.Default, d.Source);
        Assert.True(d.Intervals[0].DefaultBreakApplied);
    }

    [Fact]
    public void Mehrere_Intervalle_ohne_Pause_Standardpause_nur_einmal_vom_laengsten()
    {
        // Lücke 5 min < 15 min zählt nicht als Pause
        var d = Calc([W("08:00", "10:00"), W("10:05", "16:05")]);
        Assert.Equal(480, d.GrossMinutes);
        Assert.Equal(30, d.DefaultBreakMinutes);
        Assert.Equal(450, d.NetMinutes);
        Assert.Equal(0, d.Intervals[0].BreakMinutes);
        Assert.Equal(30, d.Intervals[1].BreakMinutes);
    }

    [Fact]
    public void Luecke_ab_30_Minuten_ersetzt_Standardpause()
    {
        var d = Calc([W("08:00", "12:00"), W("12:45", "17:00")]);
        Assert.Equal(495, d.GrossMinutes);
        Assert.Equal(45, d.GapMinutes);
        Assert.Equal(0, d.DefaultBreakMinutes);
        Assert.Equal(495, d.NetMinutes);
        Assert.Equal(BreakSource.Gap, d.Source);
    }

    [Fact]
    public void Luecke_unter_30_Minuten_reicht_nicht_Standardpause_wird_abgezogen()
    {
        var d = Calc([W("08:00", "12:00"), W("12:20", "17:00")]);
        Assert.Equal(0, d.GapMinutes);
        Assert.Equal(30, d.DefaultBreakMinutes);
        Assert.Equal(520 - 30, d.NetMinutes);
        Assert.Equal(BreakSource.Default, d.Source);
    }

    [Fact]
    public void Erfasste_Pause_ab_30_ersetzt_Standard_kurze_Zusatzpausen_kommen_dazu()
    {
        var d = Calc([W("08:00", "17:00")], [B("09:30", "09:45"), B("12:00", "12:30")]);
        Assert.Equal(45, d.ManualBreakMinutes);
        Assert.Equal(0, d.DefaultBreakMinutes);
        Assert.Equal(540 - 45, d.NetMinutes);
        Assert.Equal(BreakSource.Manual, d.Source);
        Assert.Empty(d.Warnings);
    }

    [Fact]
    public void Nur_kurze_Pause_ohne_Hauptpause_Standardpause_zusaetzlich_mit_Warnung()
    {
        var d = Calc([W("08:00", "16:00")], [B("12:00", "12:15")]);
        Assert.Equal(15, d.ManualBreakMinutes);
        Assert.Equal(30, d.DefaultBreakMinutes);
        Assert.Equal(480 - 45, d.NetMinutes);
        Assert.Equal(BreakSource.Default, d.Source);
        Assert.Single(d.Warnings);
    }

    [Fact]
    public void Laengere_erfasste_Pause_wird_voll_abgezogen()
    {
        var d = Calc([W("08:00", "17:00")], [B("12:00", "13:10")]);
        Assert.Equal(70, d.ManualBreakMinutes);
        Assert.Equal(470, d.NetMinutes);
    }

    [Fact]
    public void Mehrere_Pausen_werden_ihrem_Intervall_zugeordnet()
    {
        var d = Calc([W("07:00", "11:00"), W("11:05", "16:00")], [B("09:00", "09:15"), B("13:00", "13:30")]);
        Assert.Equal(15, d.Intervals[0].BreakMinutes);
        Assert.Equal(30, d.Intervals[1].BreakMinutes);
        Assert.Equal(535 - 45, d.NetMinutes); // 240 + 295 brutto
    }

    [Fact]
    public void Nachtschicht_ueber_Mitternacht()
    {
        var d = Calc([W("22:00", "06:00")]);
        Assert.Equal(480, d.GrossMinutes);
        Assert.True(d.Intervals[0].EndsNextDay);
        Assert.Equal(450, d.NetMinutes);
    }

    [Fact]
    public void Pause_nach_Mitternacht_in_Nachtschicht()
    {
        var d = Calc([W("22:00", "06:00")], [B("02:00", "02:45")]);
        Assert.Equal(45, d.ManualBreakMinutes);
        Assert.Equal(435, d.NetMinutes);
        Assert.Empty(d.Warnings);
    }

    [Fact]
    public void Ende_um_Mitternacht_00_00()
    {
        var d = Calc([W("16:00", "00:00")], [B("20:00", "20:30")]);
        Assert.Equal(480, d.GrossMinutes);
        Assert.Equal(450, d.NetMinutes);
    }

    [Fact]
    public void Standardpause_nie_negativ()
    {
        var d = Calc([W("08:00", "08:20")]);
        Assert.Equal(20, d.DefaultBreakMinutes);
        Assert.Equal(0, d.NetMinutes);
    }

    [Fact]
    public void Schwelle_verhindert_Standardpause_bei_kurzem_Tag()
    {
        var d = Calc([W("08:00", "13:00")], r: new BreakRules(DefaultThresholdMinutes: 360));
        Assert.Equal(0, d.DefaultBreakMinutes);
        Assert.Equal(300, d.NetMinutes);
    }

    [Fact]
    public void Standardwert_konfigurierbar()
    {
        var d = Calc([W("08:00", "18:00")], r: new BreakRules(DefaultBreakMinutes: 45));
        Assert.Equal(555, d.NetMinutes);
    }

    [Fact]
    public void Pause_ausserhalb_der_Arbeitszeit_warnt_und_wird_nicht_abgezogen()
    {
        var d = Calc([W("08:00", "12:00")], [B("13:00", "13:30")]);
        Assert.Equal(240, d.NetMinutes);
        Assert.Equal(0, d.DefaultBreakMinutes); // erfasste Pause ersetzt Standard trotzdem
        Assert.Single(d.Warnings);
    }

    [Fact]
    public void Netto_ist_summe_der_intervalle()
    {
        var d = Calc([W("06:00", "09:00"), W("09:30", "12:00"), W("18:00", "20:00")], [B("10:00", "10:10")]);
        Assert.Equal(d.Intervals.Sum(i => i.NetMinutes), d.NetMinutes);
        Assert.Equal(450 - 10, d.NetMinutes);
    }
}
