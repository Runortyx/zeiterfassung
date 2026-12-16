using System.ComponentModel;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Zeiterfassung.Core;

namespace Zeiterfassung.App;

/// <summary>Sucht auf GitHub nach einer neueren Version und installiert sie.</summary>
public static class Updater
{
    static readonly Version v = typeof(Updater).Assembly.GetName().Version ?? new(0, 0, 0);
    public static readonly Version Current = new(v.Major, v.Minor, Math.Max(v.Build, 0));
    static readonly string Exe = Environment.ProcessPath ?? "";

    static readonly HttpClient Http = CreateClient();
    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Zeiterfassung", Current.ToString())); // GitHub verlangt einen User-Agent
        return c;
    }

    /// <summary>.deb-Installationen liegen unter /usr und werden über den Paketmanager aktualisiert, alles andere tauscht die eigene Datei aus.</summary>
    public static UpdatePackage Package =>
        OperatingSystem.IsWindows() ? UpdatePackage.WindowsExe
        : Exe.StartsWith("/usr/") ? UpdatePackage.LinuxDeb : UpdatePackage.LinuxTar;

    /// <summary>Reste eines früheren Updates entfernen.</summary>
    public static void CleanUp()
    {
        try { File.Delete(Exe + ".old"); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Neuere Version oder null. Netzwerkfehler werfen eine Ausnahme (beim automatischen Prüfen still ignorieren).</summary>
    public static async Task<UpdateRelease?> CheckAsync()
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, UpdateCheck.LatestApi);
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var res = await Http.SendAsync(req, cts.Token);
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return null; // noch kein Release
        res.EnsureSuccessStatusCode();
        return UpdateCheck.Newer(await res.Content.ReadAsStringAsync(cts.Token), Current, Package);
    }

    static async Task<string> DownloadAsync(UpdateRelease r, string target)
    {
        await using (var src = await Http.GetStreamAsync(r.AssetUrl))
        await using (var dst = File.Create(target))
            await src.CopyToAsync(dst);
        if (r.Sha256 is { } expected)
        {
            await using var f = File.OpenRead(target);
            var actual = Convert.ToHexStringLower(await SHA256.HashDataAsync(f));
            if (actual != expected)
            {
                f.Close();
                File.Delete(target);
                throw new InvalidDataException("Die heruntergeladene Datei ist beschädigt oder verändert (Prüfsumme stimmt nicht). Das Update wurde nicht installiert.");
            }
        }
        return target;
    }

    /// <summary>Installiert das Update. true = neue Version wurde gestartet, die App soll sich beenden.
    /// false = Installation an das System übergeben (Paketinstallation öffnet sich), Meldung in <paramref name="info"/>.</summary>
    public static async Task<(bool Restart, string Info)> InstallAsync(UpdateRelease r)
    {
        if (Package == UpdatePackage.LinuxDeb) return await InstallDebAsync(r);

        var newFile = Exe + ".new";
        if (Package == UpdatePackage.WindowsExe) await DownloadAsync(r, newFile);
        else
        {
            var tgz = await DownloadAsync(r, Path.Combine(Path.GetTempPath(), $"zeiterfassung-{r.Version}.tar.gz"));
            await using (var gz = new GZipStream(File.OpenRead(tgz), CompressionMode.Decompress))
            await using (var tar = new TarReader(gz))
            {
                while (await tar.GetNextEntryAsync() is { } entry)
                    if (entry.Name.EndsWith("/Zeiterfassung")) { await entry.ExtractToFileAsync(newFile, true); break; }
            }
            File.Delete(tgz);
            if (!File.Exists(newFile)) throw new InvalidDataException("Im Linux-Paket fehlt das Programm.");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(newFile, (UnixFileMode)0b111_101_101); // 755
        }
        // Eine laufende Programmdatei darf umbenannt, aber nicht überschrieben werden
        File.Move(Exe, Exe + ".old", overwrite: true);
        File.Move(newFile, Exe);
        Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false });
        return (true, "");
    }

    static async Task<(bool, string)> InstallDebAsync(UpdateRelease r)
    {
        var deb = await DownloadAsync(r, Path.Combine(Path.GetTempPath(), $"zeiterfassung_{r.Version}_amd64.deb"));
        try
        {
            // pkexec fragt grafisch nach dem Passwort; apt löst Abhängigkeiten auf
            using var p = Process.Start(new ProcessStartInfo("pkexec", ["apt-get", "install", "-y", deb]) { UseShellExecute = false })!;
            await p.WaitForExitAsync();
            if (p.ExitCode == 0)
            {
                Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false });
                return (true, "");
            }
        }
        catch (Win32Exception) { } // kein pkexec vorhanden
        return (false, deb);
    }
}
