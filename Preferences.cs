using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Wpf.Ui.Appearance;

namespace MEGExpeditionArchive;

[JsonConverter(typeof(JsonStringEnumConverter<ThemeChoice>))]
public enum ThemeChoice { System, Light, Dark }

[JsonConverter(typeof(JsonStringEnumConverter<LanguageChoice>))]
public enum LanguageChoice { System, English, Chinese }

internal sealed record Preferences(ThemeChoice Theme = ThemeChoice.System, LanguageChoice Language = LanguageChoice.System)
{
    public static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MEGExpeditionArchive", "preferences.json");

    public bool UseChinese(CultureInfo systemLanguage) => Language switch
    {
        LanguageChoice.Chinese => true,
        LanguageChoice.English => false,
        _ => systemLanguage.TwoLetterISOLanguageName == "zh"
    };

    public ApplicationTheme ResolveTheme(Func<bool> systemIsLight) => Theme switch
    {
        ThemeChoice.Light => ApplicationTheme.Light,
        ThemeChoice.Dark => ApplicationTheme.Dark,
        _ => systemIsLight() ? ApplicationTheme.Light : ApplicationTheme.Dark
    };

    public static bool SystemIsLight()
    {
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1) is not 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            return true;
        }
    }

    public static Preferences Load(string path)
    {
        try
        {
            var value = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path));
            if (value != null && Enum.IsDefined(value.Theme) && Enum.IsDefined(value.Language)) return value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this));
    }
}
