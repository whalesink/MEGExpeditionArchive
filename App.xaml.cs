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

    internal static void ApplyAccent() => ApplicationAccentColorManager.Apply(
        Color.FromRgb(222, 166, 51), Color.FromRgb(235, 182, 70),
        Color.FromRgb(246, 206, 104), Color.FromRgb(255, 224, 143));

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ApplyAccent();
    }
}
