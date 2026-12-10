using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace OpenNetMeter.Services;

public static class UpdateChecker
{
    public static async Task<(Version? latestVersion, string? downloadUrl)> CheckForUpdatesAsync()
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Add("User-Agent", "OpenNetMeter");

        using var response = await client.GetAsync($"https://api.github.com/repos/Ashfaaq18/OpenNetMeter/releases/latest");
        if (!response.IsSuccessStatusCode)
        {
            return (null, null);
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);
        return ParseLatestRelease(document.RootElement);
    }

    internal static (Version? latestVersion, string? downloadUrl) ParseLatestRelease(JsonElement root)
    {
        if (!root.TryGetProperty("tag_name", out JsonElement tagElement))
        {
            return (null, null);
        }

        string? latestTag = tagElement.GetString();
        if (string.IsNullOrWhiteSpace(latestTag))
        {
            return (null, null);
        }

        string normalizedVersion = latestTag.Trim();
        if (normalizedVersion.StartsWith('v') || normalizedVersion.StartsWith('V'))
        {
            normalizedVersion = normalizedVersion[1..];
        }

        if (!Version.TryParse(normalizedVersion, out Version? latestVersion))
        {
            return (null, null);
        }

        string? expectedAssetName = $"OpenNetMeter-{normalizedVersion}.msi";
        string? onlyMsiUrl = null;
        int msiCount = 0;

        if (root.TryGetProperty("assets", out JsonElement assetsElement) &&
            assetsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement asset in assetsElement.EnumerateArray())
            {
                if (asset.ValueKind != JsonValueKind.Object ||
                    !asset.TryGetProperty("name", out JsonElement nameElement) ||
                    !asset.TryGetProperty("browser_download_url", out JsonElement downloadUrlElement))
                {
                    continue;
                }

                string? assetName = nameElement.GetString();
                string? candidateUrl = downloadUrlElement.GetString();
                if (assetName == null ||
                    !assetName.EndsWith(".msi", StringComparison.OrdinalIgnoreCase) ||
                    !IsTrustedDownloadUrl(candidateUrl))
                {
                    continue;
                }

                // The MSI build has one canonical name. Prefer it if a release also contains
                // packages for other architectures or installation methods.
                if (string.Equals(assetName, expectedAssetName, StringComparison.OrdinalIgnoreCase))
                {
                    return (latestVersion, candidateUrl);
                }

                onlyMsiUrl = candidateUrl;
                msiCount++;
            }
        }

        // Never guess when several non-canonical MSIs are present: downloading the wrong
        // installer is worse than asking the user to choose one on the release page.
        return (latestVersion, msiCount == 1 ? onlyMsiUrl : null);
    }

    private static bool IsTrustedDownloadUrl(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) &&
               uri.Scheme == Uri.UriSchemeHttps &&
               string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);
    }
}
