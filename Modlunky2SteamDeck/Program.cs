using Modlunky2SteamDeck.Utils;

namespace Modlunky2SteamDeck;

internal abstract class Program
{
    // App id of the shortcut made by v1.x. Steam maps it to Proton in config.vdf, so the native build needs its own id:
    // reusing the old one would run the AppImage through Proton.
    private const uint OldAppId = 3921648026;
    private const uint AppId = 3921648027;

    private const string AssetName = "modlunky2-x86_64.AppImage";
    private const string OldExeSuffix = "/Spelunky 2/modlunky2.exe";

    private static async Task Main()
    {
        Console.WriteLine("Modlunky2SteamDeck started");

        var home = Environment.GetEnvironmentVariable("HOME") ?? "/home/deck";
        var steamPath = $"{home}/.local/share/Steam";
        var userDataPath = $"{steamPath}/userdata";
        if (!Directory.Exists(userDataPath))
            throw new Exception($"Steam was not found at {steamPath}.");

        if (!Directory.Exists($"{steamPath}/steamapps/common/Spelunky 2"))
            Console.WriteLine("Spelunky 2 was not found on the internal storage, make sure it is installed.");

        var installPath = $"{home}/Applications";
        var appImagePath = $"{installPath}/{AssetName}";
        if (File.Exists(appImagePath))
        {
            Console.WriteLine($"{appImagePath} already exists, skipping the download.");
        }
        else
        {
            Console.WriteLine("Downloading latest Modlunky2 release from GitHub..");
            Directory.CreateDirectory(installPath);
            await GithubUtil.DownloadLatestRelease("spelunky-fyi", "modlunky2", AssetName, appImagePath);
        }

        Console.WriteLine("Adding Modlunky2 shortcut and grid images for all Steam users");
        foreach (var userPath in Directory.GetDirectories(userDataPath))
        {
            // Folders like "0" and "anonymous" are not real users
            if (!uint.TryParse(Path.GetFileName(userPath), out var userId) || userId == 0)
                continue;

            var gridPath = $"{userPath}/config/grid";
            ZipUtil.UnzipGridImages("Modlunky2SteamDeck.modlunky_grid.zip", gridPath, $"{OldAppId}", $"{AppId}");
            AddShortcut($"{userPath}/config/shortcuts.vdf", appImagePath, $"{gridPath}/{AppId}_icon.ico");
        }

        Console.WriteLine("Modlunky2SteamDeck installed successfully!");
        Console.WriteLine("Launch Spelunky 2 from Steam once before using Modlunky2, if you have not done so yet.");
    }

    private static void AddShortcut(string shortcutsPath, string appImagePath, string iconPath)
    {
        var exists = File.Exists(shortcutsPath);
        var root = exists ? BinaryVdf.Parse(File.ReadAllBytes(shortcutsPath)) : new VdfNode();

        var shortcuts = root.Find("shortcuts");
        if (shortcuts == null)
            root.Children.Add(shortcuts = new VdfNode { Type = VdfNode.MapType, Name = "shortcuts" });

        var exe = $"\"{appImagePath}\"";
        if (shortcuts.Children.Any(s => s.Find("exe")?.Text == exe))
        {
            Console.WriteLine("Shortcut already exists for user, skipping..");
            return;
        }

        // Turn a v1.x shortcut into the new one, so people who reinstall don't end up with two
        var shortcut = shortcuts.Children.Find(s =>
            s.Find("exe")?.Text.Trim('"').EndsWith(OldExeSuffix, StringComparison.Ordinal) == true);
        if (shortcut == null)
        {
            var indices = shortcuts.Children.Select(s => int.TryParse(s.Name, out var i) ? i : -1);
            shortcut = new VdfNode { Type = VdfNode.MapType, Name = $"{indices.DefaultIfEmpty(-1).Max() + 1}" };
            shortcut.Set("AllowDesktopConfig", 1);
            shortcut.Set("AllowOverlay", 1);
            shortcuts.Children.Add(shortcut);
        }
        else
        {
            Console.WriteLine("Replacing the old Proton shortcut");
        }

        shortcut.Set("appid", AppId);
        shortcut.Set("AppName", "Modlunky2");
        shortcut.Set("Exe", exe);
        shortcut.Set("StartDir", $"\"{Path.GetDirectoryName(appImagePath)}/\"");
        shortcut.Set("icon", iconPath);

        if (exists)
            File.Copy(shortcutsPath, $"{shortcutsPath}.{DateTime.Now:yyyyMMddHHmmss}.backup");

        var tempPath = $"{shortcutsPath}.new";
        File.WriteAllBytes(tempPath, BinaryVdf.Serialize(root));
        File.Move(tempPath, shortcutsPath, true);
        Console.WriteLine("Wrote Modlunky2 shortcut");
    }
}
