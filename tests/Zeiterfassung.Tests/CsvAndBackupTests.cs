using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public class CsvAndBackupTests
{
    static readonly DateOnly Mon = new(2026, 12, 14);

    static PeriodSummary Sample()
    {
        WorkInterval[] w =
        [
            new(1, Mon, new(8, 0), new(16, 30), "Büro; Projekt \"A\""),
            new(2, Mon.AddDays(1), new(8, 0), new(16, 0)),
        ];
        BreakEntry[] b = [new(3, Mon.AddDays(1), new(12, 0), new(12, 45), "Mittag")];
        return PeriodSummary.Calculate(Period.Of(PeriodKind.Week, Mon), w, b, new BreakRules());
    }

    [Fact]
    public void Csv_enthaelt_Zeitraum_Intervalle_Pausen_und_Summen()
    {
        var csv = CsvExporter.Create(Sample());
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.StartsWith("Zeitraum;14.12.2026;20.12.2026", lines[0]);
        Assert.Contains(lines, l => l.StartsWith("14.12.2026;Arbeit;08:00;16:30;8:30;0:30;8:00;"));
        Assert.Contains(lines, l => l.StartsWith("14.12.2026;Tagessumme;;;8:30;0:30;8:00;8,00;Standardpause"));
        Assert.Contains(lines, l => l.StartsWith("15.12.2026;Pause;12:00;12:45;;0:45;;;erfasst;Mittag"));
        Assert.Contains(lines, l => l.StartsWith("Gesamt;;;;16:30;1:15;15:15;15,25"));
    }

    [Fact]
    public void Csv_maskiert_Semikolon_und_Anfuehrungszeichen() =>
        Assert.Contains("\"Büro; Projekt \"\"A\"\"\"", CsvExporter.Create(Sample()));

    [Fact]
    public void Csv_markiert_Folgetag() =>
        Assert.Contains("06:00 (+1)", CsvExporter.Create(PeriodSummary.Calculate(Period.Of(PeriodKind.Day, Mon),
            [new(1, Mon, new(22, 0), new(6, 0))], [], new BreakRules())));

    [Fact]
    public void Backup_Rundreise_erhaelt_alle_Daten()
    {
        var data = new BackupData(BackupData.CurrentVersion, DateTime.UtcNow, new BreakRules(45, 360),
            [new(1, Mon, new(22, 0), new(6, 0), "Nacht")], [new(2, Mon, new(2, 0), new(2, 30))]);

        var back = BackupData.Deserialize(data.Serialize());

        Assert.Equal(data.Rules, back.Rules);
        Assert.Equal(data.Intervals, back.Intervals);
        Assert.Equal(data.Breaks, back.Breaks);
    }

    [Theory]
    [InlineData("kein json")]
    [InlineData("{}")]
    [InlineData("{\"Version\":99,\"Intervals\":[],\"Breaks\":[]}")]
    public void Ungueltige_Sicherung_wird_mit_Meldung_abgelehnt(string json)
    {
        var ex = Assert.Throws<InvalidDataException>(() => BackupData.Deserialize(json));
        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
    }
}
