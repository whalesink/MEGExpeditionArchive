using System.Globalization;
using Wpf.Ui.Appearance;
using Xunit;

namespace MEGExpeditionArchive.Tests;

public sealed class PreferencesTests
{
    [Theory]
    [InlineData("zh-CN", true)]
    [InlineData("zh-TW", true)]
    [InlineData("zh-HK", true)]
    [InlineData("en-US", false)]
    [InlineData("ja-JP", false)]
    [InlineData("de-DE", false)]
    [InlineData("", false)]
    public void UsesWindowsDisplayLanguageUnlessOverridden(string name, bool expected)
    {
        var system = CultureInfo.GetCultureInfo(name);
        Assert.Equal(expected, new Preferences().UseChinese(system));
        Assert.True(new Preferences(Language: LanguageChoice.Chinese).UseChinese(system));
        Assert.False(new Preferences(Language: LanguageChoice.English).UseChinese(system));
    }

    [Fact]
    public void OnlySystemModeTracksWindowsAppearance()
    {
        var preferences = new Preferences();
        Assert.Equal(ApplicationTheme.Light, preferences.ResolveTheme(() => true));
        Assert.Equal(ApplicationTheme.Dark, preferences.ResolveTheme(() => false));
        Assert.Equal(ApplicationTheme.Light, new Preferences(ThemeChoice.Light).ResolveTheme(() => false));
        Assert.Equal(ApplicationTheme.Dark, new Preferences(ThemeChoice.Dark).ResolveTheme(() => true));
    }

    [Fact]
    public void MissingOrDamagedSettingsFallBackToSystemDefaults()
    {
        using var fixture = new StorageTests();
        var path = Path.Combine(fixture.Library.Folder, "preferences.json");
        Assert.Equal(new Preferences(), Preferences.Load(path));
        var saved = new Preferences(ThemeChoice.Light, LanguageChoice.Chinese);
        saved.Save(path);
        Assert.Equal(saved, Preferences.Load(path));
        File.WriteAllText(path, "{");
        Assert.Equal(new Preferences(), Preferences.Load(path));
        File.WriteAllText(path, """{"Theme":99}""");
        Assert.Equal(new Preferences(), Preferences.Load(path));
    }
}
