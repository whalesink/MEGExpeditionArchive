using MEGExpeditionArchive.Core;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Xunit;

namespace MEGExpeditionArchive.Tests;

public sealed class WindowTests
{
    [Fact]
    public async Task DesktopSmokeTest()
    {
        if (Environment.GetEnvironmentVariable("ETB_PREVIEWS") is not { } output) return;
        var completion = new TaskCompletionSource();
        var thread = new Thread(() =>
        {
            try
            {
                using var fixture = new StorageTests();
                var app = new App
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown,
                    SettingsPath = Path.Combine(fixture.Library.Folder, "preferences.json")
                };
                app.InitializeComponent();
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
                new Preferences(ThemeChoice.Dark, LanguageChoice.Chinese).Save(app.SettingsPath);
                app.DispatcherUnhandledException += (_, args) =>
                {
                    completion.TrySetException(args.Exception);
                    args.Handled = true;
                    Dispatcher.ExitAllFrames();
                };
                Run(output, fixture.Library);
                app.Shutdown();
                completion.TrySetResult();
            }
            catch (Exception ex) { completion.TrySetException(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(25), TestContext.Current.CancellationToken);
    }

    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    private static void Run(string output, SaveLibrary library)
    {
        Directory.CreateDirectory(output);
        void Snapshot(Window window, string name) => Render((FrameworkElement)window.Content, name);

        void Render(FrameworkElement visual, string name)
        {
            Pump();
            visual.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);

            bitmap.Render(visual);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(output, name + ".png"));
            png.Save(stream);
        }

        string[] ids = ["GarageLevel2", "TopFloor", "LevelFun", "Poolrooms", "TheHub", "Level0"];
        for (int i = 0; i < ids.Length; ++i)
        {
            var game = new GameSave(Catalog.Template) { Difficulty = Catalog.Difficulties[i % 4] };
            game.LoadDetails();
            game.GenerateProgress(Level.Lookup(ids[i]));
            var player = new Player("12345678901234567_+_|aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
            player.Slots[0].Item = "Flashlight";
            game = game.WithDetails([player]);
            library.Save(null, "探索记录 " + (i + 1), game);
        }
        var entries = library.Scan();
        var home = new MainWindow(new GameLocation(null, library.Folder));
        Application.Current.MainWindow = home;
        Pump();
        for (int i = 0; i < 100 && home.Cards.Items.Count == 0; i++) { Pump(); Thread.Sleep(10); }
        Assert.Equal(ids.Length, home.Cards.Items.Count);
        Assert.Same(App.Insignia, home.Icon);
        Assert.Equal(library.Folder, home.Status.Text);
        Snapshot(home, "home");
        home.Width = 790;
        Snapshot(home, "narrow");
        var gap = home.FolderButton.TranslatePoint(new Point(), home.BackupButton).X - home.BackupButton.ActualWidth;
        Assert.InRange(gap, 9, 11);
        Assert.Equal(home.BackupButton.ActualWidth, home.FolderButton.ActualWidth);
        home.Width = 1110;
        var editor = new EditorWindow(library, entries, entries[1]) { Owner = home };
        editor.Show();
        Assert.Same(home.Icon, editor.Icon);
        Snapshot(editor, "basic");
        editor.Tabs.SelectedIndex = 1;
        Snapshot(editor, "players");
        Assert.Equal("Flashlight", ((Player)editor.PlayerPicker.SelectedItem).Slots[0].Item);
        editor.Tabs.SelectedIndex = 2;
        Snapshot(editor, "progress");

        var confirm = new ConfirmDelete("探索记录") { Owner = editor };
        Assert.Same(home.Icon, confirm.Icon);
        confirm.ContentRendered += (_, _) =>
        {
            Snapshot(confirm, "confirm");
            Assert.Same(confirm.CancelButton, Keyboard.FocusedElement);
            ((System.Windows.Automation.Provider.IInvokeProvider)
                new System.Windows.Automation.Peers.ButtonAutomationPeer(confirm.CancelButton)).Invoke();
        };
        Assert.False(confirm.ShowDialog());
        editor.Close();

        void Choose(object choice)
        {
            home.SettingsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump();
            var menu = home.SettingsButton.ContextMenu;
            Assert.True(menu.IsOpen);
            var items = menu.Items.OfType<MenuItem>().ToList();
            Assert.Equal(2, items.Count(i => i.IsChecked));
            if (choice.Equals(LanguageChoice.English))
            {
                Thread.Sleep(200);
                Render((FrameworkElement)PresentationSource.FromVisual(menu).RootVisual, "settings");
            }
            menu.IsOpen = false;
            items.Single(i => Equals(i.Tag, choice)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            for (int i = 0; i < 100 && !home.SettingsButton.IsEnabled; i++) { Pump(); Thread.Sleep(10); }
            Assert.True(home.SettingsButton.IsEnabled);
            Pump();
        }

        Assert.Equal("M.E.G. 探索行动档案库", home.Title);
        var missing = new SaveLibrary(Path.Combine(library.Folder, "missing"));
        missing.Scan();
        Assert.StartsWith("只读模式", Assert.Single(missing.Warnings));
        var dark = ((SolidColorBrush)home.Background).Color;
        Choose(ThemeChoice.Light);
        Assert.NotEqual(dark, ((SolidColorBrush)home.Background).Color);
        home.Search.Text = "探索记录 2";
        Choose(LanguageChoice.English);
        Assert.Equal("M.E.G. Expedition Archive", home.Title);
        Assert.Equal("New save", home.CreateButton.Content);
        missing.Scan();
        Assert.StartsWith("Read-only", Assert.Single(missing.Warnings));
        Assert.Single(home.Cards.Items.Cast<Entry>());
        var app = (App)Application.Current;
        Assert.Equal(new Preferences(ThemeChoice.Light, LanguageChoice.English), Preferences.Load(app.SettingsPath));
        home.Search.Clear();
        home.Width = 790;
        Snapshot(home, "light-home");
        var english = new EditorWindow(library, entries, entries[1]) { Owner = home, Width = 720 };
        english.Show();
        Assert.Equal("Edit save", english.Heading.Text);
        Snapshot(english, "light-basic");
        english.Tabs.SelectedIndex = 1;
        Snapshot(english, "light-players");
        english.Tabs.SelectedIndex = 2;
        Snapshot(english, "light-progress");
        Assert.Equal("Completed", english.ProgressTable.Columns[1].Header);
        english.Close();
        Choose(ThemeChoice.Dark);
        Assert.Equal(dark, ((SolidColorBrush)home.Background).Color);
        Choose(LanguageChoice.Chinese);
        Assert.Equal("新建存档", home.CreateButton.Content);
        Choose(LanguageChoice.System);
        Choose(ThemeChoice.System);
        Assert.Equal(new Preferences(), Preferences.Load(app.SettingsPath));
        Assert.Equal(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"
            ? "新建存档" : "New save", home.CreateButton.Content);
        var edit = new EditorWindow(library, entries, entries[0]) { Owner = home };
        edit.ContentRendered += (_, _) =>
        {
            edit.SaveName.Text = "修改后";
            edit.Difficulty.SelectedItem = "Nightmare";
            edit.Tabs.SelectedIndex = 1;
            edit.SanitySlider.Value = 33;
            edit.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        Assert.True(edit.ShowDialog());
        var edited = library.Scan().Single(e => e.Title == "修改后");
        Assert.Equal("Nightmare", edited.Difficulty);
        var parsed = new GameSave(edited.Bytes);
        parsed.LoadDetails();
        Assert.Equal(33, Assert.Single(parsed.Players).Sanity);
        var create = new EditorWindow(library, entries, null) { Owner = home };
        create.ContentRendered += (_, _) =>
        {
            create.CurrentLevel.SelectedItem = Level.Lookup("LevelFun");
            create.SaveName.Text = "新建存档";
            create.Difficulty.SelectedItem = "Hard";
            Assert.True(create.ProgressTable.Items.Count > 1);
            create.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        Assert.True(create.ShowDialog());
        var created = library.Scan().Single(e => e.Title == "新建存档");
        Assert.Equal("Hard", created.Difficulty);
        Assert.Equal("LevelFun", created.Level.Id);
        home.Close();
    }
}
