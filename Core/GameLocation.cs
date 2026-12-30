using Microsoft.Win32;
using System.IO;
using System.Text.RegularExpressions;

namespace MEGExpeditionArchive.Core;

internal record GameLocation(string? Install, string Saves)
{
    private static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    private static readonly string Standard = Path.Combine(Local, "EscapeTheBackrooms", "Saved", "SaveGames");
    private static readonly string Config = Path.Combine(Local, "MEGExpeditionArchive", "location.txt");
    private static readonly string LegacyConfig = Path.Combine(Local, "ETBSaver", "location.txt");
    private static bool Installed(string dir) => File.Exists(Path.Combine(dir, "Backrooms.exe"))
        || File.Exists(Path.Combine(dir, "EscapeTheBackrooms.exe"));

    public static GameLocation Select(string dir)
    {
        dir = Path.GetFullPath(dir);
        if (Installed(dir))
        {
            var portable = Path.Combine(dir, "EscapeTheBackrooms", "Saved", "SaveGames");
            return new(dir, File.Exists(Path.Combine(portable, "MAINSAVE.sav")) ? portable : Standard);
        }
        if (Directory.Exists(dir) && (Path.GetFileName(dir).Equals("SaveGames", StringComparison.OrdinalIgnoreCase)
            || File.Exists(Path.Combine(dir, "MAINSAVE.sav")) || Directory.EnumerateFiles(dir, "*PLAYER_*.sav").Any()))
            return new(null, dir);
        throw new IOException("请选择包含 Backrooms.exe 的游戏安装目录，或存档所在的 SaveGames 文件夹。");
    }

    public void Remember()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Config)!);
        File.WriteAllText(Config, Install ?? Saves);
    }

    public static GameLocation Detect(bool remember = true)
    {
        if (remember)
        {
            var path = File.Exists(Config) ? Config : LegacyConfig;
            try
            {
                if (File.Exists(path)) return Select(File.ReadAllText(path));
            }
            catch (Exception) { /* Moved game or inaccessible saved folder. */ }
        }
        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")
        };
        try
        {
            if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is string steam)
                libraries.Add(steam);
            foreach (var root in libraries.ToArray())
            {
                var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                    libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            }
        }
        catch (Exception) { /* Steam may be unavailable. */ }
        foreach (var library in libraries)
        {
            var path = Path.Combine(library, "steamapps", "common", "EscapeTheBackrooms");
            if (Installed(path)) return Select(path);
        }
        return new(null, Standard);
    }
}
