using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public sealed class SqlStoreTests : IDisposable
{
    readonly string _path = Path.Combine(Path.GetTempPath(), $"zeit-test-{Guid.NewGuid():N}.db");
    static readonly DateOnly D = new(2026, 12, 14);

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }

    [Fact]
    public void Speichern_Laden_Bearbeiten_Loeschen()
    {
        var store = SqlStore.Sqlite(_path);
        var id = store.Save(new WorkInterval(0, D, new(8, 0), new(12, 0), "a"));
        store.Save(new WorkInterval(0, D.AddDays(40), new(8, 0), new(9, 0)));
        var bid = store.Save(new BreakEntry(0, D, new(10, 0), new(10, 15)));

        var (w, b) = store.Load(D, D);
        Assert.Equal(new WorkInterval(id, D, new(8, 0), new(12, 0), "a"), Assert.Single(w));
        Assert.Equal(bid, Assert.Single(b).Id);

        store.Save(w[0] with { End = new(13, 0) });
        Assert.Equal(new TimeOnly(13, 0), store.Load(D, D).Intervals[0].End);

        store.DeleteInterval(id);
        store.DeleteBreak(bid);
        Assert.Empty(store.Load(D, D).Intervals);
        Assert.Empty(store.Load(D, D).Breaks);
        Assert.Single(store.Load(DateOnly.MinValue, DateOnly.MaxValue).Intervals);
    }

    [Fact]
    public void ReplaceAll_ersetzt_den_kompletten_Bestand()
    {
        var store = SqlStore.Sqlite(_path);
        store.Save(new WorkInterval(0, D, new(8, 0), new(12, 0)));

        store.ReplaceAll([new(7, D.AddDays(1), new(9, 0), new(10, 0))], [new(8, D.AddDays(1), new(9, 15), new(9, 30))], null);

        var (w, b) = store.Load(DateOnly.MinValue, DateOnly.MaxValue);
        Assert.Equal(D.AddDays(1), Assert.Single(w).Date);
        Assert.Single(b);
    }
}
