using System.Text.Json;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

public class UpdateCheckerTests
{
    [Fact]
    public void ParseLatestRelease_SelectsCanonicalMsiInsteadOfFirstAsset()
    {
        using var document = JsonDocument.Parse("""
            {
              "tag_name": "v0.16.2",
              "assets": [
                {
                  "name": "OpenNetMeter-0.16.2.msix",
                  "browser_download_url": "https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.16.2/OpenNetMeter-0.16.2.msix"
                },
                {
                  "name": "OpenNetMeter-0.16.2.msi",
                  "browser_download_url": "https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.16.2/OpenNetMeter-0.16.2.msi"
                }
              ]
            }
            """);

        var (version, url) = UpdateChecker.ParseLatestRelease(document.RootElement);

        Assert.Equal(new Version(0, 16, 2), version);
        Assert.Equal("https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.16.2/OpenNetMeter-0.16.2.msi", url);
    }

    [Fact]
    public void ParseLatestRelease_PrefersCanonicalMsiWhenSeveralMsisExist()
    {
        using var document = JsonDocument.Parse("""
            {
              "tag_name": "0.17.0",
              "assets": [
                {
                  "name": "OpenNetMeter-0.17.0-win-arm64.msi",
                  "browser_download_url": "https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.17.0/OpenNetMeter-0.17.0-win-arm64.msi"
                },
                {
                  "name": "OpenNetMeter-0.17.0.msi",
                  "browser_download_url": "https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.17.0/OpenNetMeter-0.17.0.msi"
                }
              ]
            }
            """);

        var (_, url) = UpdateChecker.ParseLatestRelease(document.RootElement);

        Assert.Equal("https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.17.0/OpenNetMeter-0.17.0.msi", url);
    }

    [Fact]
    public void ParseLatestRelease_DoesNotGuessBetweenAmbiguousMsis()
    {
        using var document = JsonDocument.Parse("""
            {
              "tag_name": "v0.17.0",
              "assets": [
                {
                  "name": "OpenNetMeter-win-x86.msi",
                  "browser_download_url": "https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.17.0/OpenNetMeter-win-x86.msi"
                },
                {
                  "name": "OpenNetMeter-win-arm64.msi",
                  "browser_download_url": "https://github.com/Ashfaaq18/OpenNetMeter/releases/download/v0.17.0/OpenNetMeter-win-arm64.msi"
                }
              ]
            }
            """);

        var (version, url) = UpdateChecker.ParseLatestRelease(document.RootElement);

        Assert.Equal(new Version(0, 17, 0), version);
        Assert.Null(url);
    }

    [Fact]
    public void ParseLatestRelease_RejectsNonGithubAndInsecureDownloadUrls()
    {
        using var document = JsonDocument.Parse("""
            {
              "tag_name": "v0.17.0",
              "assets": [
                {
                  "name": "OpenNetMeter-0.17.0.msi",
                  "browser_download_url": "https://example.com/OpenNetMeter-0.17.0.msi"
                }
              ]
            }
            """);

        var (_, url) = UpdateChecker.ParseLatestRelease(document.RootElement);

        Assert.Null(url);
    }

    [Theory]
    [InlineData("not-a-version")]
    [InlineData("")]
    public void ParseLatestRelease_RejectsInvalidTags(string tag)
    {
        using var document = JsonDocument.Parse($$"""
            {
              "tag_name": {{JsonSerializer.Serialize(tag)}},
              "assets": []
            }
            """);

        var (version, url) = UpdateChecker.ParseLatestRelease(document.RootElement);

        Assert.Null(version);
        Assert.Null(url);
    }
}
