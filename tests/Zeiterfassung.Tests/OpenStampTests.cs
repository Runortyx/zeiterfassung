using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public sealed class OpenStampTests : IDisposable
{
    static readonly DateOnly D = new(2026, 12, 14);
    static readonly OpenStamp Kommt = new(D, new(8, 0), "Büro");
    readonly string _path = Path.Combine(Path.GetTempPath(), $"zeit-open-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }

    [Fact]
    public void Geht_am_selben_Tag_ergibt_Intervall_mit_Notiz()
    {
        var w = Kommt.CloseAt(D.ToDateTime(new TimeOnly(16, 30, 45)));
        Assert.Equal(new WorkInterval(0, D, new(8, 0), new(16, 30), "Büro"), w);
    }

    [Fact]
    public void Geht_nach_Mitternacht_bleibt_beim_Tag_des_Kommt()
    {
        var nacht = new OpenStamp(D, new(22, 0));
        var w = nacht.CloseAt(D.AddDays(1).ToDateTime(new TimeOnly(6, 0)));
        Assert.Equal(new WorkInterval(0, D, new(22, 0), new(6, 0)), w);
    }

    [Theory]
    [InlineData(0, 8, 0)]    // gleiche Minute
    [InlineData(0, 7, 59)]   // vor dem Kommt
    [InlineData(1, 8, 0)]    // genau 24 h
    [InlineData(2, 9, 0)]    // vergessen
    public void Geht_nicht_moeglich_wenn_Dauer_null_negativ_oder_ab_24h(int tage, int h, int m)
    {
        Assert.Null(Kommt.CloseAt(D.AddDays(tage).ToDateTime(new TimeOnly(h, m))));
    }

    [Theory]
    [InlineData(0, 19, 59, false)]
    [InlineData(0, 20, 0, true)]
    [InlineData(1, 7, 0, true)]
    public void Hinweis_ab_12_Stunden_offen(int tage, int h, int m, bool erwartet)
    {
        Assert.Equal(erwartet, Kommt.IsOverdue(D.AddDays(tage).ToDateTime(new TimeOnly(h, m))));
    }

    [Fact]
    public void Kommt_innerhalb_eines_Intervalls_wird_abgelehnt()
    {
        var vorhanden = new[] { new WorkInterval(1, D, new(7, 0), new(9, 0)) };
        Assert.Contains("07:00–09:00", EntryValidator.ValidateClockIn(Kommt, vorhanden));
        Assert.Null(EntryValidator.ValidateClockIn(Kommt with { Start = new(9, 0) }, vorhanden));
    }

    [Fact]
    public void Store_speichert_laedt_und_schliesst_den_Stempel()
    {
        var store = SqlStore.Sqlite(_path);
        Assert.Null(store.LoadOpen());

        store.SaveOpen(Kommt);
        store.SaveOpen(Kommt with { Start = new(8, 15) });   // ersetzt, nie zwei offene
        Assert.Equal(Kommt with { Start = new(8, 15) }, store.LoadOpen());

        var id = store.CloseOpen(new WorkInterval(0, D, new(8, 15), new(17, 0), "Büro"));
        Assert.Null(store.LoadOpen());
        Assert.Equal(id, Assert.Single(store.Load(D, D).Intervals).Id);

        store.SaveOpen(Kommt);
        store.SaveOpen(null);
        Assert.Null(store.LoadOpen());
    }

    [Fact]
    public void ReplaceAll_uebernimmt_den_Stempel()
    {
        var store = SqlStore.Sqlite(_path);
        store.SaveOpen(Kommt);
        store.ReplaceAll([], [], null);
        Assert.Null(store.LoadOpen());
        store.ReplaceAll([], [], Kommt);
        Assert.Equal(Kommt, store.LoadOpen());
    }

    [Fact]
    public void Sicherung_enthaelt_Stempel_und_alte_Sicherungen_bleiben_lesbar()
    {
        var data = new BackupData(BackupData.CurrentVersion, DateTime.UtcNow, new BreakRules(), [], [], Kommt);
        Assert.Equal(Kommt, BackupData.Deserialize(data.Serialize()).Open);

        var alt = """{"Version":1,"CreatedUtc":"2026-12-01T00:00:00Z","Rules":{"DefaultBreakMinutes":30,"DefaultThresholdMinutes":0},"Intervals":[],"Breaks":[]}""";
        Assert.Null(BackupData.Deserialize(alt).Open);
    }
}
