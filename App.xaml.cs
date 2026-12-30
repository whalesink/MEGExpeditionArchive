using Microsoft.Win32;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;

namespace MEGExpeditionArchive;

public partial class App : Application
{
    // Select a high-resolution frame for WPF instead of scaling up the 16 px shell icon.
    public static BitmapFrame Insignia { get; } = new IconBitmapDecoder(
        new Uri("pack://application:,,,/MEGExpeditionArchive;component/Assets/MEG.ico"),
        BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad)
        .Frames.MaxBy(frame => frame.PixelWidth)!;

    internal Preferences Settings { get; private set; } = new();
    internal string SettingsPath { get; init; } = Preferences.SettingsPath;
    private readonly CultureInfo systemLanguage = CultureInfo.CurrentUICulture;
    private ApplicationTheme appliedTheme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ApplyPreferences(Preferences.Load(SettingsPath));
        SystemEvents.UserPreferenceChanged += SystemPreferenceChanged;
        MainWindow ??= new MainWindow();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= SystemPreferenceChanged;
        base.OnExit(e);
    }

    private void SystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (Settings.Theme == ThemeChoice.System) ApplyTheme();
        });
    }

    internal void ApplyPreferences(Preferences settings)
    {
        Settings = settings;
        Strings.Ui.SetLanguage(settings.UseChinese(systemLanguage));
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        var theme = Settings.ResolveTheme(Preferences.SystemIsLight);
        if (appliedTheme == theme) return;
        appliedTheme = theme;
        // WPF-UI resolves primary button brushes when the theme dictionary is loaded.
        // Set the new accent first to keep the text and background in the same palette.
        bool dark = theme == ApplicationTheme.Dark;
        if (dark)
            ApplicationAccentColorManager.Apply(Color.FromRgb(222, 166, 51), Color.FromRgb(235, 182, 70),
                Color.FromRgb(246, 206, 104), Color.FromRgb(255, 224, 143));
        else
            ApplicationAccentColorManager.Apply(Color.FromRgb(165, 111, 0), Color.FromRgb(144, 94, 0),
                Color.FromRgb(125, 80, 0), Color.FromRgb(102, 63, 0));
        ApplicationThemeManager.Apply(theme, Wpf.Ui.Controls.WindowBackdropType.None, false);

        SolidColorBrush Brush(string lightColor, string darkColor) =>
            new((Color)ColorConverter.ConvertFromString(dark ? darkColor : lightColor));

        Resources["CanvasBrush"] = Brush("#F5F5F4", "#151618");
        Resources["ChromeBrush"] = Brush("#FFFFFF", "#101113");
        Resources["PanelBrush"] = Brush("#FFFFFF", "#202124");
        Resources["SeparatorBrush"] = Brush("#DCDCD9", "#38393B");
        Resources["BadgeBrush"] = Brush("#E5E5E3", "#313235");
        Resources["LabelBrush"] = Brush("#353536", "#D1D1D1");
        Resources["Muted"] = Brush("#585960", "#B4B6BB");
        Resources["WarningBrush"] = Brush("#825500", "#F6CE68");
        Resources["DeleteBrush"] = Brush("#B31D28", "#FF989B");
    }
}
