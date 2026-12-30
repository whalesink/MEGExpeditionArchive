using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;

namespace MEGExpeditionArchive;

public partial class App : Application
{
    internal static void ApplyAccent() => ApplicationAccentColorManager.Apply(
        Color.FromRgb(222, 166, 51), Color.FromRgb(235, 182, 70),
        Color.FromRgb(246, 206, 104), Color.FromRgb(255, 224, 143));

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ApplyAccent();
    }
}
