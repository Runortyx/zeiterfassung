using System.Text.Json;

namespace Zeiterfassung.Core;

/// <summary>Speicherunabhängige Sicherung (JSON) – funktioniert für SQLite und MariaDB gleichermaßen.</summary>
public record BackupData(int Version, DateTime CreatedUtc, BreakRules Rules, List<WorkInterval> Intervals, List<BreakEntry> Breaks, OpenStamp? Open = null)
{
    public const int CurrentVersion = 1;
    static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

    public string Serialize() => JsonSerializer.Serialize(this, Opts);

    public static BackupData Deserialize(string json)
    {
        BackupData? d;
        try { d = JsonSerializer.Deserialize<BackupData>(json, Opts); }
        catch (JsonException) { throw new InvalidDataException("Die Datei ist keine gültige Zeiterfassungs-Sicherung (kein lesbares JSON)."); }

        if (d is null || d.Version == 0 || d.Intervals is null || d.Breaks is null || d.Rules is null)
            throw new InvalidDataException("Die Datei ist keine gültige Zeiterfassungs-Sicherung (Angaben fehlen).");
        if (d.Version != CurrentVersion)
            throw new InvalidDataException($"Sicherungsformat Version {d.Version} wird von dieser App-Version nicht unterstützt.");
        return d;
    }
}
