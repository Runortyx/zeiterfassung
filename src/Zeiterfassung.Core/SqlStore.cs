using System.Data.Common;
using System.Globalization;
using Microsoft.Data.Sqlite;
using MySqlConnector;

namespace Zeiterfassung.Core;

/// <summary>Ein Speicher für SQLite (lokal) und MariaDB (≥ 10.5, wegen INSERT … RETURNING). Datum/Zeit als Text: yyyy-MM-dd / HH:mm.</summary>
public sealed class SqlStore
{
    readonly Func<DbConnection> _factory;

    SqlStore(Func<DbConnection> factory, bool maria)
    {
        _factory = factory;
        var id = maria ? "BIGINT AUTO_INCREMENT PRIMARY KEY" : "INTEGER PRIMARY KEY AUTOINCREMENT";
        using var c = Open();
        foreach (var t in new[] { "ze_intervals", "ze_breaks" })
        {
            Exec(c, $"CREATE TABLE IF NOT EXISTS {t} (id {id}, work_date CHAR(10) NOT NULL, t_start CHAR(5) NOT NULL, t_end CHAR(5) NOT NULL, note TEXT NOT NULL)");
            Exec(c, $"CREATE INDEX IF NOT EXISTS ix_{t}_date ON {t} (work_date)");
        }
        // Eigene Tabelle statt t_end NULL: keine Migration, ältere App-Versionen ignorieren sie einfach.
        Exec(c, "CREATE TABLE IF NOT EXISTS ze_open (work_date CHAR(10) NOT NULL, t_start CHAR(5) NOT NULL, note TEXT NOT NULL)");
    }

    public static SqlStore Sqlite(string path) =>
        new(() => new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString()), false);

    public static SqlStore MariaDb(string connectionString) => new(() => new MySqlConnection(connectionString), true);

    DbConnection Open()
    {
        var c = _factory();
        c.Open();
        return c;
    }

    static object? Exec(DbConnection c, string sql, DbTransaction? tx = null, params object[] args)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = tx;
        for (int i = 0; i < args.Length; i++)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = "@p" + i;
            p.Value = args[i];
            cmd.Parameters.Add(p);
        }
        return cmd.ExecuteScalar();
    }

    static object[] Values(DateOnly d, TimeOnly s, TimeOnly e, string note) =>
        [d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), TimeInput.FormatTime(s), TimeInput.FormatTime(e), note ?? ""];

    long Upsert(string table, long id, object[] v, DbConnection? conn = null, DbTransaction? tx = null, bool keepId = false)
    {
        using var own = conn is null ? Open() : null;
        var c = conn ?? own!;
        if (id == 0 || keepId)
        {
            var cols = keepId ? "id, " : "";
            var vals = keepId ? "@p4, " : "";
            return Convert.ToInt64(Exec(c, $"INSERT INTO {table} ({cols}work_date, t_start, t_end, note) VALUES ({vals}@p0, @p1, @p2, @p3) RETURNING id", tx, [.. v, id]));
        }
        Exec(c, $"UPDATE {table} SET work_date=@p0, t_start=@p1, t_end=@p2, note=@p3 WHERE id=@p4", tx, [.. v, id]);
        return id;
    }

    public long Save(WorkInterval w) => Upsert("ze_intervals", w.Id, Values(w.Date, w.Start, w.End, w.Note));
    public long Save(BreakEntry b) => Upsert("ze_breaks", b.Id, Values(b.Date, b.Start, b.End, b.Note));

    public void DeleteInterval(long id) { using var c = Open(); Exec(c, "DELETE FROM ze_intervals WHERE id=@p0", null, id); }
    public void DeleteBreak(long id) { using var c = Open(); Exec(c, "DELETE FROM ze_breaks WHERE id=@p0", null, id); }

    public (List<WorkInterval> Intervals, List<BreakEntry> Breaks) Load(DateOnly from, DateOnly to)
    {
        using var c = Open();
        List<(long, DateOnly, TimeOnly, TimeOnly, string)> Read(string table)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = $"SELECT id, work_date, t_start, t_end, note FROM {table} WHERE work_date BETWEEN @f AND @t ORDER BY work_date, t_start";
            foreach (var (n, v) in new[] { ("@f", from), ("@t", to) })
            {
                var p = cmd.CreateParameter();
                p.ParameterName = n;
                p.Value = v.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                cmd.Parameters.Add(p);
            }
            using var r = cmd.ExecuteReader();
            var list = new List<(long, DateOnly, TimeOnly, TimeOnly, string)>();
            while (r.Read())
                list.Add((Convert.ToInt64(r.GetValue(0)), DateOnly.ParseExact(r.GetString(1), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    TimeOnly.ParseExact(r.GetString(2), "HH:mm", CultureInfo.InvariantCulture),
                    TimeOnly.ParseExact(r.GetString(3), "HH:mm", CultureInfo.InvariantCulture), r.GetString(4)));
            return list;
        }
        return (Read("ze_intervals").Select(x => new WorkInterval(x.Item1, x.Item2, x.Item3, x.Item4, x.Item5)).ToList(),
                Read("ze_breaks").Select(x => new BreakEntry(x.Item1, x.Item2, x.Item3, x.Item4, x.Item5)).ToList());
    }

    public OpenStamp? LoadOpen()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT work_date, t_start, note FROM ze_open ORDER BY work_date DESC, t_start DESC";
        using var r = cmd.ExecuteReader();
        return r.Read()
            ? new OpenStamp(DateOnly.ParseExact(r.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                TimeOnly.ParseExact(r.GetString(1), "HH:mm", CultureInfo.InvariantCulture), r.GetString(2))
            : null;
    }

    static void WriteOpen(DbConnection c, DbTransaction tx, OpenStamp? o)
    {
        Exec(c, "DELETE FROM ze_open", tx);
        if (o is not null)
            Exec(c, "INSERT INTO ze_open (work_date, t_start, note) VALUES (@p0, @p1, @p2)", tx,
                o.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), TimeInput.FormatTime(o.Start), o.Note ?? "");
    }

    /// <summary>Setzt die offene „Kommt“-Buchung (ersetzt eine vorhandene); null entfernt sie.</summary>
    public void SaveOpen(OpenStamp? o)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        WriteOpen(c, tx, o);
        tx.Commit();
    }

    /// <summary>„Geht“: speichert das Intervall und entfernt die offene Buchung in einem Schritt.</summary>
    public long CloseOpen(WorkInterval w)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        var id = Upsert("ze_intervals", w.Id, Values(w.Date, w.Start, w.End, w.Note), c, tx);
        WriteOpen(c, tx, null);
        tx.Commit();
        return id;
    }

    public (List<WorkInterval> Intervals, List<BreakEntry> Breaks) LoadAll() => Load(DateOnly.MinValue, DateOnly.MaxValue);

    /// <summary>Ersetzt den gesamten Bestand atomar (alles oder nichts) – für Wiederherstellung und Übertragung.</summary>
    public void ReplaceAll(IEnumerable<WorkInterval> intervals, IEnumerable<BreakEntry> breaks, OpenStamp? open)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        Exec(c, "DELETE FROM ze_intervals", tx);
        Exec(c, "DELETE FROM ze_breaks", tx);
        foreach (var w in intervals) Upsert("ze_intervals", w.Id, Values(w.Date, w.Start, w.End, w.Note), c, tx, keepId: w.Id > 0);
        foreach (var b in breaks) Upsert("ze_breaks", b.Id, Values(b.Date, b.Start, b.End, b.Note), c, tx, keepId: b.Id > 0);
        WriteOpen(c, tx, open);
        tx.Commit();
    }
}
