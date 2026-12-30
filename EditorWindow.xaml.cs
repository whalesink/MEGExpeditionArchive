using MEGExpeditionArchive.Core;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace MEGExpeditionArchive;

public partial class EditorWindow
{
    private readonly SaveLibrary library;
    private readonly Entry? original;
    private readonly List<Entry> entries;
    private readonly ObservableCollection<Player> players = [];
    private readonly string[] knownKeys;
    private GameSave game = null!;
    private bool loading;
    private bool automatic;
    private int templateIndex;

    internal EditorWindow(SaveLibrary library, List<Entry> entries, Entry? original)
    {
        this.library = library;
        this.original = original;
        this.entries = entries;
        InitializeComponent();
        knownKeys = entries.SelectMany(PlayerKeys).Distinct().ToArray();
        PlayerKey.ItemsSource = knownKeys;
        PlayerPicker.ItemsSource = players;
        Difficulty.ItemsSource = Catalog.Difficulties;
        bool create = original == null;
        Heading.Text = create ? Strings.Ui.NewSave : Strings.Ui.EditSave;
        ApplyButton.Content = create ? Strings.Ui.CreateSave : Strings.Ui.SaveChanges;
        DeleteButton.Visibility = create ? Visibility.Collapsed : Visibility.Visible;
        Templates.Visibility = create ? Visibility.Visible : Visibility.Collapsed;
        Templates.Items.Add(Strings.Ui.BaseTemplate);
        foreach (var entry in entries) Templates.Items.Add(Strings.Ui.CopyFrom(entry));
        loading = true;
        Templates.SelectedIndex = 0;
        LoadSave(original);
        ContentRendered += (_, _) => SaveName.Focus();
    }

    private static IEnumerable<string> PlayerKeys(Entry entry)
    {
        try
        {
            var save = new GameSave(entry.Bytes);
            save.LoadDetails();
            return save.Players.Select(p => p.Key);
        }
        catch (Exception) { return []; }
    }

    private void LoadSave(Entry? source)
    {
        var next = new GameSave(source?.Bytes ?? Catalog.Template);
        next.LoadDetails();
        var advanced = StateJson.Export(next.Properties);
        loading = true;
        game = next;
        automatic = source == null;
        SaveName.Text = source == null ? "" : source.Title + (original == null ? Strings.Ui.CopySuffix : "");
        Difficulty.SelectedItem = source?.Difficulty ?? game.Difficulty;
        CurrentLevel.ItemsSource = Catalog.Levels.Append(game.Current).Distinct().ToArray();
        CurrentLevel.SelectedItem = game.Current;
        players.Clear();
        foreach (var player in game.Players) players.Add(player);
        PlayerPicker.SelectedIndex = players.Count > 0 ? 0 : -1;
        ShowPlayer();
        Advanced.Text = advanced;
        RefreshProgress();
        loading = false;
        ShowLevel();
    }

