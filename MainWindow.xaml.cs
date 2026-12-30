using MEGExpeditionArchive.Core;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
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
        Cards.IsEnabled = CreateButton.IsEnabled = false;
        try
        {
            var current = chosen ?? location ?? await Task.Run(() => GameLocation.Detect());
            var store = new SaveLibrary(current.Saves);
            entries = await Task.Run(store.Scan);
            library = store;
            location = current;
            Status.Text = (current.Install == null ? "存档目录    " : "已定位游戏    ·    ") + store.Folder;
            Status.ToolTip = current.Install ?? store.Folder;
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
        EmptyText.Text = entries.Count == 0 ? "未找到游戏存档" : "没有匹配的存档";
        Browse.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void ChooseFolder(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        var picker = new OpenFolderDialog { Title = "选择游戏安装目录或 SaveGames 存档目录" };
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
            MessageBox.Show(this, "首次保存或删除时会自动备份原文件和游戏索引。", "暂无备份");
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
