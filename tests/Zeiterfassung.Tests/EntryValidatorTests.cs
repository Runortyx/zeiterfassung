using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public class EntryValidatorTests
{
    static readonly DateOnly D = new(2026, 12, 14);
    static WorkInterval W(long id, string s, string e, DateOnly? d = null) => new(id, d ?? D, TimeOnly.Parse(s), TimeOnly.Parse(e));
    static BreakEntry B(long id, string s, string e) => new(id, D, TimeOnly.Parse(s), TimeOnly.Parse(e));

    [Fact]
    public void Gueltiges_Intervall() =>
        Assert.Null(EntryValidator.ValidateInterval(W(0, "08:00", "12:00"), [W(1, "12:00", "16:00")]));

    [Fact]
    public void Ende_gleich_Beginn_ist_ungueltig() =>
        Assert.NotNull(EntryValidator.ValidateInterval(W(0, "08:00", "08:00"), []));

    [Fact]
    public void Ueberschneidung_wird_abgelehnt()
    {
        var msg = EntryValidator.ValidateInterval(W(0, "11:00", "13:00"), [W(1, "08:00", "12:00")]);
        Assert.Contains("überschneidet", msg);
    }

    [Fact]
    public void Bearbeiten_kollidiert_nicht_mit_sich_selbst() =>
        Assert.Null(EntryValidator.ValidateInterval(W(1, "08:00", "12:30"), [W(1, "08:00", "12:00")]));

    [Fact]
    public void Ueberschneidung_mit_Nachtschicht_vom_Vortag()
    {
        var night = W(1, "22:00", "06:00", D.AddDays(-1));
        Assert.NotNull(EntryValidator.ValidateInterval(W(0, "05:00", "09:00"), [night]));
        Assert.Null(EntryValidator.ValidateInterval(W(0, "06:00", "09:00"), [night]));
    }

    [Fact]
    public void Pause_muss_in_Arbeitsintervall_liegen()
    {
        WorkInterval[] day = [W(1, "08:00", "12:00"), W(2, "13:00", "17:00")];
        Assert.Null(EntryValidator.ValidateBreak(B(0, "10:00", "10:30"), day, [], 30));
        Assert.NotNull(EntryValidator.ValidateBreak(B(0, "12:15", "12:45"), day, [], 30));
        Assert.NotNull(EntryValidator.ValidateBreak(B(0, "11:45", "13:15"), day, [], 30));
    }

    [Fact]
    public void Pause_in_Nachtschicht_nach_Mitternacht_ist_gueltig() =>
        Assert.Null(EntryValidator.ValidateBreak(B(0, "02:00", "02:30"), [W(1, "22:00", "06:00")], [], 30));

    [Fact]
    public void Pausen_duerfen_sich_nicht_ueberschneiden() =>
        Assert.NotNull(EntryValidator.ValidateBreak(B(0, "10:15", "10:45"), [W(1, "08:00", "16:00")], [B(5, "10:00", "10:30")], 30));

    [Fact]
    public void Kurze_Pause_ohne_Pause_ab_30_wird_abgelehnt()
    {
        var msg = EntryValidator.ValidateBreak(B(0, "10:00", "10:15"), [W(1, "08:00", "16:00")], [], 30);
        Assert.Contains("mindestens 30 Minuten", msg);
    }

    [Fact]
    public void Kurze_Zusatzpause_neben_Pause_ab_30_ist_erlaubt() =>
        Assert.Null(EntryValidator.ValidateBreak(B(0, "10:00", "10:15"), [W(1, "08:00", "16:00")], [B(5, "12:00", "12:30")], 30));

    [Fact]
    public void Kurze_Zusatzpause_neben_Luecke_ab_30_ist_erlaubt() =>
        Assert.Null(EntryValidator.ValidateBreak(B(0, "10:00", "10:15"), [W(1, "08:00", "12:00"), W(2, "12:30", "16:00")], [], 30));

    [Fact]
    public void Hauptpause_kuerzen_wird_abgelehnt_wenn_sie_die_einzige_ist() =>
        Assert.NotNull(EntryValidator.ValidateBreak(B(5, "12:00", "12:20"), [W(1, "08:00", "16:00")], [B(5, "12:00", "12:30"), B(6, "10:00", "10:10")], 30));

    [Fact]
    public void Pause_mit_Ende_gleich_Beginn_ist_ungueltig() =>
        Assert.NotNull(EntryValidator.ValidateBreak(B(0, "10:00", "10:00"), [W(1, "08:00", "16:00")], [], 30));
}
