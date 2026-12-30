using MEGExpeditionArchive.Core;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MEGExpeditionArchive;

public partial class MainWindow
{
    private GameLocation? location;
    private SaveLibrary? library;
    private List<Entry> entries = [];
    private bool loading;

    public MainWindow()
    {
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
    }

    internal MainWindow(GameLocation initial) : this() => location = initial;

    private void OpenSettings(object sender, RoutedEventArgs e)
    {
        var menu = SettingsButton.ContextMenu;
        menu.PlacementTarget = SettingsButton;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void ShowPreferences(object sender, RoutedEventArgs e)
    {
        var settings = ((App)Application.Current).Settings;
        foreach (var item in ((ContextMenu)sender).Items.OfType<MenuItem>())
            item.IsChecked = Equals(item.Tag, settings.Theme) || Equals(item.Tag, settings.Language);
    }

    private async void ChangePreference(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        var current = app.Settings;
        var next = ((MenuItem)sender).Tag switch
        {
            ThemeChoice theme => current with { Theme = theme },
            LanguageChoice language => current with { Language = language },
            _ => current
        };
        if (next == current) return;
        app.ApplyPreferences(next);
        try { next.Save(app.SettingsPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Error(ex.Message); }
        // Scan warnings and card labels also depend on the selected language.
        if (next.Language != current.Language) await Reload();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await Reload();
    private async void Refresh(object sender, RoutedEventArgs e) => await Reload();

    private async void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5) await Reload();
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) Search.Focus();
    }

    private async Task Reload(GameLocation? chosen = null)
    {
        if (loading) return;
        loading = true;
        SettingsButton.IsEnabled = false;
        Cards.IsEnabled = CreateButton.IsEnabled = false;
        try
        {
            var current = chosen ?? location ?? await Task.Run(() => GameLocation.Detect());
            var store = new SaveLibrary(current.Saves);
            entries = await Task.Run(store.Scan);
            library = store;
            location = current;
            Status.Text = store.Folder;
            Status.ToolTip = current.Install == null ? store.Folder : $"{store.Folder}\n{Strings.Ui.GameFolder(current.Install)}";
            Warning.Visibility = store.Warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            Warning.Text = string.Join("\n", store.Warnings.Take(2));
            Warning.ToolTip = string.Join("\n", store.Warnings);
            Filter(this, new RoutedEventArgs());
            chosen?.Remember();
        }
        catch (Exception ex) { Error(ex.Message); }
        finally
        {
            loading = false;
            SettingsButton.IsEnabled = true;
            Cards.IsEnabled = CreateButton.IsEnabled = library != null;
        }
    }

    private void Filter(object sender, RoutedEventArgs e)
    {
        if (Cards == null) return;
        var text = Search.Text.Trim();
        var filtered = entries.Where(s => s.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || s.Level.Title.Contains(text, StringComparison.OrdinalIgnoreCase)
            || s.Slot.Contains(text, StringComparison.OrdinalIgnoreCase));
        var list = (Order.SelectedIndex switch
        {
            1 => filtered.OrderByDescending(s => s.Created),
            2 => filtered.OrderBy(s => s.Title),
            _ => filtered.OrderByDescending(s => s.Modified)
        }).ToList();
        Cards.ItemsSource = list;
        CountLabel.Text = list.Count.ToString();
        Empty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = entries.Count == 0 ? Strings.Ui.NoSaves : Strings.Ui.NoMatches;
        Browse.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void ChooseFolder(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        var picker = new OpenFolderDialog { Title = Strings.Ui.FolderTitle };
        if (picker.ShowDialog(this) != true) return;
        try
        {
            Search.Clear();
            await Reload(GameLocation.Select(picker.FolderName));
        }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void OpenBackups(object sender, RoutedEventArgs e)
    {
        if (library == null) return;
        if (!Directory.Exists(library.Backups))
        {
            MessageBox.Show(this, Strings.Ui.BackupInfo, Strings.Ui.NoBackups);
            return;
        }
        try { Process.Start(new ProcessStartInfo(library.Backups) { UseShellExecute = true }); }
        catch (Exception ex) { Error(ex.Message); }
    }

    private void Edit(object sender, RoutedEventArgs e) => OpenEditor((Entry)((Button)sender).DataContext);
    private void Create(object sender, RoutedEventArgs e) => OpenEditor(null);

    private async void OpenEditor(Entry? entry)
    {
        if (library == null || loading) return;
        try
        {
            var editor = new EditorWindow(library, entries, entry) { Owner = this };
            if (editor.ShowDialog() == true)
            {
                Search.Clear();
                await Reload();
            }
        }
        catch (Exception ex) { Error(ex.GetBaseException().Message); }
    }

    private void Error(string message) => MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
}
