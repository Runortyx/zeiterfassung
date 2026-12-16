using System.Text.Json;

namespace Zeiterfassung.Core;

/// <summary>Welche Datei eines Releases zur laufenden Installation passt.</summary>
public enum UpdatePackage { WindowsExe, LinuxTar, LinuxDeb }

public record UpdateRelease(Version Version, string PageUrl, string AssetUrl, string? Sha256);

/// <summary>Wertet die GitHub-Antwort „releases/latest“ aus.</summary>
public static class UpdateCheck
{
    public const string LatestApi = "https://api.github.com/repos/Runortyx/zeiterfassung/releases/latest";

    static bool Matches(string name, UpdatePackage p) => p switch
    {
        UpdatePackage.WindowsExe => name == "Zeiterfassung.exe",
        UpdatePackage.LinuxTar => name.EndsWith("-linux-x64.tar.gz"),
        _ => name.EndsWith("_amd64.deb"),
    };

    /// <summary>Das Release, falls es neuer ist als <paramref name="current"/> und eine passende Datei hat; sonst null (auch bei unbrauchbarer Antwort).</summary>
    public static UpdateRelease? Newer(string releaseJson, Version current, UpdatePackage package)
    {
        try
        {
            var root = JsonDocument.Parse(releaseJson).RootElement;
            if (!Version.TryParse(root.GetProperty("tag_name").GetString()?.TrimStart('v', 'V'), out var version)
                || version.CompareTo(current) <= 0)
                return null;
            foreach (var a in root.GetProperty("assets").EnumerateArray())
            {
                if (!Matches(a.GetProperty("name").GetString() ?? "", package)) continue;
                var digest = a.TryGetProperty("digest", out var d) ? d.GetString() : null;
                return new UpdateRelease(version, root.GetProperty("html_url").GetString() ?? "",
                    a.GetProperty("browser_download_url").GetString() ?? "",
                    digest is not null && digest.StartsWith("sha256:") ? digest[7..].ToLowerInvariant() : null);
            }
            return null;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}
