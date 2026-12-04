using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace KekyNotepad.Services;

/// <summary>
/// Updates from GitHub releases (same idea as Findo): asks for the latest release, and when it is
/// newer downloads its installer and runs it silently. The installer closes nothing itself: the app
/// quits first, and the installer starts the new version when it is done.
/// </summary>
internal static class Updater
{
    public const string Repo = "hassanein-al-kafaji/Keky";
    private const string SetupAsset = "KekyNotepad-Setup.exe";

    public static Version Current => Normalize(Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0));

    /// <summary>The number users see: 1.2, or 1.2.1 for a small fix.</summary>
    public static string Show(Version v) => v.ToString(v.Revision > 0 ? 4 : v.Build > 0 ? 3 : 2);

    /// <summary>"v1.2" becomes 1.2.0.0 so versions compare correctly; null when it is not a version.</summary>
    public static Version? ParseTag(string? tag)
    {
        return tag is not null && Version.TryParse(tag.Trim().TrimStart('v', 'V'), out var v) ? Normalize(v) : null;
    }

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

    private static HttpClient Client()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("KekyNotepad"); // GitHub refuses requests without one
        return client;
    }

    /// <summary>The newer version and its installer URL, or null (none newer, offline, or no installer attached).</summary>
    public static async Task<(string Version, string Url)?> CheckAsync()
    {
        try
        {
            using var client = Client();
            var json = await client.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest");
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var version = ParseTag(root.GetProperty("tag_name").GetString());
            string? url = null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                if (asset.GetProperty("name").GetString() == SetupAsset)
                {
                    url = asset.GetProperty("browser_download_url").GetString();
                }
            }

            if (version is null || url is null || version <= Current)
            {
                return null;
            }

            return (Show(version), url);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Downloads the installer and starts it silently. True when it started; the caller then quits.</summary>
    public static async Task<bool> InstallAsync(string url)
    {
        var setup = Path.Combine(Path.GetTempPath(), SetupAsset);
        try
        {
            using (var client = Client())
            using (var source = await client.GetStreamAsync(url))
            using (var target = File.Create(setup))
            {
                await source.CopyToAsync(target);
            }

            // A broken download (HTML error page, cut-off file) must never be run.
            var head = new byte[2];
            using (var file = File.OpenRead(setup))
            {
                if (file.Length < 1_000_000 || file.Read(head, 0, 2) != 2 || head[0] != 'M' || head[1] != 'Z')
                {
                    throw new IOException("Not an installer.");
                }
            }

            // Installed for all users (Program Files): update the same install, which asks for admin rights.
            var exe = Environment.ProcessPath ?? string.Empty;
            var allUsers = exe.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), StringComparison.OrdinalIgnoreCase);
            var arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /UPDATE=1" + (allUsers ? " /ALLUSERS" : " /CURRENTUSER");
            Process.Start(new ProcessStartInfo(setup, arguments) { UseShellExecute = true });
            return true;
        }
        catch (Exception)
        {
            try
            {
                File.Delete(setup);
            }
            catch (Exception)
            {
                // Still in use or already gone.
            }

            return false;
        }
    }

    [Conditional("DEBUG")]
    public static void SelfTest()
    {
        Debug.Assert(Show(new Version(1, 2, 0, 0)) == "1.2" && Show(new Version(2, 3, 1, 0)) == "2.3.1", "version shown");
        Debug.Assert(ParseTag("v1.2") == new Version(1, 2, 0, 0) && ParseTag("1.2.1") > ParseTag("v1.2"), "tag parse");
        Debug.Assert(ParseTag("v1.10") > ParseTag("v1.9") && ParseTag("abc") is null && ParseTag(null) is null, "tag compare");
    }
}