    private void SelectTemplate(object sender, SelectionChangedEventArgs e)
    {
        if (loading || Templates.SelectedIndex == templateIndex) return;
        int index = Templates.SelectedIndex;
        if (string.IsNullOrWhiteSpace(SaveName.Text) && players.Count == 0 && automatic ||
            MessageBox.Show(this, Strings.Ui.SwitchPrompt, Strings.Ui.SwitchTemplate,
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
        {
            try
            {
                LoadSave(index == 0 ? null : entries[index - 1]);
                templateIndex = index;
                return;
            }
            catch (Exception ex) { Error(ex); }
        }
        Templates.SelectedIndex = templateIndex;
    }

    private void LevelChanged(object sender, SelectionChangedEventArgs e)
    {
        if (loading || CurrentLevel.SelectedItem is not Level level) return;
        if (automatic) Generate(level);
        ShowLevel();
    }

    private void ShowLevel()
    {
        var level = (Level)CurrentLevel.SelectedItem;
        Preview.ImageSource = new BitmapImage(new Uri("pack://application:,,," + level.Image));
        PreviewTitle.Text = level.Label;
        LevelHint.Text = automatic ? Strings.Ui.AutoHint : Strings.Ui.ManualHint;
    }

    private void Rebuild(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this, Strings.Ui.RebuildPrompt,
            Strings.Ui.RebuildTitle, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            Generate((Level)CurrentLevel.SelectedItem);
    }

    private void Generate(Level level)
    {
        game.GenerateProgress(level);
        RefreshProgress();
    }

    private void RefreshProgress()
    {
        ProgressTable.ItemsSource = game.Progress;
        MainEnding.IsChecked = game.Properties.Find("HasCompletedMainEnding")?.Flag == true;
        Fun.IsChecked = game.Properties.Find("UnlockedFun")?.Flag == true;
        Meg.IsChecked = game.Properties.Find("IsMEGUnlocked")?.Flag == true;
        Power.IsChecked = game.Properties.Find("IsMEGPowerOn")?.Flag == true;
        Security.IsChecked = game.Properties.Find("IsMEGSecurityUnlocked")?.Flag == true;
    }

    private void AddPlayer(object sender, RoutedEventArgs e)
    {
        var key = knownKeys.FirstOrDefault(k => players.All(player => player.Key != k)) ?? "";
        players.Add(new Player(key));
        PlayerPicker.SelectedIndex = players.Count - 1;
        PlayerKey.Focus();
    }

    private void RemovePlayer(object sender, RoutedEventArgs e)
    {
        if (PlayerPicker.SelectedItem is not Player selected) return;
        players.Remove(selected);
        PlayerPicker.SelectedIndex = players.Count - 1;
        ShowPlayer();
    }

    private void UpdateKey(object sender, KeyboardFocusChangedEventArgs e) => PlayerPicker.Items.Refresh();
    private void PlayerChanged(object sender, SelectionChangedEventArgs e) => ShowPlayer();

    private void ShowPlayer()
    {
        var selected = PlayerPicker.SelectedItem as Player;
        PlayerPanel.DataContext = selected;
        PlayerPanel.Visibility = selected != null ? Visibility.Visible : Visibility.Collapsed;
        NoPlayers.Visibility = selected == null ? Visibility.Visible : Visibility.Collapsed;
        RemovePlayerButton.IsEnabled = selected != null;
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!ProgressTable.CommitEdit(DataGridEditingUnit.Cell, true) || !ProgressTable.CommitEdit(DataGridEditingUnit.Row, true)
                || game.Progress.Any(row => !float.IsFinite(row.Time)))
                throw new InvalidDataException(Strings.Ui.InvalidTime);
            foreach (var player in players)
            {
                player.Key = player.Key.Trim();
                if (!player.Key.Contains("_+_|"))
                {
                    var key = knownKeys.FirstOrDefault(k => k.StartsWith(player.Key + "_+_|", StringComparison.Ordinal));
                    if (key != null) player.Key = key;
                    else if (!knownKeys.Contains(player.Key))
                        throw new InvalidDataException(Strings.Ui.UnknownPlayer);
                }
            }
            var output = game.WithDetails(players);
            StateJson.Apply(output.Properties, Advanced.Text);
            output.Difficulty = (string)Difficulty.SelectedItem;
            output.Properties.SetFlag("UnlockedFun", Fun.IsChecked == true);
            var target = (Level)CurrentLevel.SelectedItem;
            if (output.Current != target) output.Current = target;
            output.Properties.SetFlag("HasCompletedMainEnding", MainEnding.IsChecked == true);
            output.Properties.SetFlag("IsMEGUnlocked", Meg.IsChecked == true);
            output.Properties.SetFlag("IsMEGPowerOn", Power.IsChecked == true);
            output.Properties.SetFlag("IsMEGSecurityUnlocked", Security.IsChecked == true);
            library.Save(original, SaveName.Text, output);
            DialogResult = true;
        }
        catch (Exception ex) { Error(ex); }
    }

    private void Delete(object sender, RoutedEventArgs e)
    {
        if (original == null || new ConfirmDelete(original.Title) { Owner = this }.ShowDialog() != true) return;
        try
        {
            library.Delete(original);
            DialogResult = true;
        }
        catch (Exception ex) { Error(ex); }
    }

    private void Error(Exception ex) => MessageBox.Show(this, ex.Message, Strings.Ui.CannotComplete, MessageBoxButton.OK, MessageBoxImage.Warning);
}
