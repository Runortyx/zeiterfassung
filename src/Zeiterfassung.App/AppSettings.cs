using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MySqlConnector;
using Zeiterfassung.Core;

namespace Zeiterfassung.App;

/// <summary>Einstellungen in %LOCALAPPDATA%\Zeiterfassung (Windows) bzw. ~/.local/share/Zeiterfassung (Linux).
/// MariaDB-Passwort: unter Windows per DPAPI verschlüsselt, unter Linux nur durch Dateirechte 600 geschützt.</summary>
public class AppSettings
{
    // ZEITERFASSUNG_DATA: anderer Datenordner (z. B. für Tests oder eine portable Nutzung vom USB-Stick)
    public static readonly string Folder = Environment.GetEnvironmentVariable("ZEITERFASSUNG_DATA") is { Length: > 0 } custom ? custom
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Zeiterfassung");
    public static readonly string BackupFolder = Path.Combine(Folder, "Sicherungen");
    public static readonly string LocalDbPath = Path.Combine(Folder, "zeiterfassung.db");
    static readonly string FilePath = Path.Combine(Folder, "settings.json");

    public BreakRules Rules { get; set; } = new();
    public bool UseMariaDb { get; set; }
    public bool CheckForUpdates { get; set; } = true;
    public bool DarkMode { get; set; }
    public string DbHost { get; set; } = "localhost";
    public int DbPort { get; set; } = 3306;
    public string DbName { get; set; } = "zeiterfassung";
    public string DbUser { get; set; } = "";
    public string DbPasswordProtected { get; set; } = "";

    public static AppSettings Load()
    {
        Directory.CreateDirectory(Folder);
        if (!File.Exists(FilePath)) return new();
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new(); }
        catch (JsonException) { return new(); } // shortcut: defekte Einstellungen -> Standardwerte; Daten liegen separat und bleiben unberührt
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite); // enthält ggf. das Passwort
        File.Move(tmp, FilePath, overwrite: true);
    }

    // shortcut: unter Linux kein Schlüsselbund (libsecret), nur Dateirechte 600; bei Bedarf Secret Service anbinden
    const string PlainPrefix = "plain:";

    public string Password
    {
        get
        {
            if (DbPasswordProtected.Length == 0) return "";
            if (DbPasswordProtected.StartsWith(PlainPrefix))
                return Encoding.UTF8.GetString(Convert.FromBase64String(DbPasswordProtected[PlainPrefix.Length..]));
            if (!OperatingSystem.IsWindows()) return ""; // DPAPI-Wert aus Windows: hier nicht lesbar, Passwort neu eingeben
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(DbPasswordProtected), null, DataProtectionScope.CurrentUser));
        }
        set => DbPasswordProtected = value.Length == 0 ? ""
            : OperatingSystem.IsWindows()
                ? Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser))
                : PlainPrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
    }

    public string MariaDbConnectionString() => new MySqlConnectionStringBuilder
    {
        Server = DbHost, Port = (uint)DbPort, Database = DbName, UserID = DbUser, Password = Password,
        ConnectionTimeout = 5, SslMode = MySqlSslMode.Preferred,
    }.ConnectionString;

    public string StoreDescription => UseMariaDb ? $"MariaDB: {DbUser}@{DbHost}:{DbPort}/{DbName}" : $"Lokal: {LocalDbPath}";
}
