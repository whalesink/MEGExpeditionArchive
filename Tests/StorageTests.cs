using ETBSaver.Core;
using Xunit;

namespace ETBSaver.Tests;

public sealed class StorageTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("ETBSaver-").FullName;
    private string Main => Path.Combine(folder, "MAINSAVE.sav");
    private readonly SaveLibrary library;
    internal SaveLibrary Library => library;

    public StorageTests()
    {
        // Synthetic registry with a real UE4 header and no user data.
        using var r = Catalog.Template.Reader();
        r.TakeBytes(22);
        r.Text();
        r.ReadInt32();
        r.TakeBytes(20 * r.Count32());
        File.WriteAllBytes(Main, Binary.Pack(w =>
        {
            w.Write(Catalog.Template[..(int)r.BaseStream.Position]);
            w.Text("/Game/SaveSystem/Update/BP_MySaveGame.BP_MySaveGame_C");
            w.Text("None");
            w.Write(0);
        }));
        library = new(folder);
        library.Scan();
    }

    public void Dispose() => Directory.Delete(folder, true);

    [Theory]
    [InlineData("Easy", "Pipes1")]
    [InlineData("Normal", "Level0")]
    [InlineData("Hard", "Pipes2")]
    [InlineData("Nightmare", "Bunker")]
    public void CreateAndEdit(string difficulty, string id)
    {
        var game = new GameSave(Catalog.Template) { Difficulty = difficulty };
        game.LoadDetails();
        game.GenerateProgress(Level.Lookup(id));
        var player = new Player("123_+_|abcdef") { Sanity = 42 };
        player.Slots[11].Item = "Flashlight";
        game.UpdateDetails([player]);
        library.Save(null, "联机_测试", game);
        var entry = Assert.Single(library.Scan());
        Assert.Equal(difficulty, entry.Difficulty);
        Assert.Equal(id, entry.Level.Id);
        var copy = new GameSave(entry.Bytes);
        copy.LoadDetails();
        Assert.Equal(42, Assert.Single(copy.Players).Sanity);
        Assert.Equal("Flashlight", copy.Players[0].Slots[11].Item);
        Assert.NotEmpty(copy.Progress);
        copy.Difficulty = "Normal";
        library.Save(entry, "新名称", copy);
        var renamed = Assert.Single(library.Scan());
        Assert.Equal("新名称", renamed.Title);
        Assert.Equal("MULTIPLAYER_新名称_Normal", renamed.Slot);
        Assert.Equal("新名称", new RegistrySave(File.ReadAllBytes(Main)).Title(renamed.Slot, ""));
        Assert.Equal(entry.Created, renamed.Created);
        library.Delete(renamed);
        Assert.Empty(library.Scan());
        Assert.Empty(Gvas.Read(File.ReadAllBytes(Main)).Fields.Find("SingleplayerSaves")!.Strings());
        Assert.Contains(Directory.EnumerateFiles(library.Backups, "*.sav", SearchOption.AllDirectories),
            path => File.ReadAllBytes(path).SequenceEqual(entry.Bytes));
    }

    [Fact]
    public void RejectsCollisionsAndExternalChanges()
    {
        var game = new GameSave(Catalog.Template);
        library.Save(null, "Demo", game);
        var entry = Assert.Single(library.Scan());
        Assert.Throws<IOException>(() => library.Save(null, "Demo", game));
        Assert.Throws<InvalidDataException>(() => library.Save(null, "../a", game));
        File.AppendAllText(Main, "changed");
        Assert.Throws<IOException>(() => library.Delete(entry));
        Assert.True(File.Exists(Path.Combine(folder, entry.Filename)));
    }

    [Fact]
    public void MissingRegistryIsReadOnly()
    {
        File.Delete(Main);
        library.Scan();
        Assert.NotEmpty(library.Warnings);
        Assert.Throws<IOException>(() => library.Save(null, "A", new GameSave(Catalog.Template)));
    }

    [Fact]
    public void RoundTripLocalSamples()
    {
        if (Environment.GetEnvironmentVariable("ETB_SAMPLE_FOLDER") is not { } source) return;
        foreach (var path in Directory.EnumerateFiles(source, "M*.sav"))
            File.Copy(path, Path.Combine(folder, Path.GetFileName(path)), true);
        var entries = library.Scan();
        Assert.Empty(library.Warnings);
        Assert.NotEmpty(entries);
        foreach (var entry in entries)
        {
            var game = new GameSave(entry.Bytes);
            game.LoadDetails();
            game.UpdateDetails(game.Players);
            Assert.True(entry.Bytes.SequenceEqual(game.Write()));
            game.Difficulty = "Nightmare";
            library.Save(entry, "测试副本", game);
            var changed = library.Scan().Single(e => e.Title == "测试副本");
            Assert.Equal("Nightmare", changed.Difficulty);
            library.Delete(changed);
        }
        Assert.Empty(library.Scan());
    }
}
