using Zeiterfassung.Core;

namespace Zeiterfassung.Tests;

public class UpdateCheckTests
{
    // Aufbau wie die Antwort von api.github.com/repos/<konto>/<repo>/releases/latest
    const string Json = """
    {
      "tag_name": "v1.3.0",
      "html_url": "https://github.com/Runortyx/zeiterfassung/releases/tag/v1.3.0",
      "assets": [
        { "name": "Zeiterfassung.exe", "browser_download_url": "https://example.test/Zeiterfassung.exe", "digest": "sha256:AABB" },
        { "name": "Zeiterfassung-1.3.0-linux-x64.tar.gz", "browser_download_url": "https://example.test/linux.tar.gz", "digest": "sha256:ccdd" },
        { "name": "zeiterfassung_1.3.0_amd64.deb", "browser_download_url": "https://example.test/z.deb" }
      ]
    }
    """;

    [Fact]
    public void Neuere_Version_wird_mit_passender_Datei_gemeldet()
    {
        var r = UpdateCheck.Newer(Json, new Version(1, 2, 0), UpdatePackage.WindowsExe);
        Assert.NotNull(r);
        Assert.Equal(new Version(1, 3, 0), r.Version);
        Assert.Equal("https://example.test/Zeiterfassung.exe", r.AssetUrl);
        Assert.Equal("https://github.com/Runortyx/zeiterfassung/releases/tag/v1.3.0", r.PageUrl);
        Assert.Equal("aabb", r.Sha256);
    }

    [Theory]
    [InlineData(UpdatePackage.LinuxTar, "https://example.test/linux.tar.gz")]
    [InlineData(UpdatePackage.LinuxDeb, "https://example.test/z.deb")]
    public void Linux_waehlt_tar_oder_deb(UpdatePackage package, string url)
    {
        var r = UpdateCheck.Newer(Json, new Version(1, 2, 0), package);
        Assert.Equal(url, r?.AssetUrl);
    }

    [Fact]
    public void Ohne_Pruefsumme_ist_Sha256_null()
    {
        Assert.Null(UpdateCheck.Newer(Json, new Version(1, 2, 0), UpdatePackage.LinuxDeb)?.Sha256);
    }

    [Theory]
    [InlineData(1, 3, 0)]
    [InlineData(1, 4, 0)]
    [InlineData(2, 0, 0)]
    public void Gleiche_oder_neuere_installierte_Version_meldet_nichts(int a, int b, int c)
    {
        Assert.Null(UpdateCheck.Newer(Json, new Version(a, b, c), UpdatePackage.WindowsExe));
    }

    [Fact]
    public void Versionsvergleich_ist_numerisch_nicht_alphabetisch()
    {
        var json = Json.Replace("v1.3.0", "v1.10.0");
        Assert.NotNull(UpdateCheck.Newer(json, new Version(1, 9, 0), UpdatePackage.WindowsExe));
    }

    [Fact]
    public void Release_ohne_passende_Datei_meldet_nichts()
    {
        var json = Json.Replace("zeiterfassung_1.3.0_amd64.deb", "anderes.zip");
        Assert.Null(UpdateCheck.Newer(json, new Version(1, 2, 0), UpdatePackage.LinuxDeb));
    }

    [Theory]
    [InlineData("")]
    [InlineData("kein json")]
    [InlineData("""{"message":"API rate limit exceeded"}""")]
    [InlineData("""{"tag_name":"nightly","assets":[]}""")]
    public void Unbrauchbare_Antwort_meldet_nichts_statt_abzustuerzen(string json)
    {
        Assert.Null(UpdateCheck.Newer(json, new Version(1, 2, 0), UpdatePackage.WindowsExe));
    }
}
