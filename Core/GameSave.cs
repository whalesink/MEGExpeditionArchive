using System.IO;
using System.Text;
using System.Text.Json;

namespace MEGExpeditionArchive.Core;

internal record Level(string Id, string Title, string? Display)
{
    public string Image => $"/MEGExpeditionArchive;component/Assets/Levels/{(Display == null && !Catalog.Levels.Contains(this) ? "None" : Id)}.jpg";
    public string Label => Id is "Pipes1" or "Pipes2" ? $"{Title} ({Id[^1]})" : Title;
    public static Level Lookup(string id) => Catalog.Levels.FirstOrDefault(x => x.Id == id) ?? new(id, id, null);
}

internal static class Catalog
{
    private static byte[] Load(string name)
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream("MEGExpeditionArchive.Assets." + name)!;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
    public static readonly Level[] Levels = JsonSerializer.Deserialize<Level[]>(Load("Levels.json"))!;
    public static readonly string[] Items = Encoding.UTF8.GetString(Load("Items.txt")).Split(
        ['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
    public static readonly byte[] Template = Load("Template.bin");
    public static readonly string[] Difficulties = ["Easy", "Normal", "Hard", "Nightmare"];
}

internal sealed class Slot(int number, string item)
{
    public string Number => number.ToString("00");
    public string Item { get; set; } = item;
    public string[] Options => Catalog.Items;
}

internal sealed class Player
{
    private const string Inventory = "Inventory_12_EFA3897B4BF0E95A13FE30BACF8B1DB4";
    private const string Health = "Sanity_6_A5AFAB454F51CC63745A669BD7E629F6";
    private readonly byte[] sourceBytes;
    private readonly List<string> original;
    public string Key { get; set; }
    public float Sanity { get; set; }
    public Slot[] Slots { get; }

    public Player(string key, Fields? source = null)
    {
        Key = key;
        var fields = source ?? [];
        sourceBytes = Binary.Pack(fields.Write);
        Sanity = fields.Find(Health)?.Number ?? 100;
        original = fields.Find(Inventory)?.Strings() ?? [];
        Slots = Enumerable.Range(0, Math.Max(12, original.Count))
            .Select(i => new Slot(i + 1, original.ElementAtOrDefault(i) ?? "None")).ToArray();
    }

    public void Write(BinaryWriter w)
    {
        if (string.IsNullOrWhiteSpace(Key) || Key.Contains('\0'))
            throw new InvalidDataException(Strings.Ui.MissingPlayer);
        w.Text(Key);
        // Always start from the input, including when retrying a failed save.
        var fields = Fields.Read(sourceBytes.Reader());
        if (fields.Find(Health)?.Number != Sanity)
        {
            if (!float.IsFinite(Sanity) || Sanity is < 0 or > 100)
                throw new InvalidDataException(Strings.Ui.InvalidSanity);
            fields.Ensure(Health, "FloatProperty").Number = Sanity;
        }
        var items = Slots.Select(s => string.IsNullOrWhiteSpace(s.Item) ? "None" : s.Item.Trim()).ToList();
        if (!items.SequenceEqual(original))
            fields.Ensure(Inventory, "ArrayProperty", "NameProperty").SetStrings(items);
        fields.Write(w);
    }
}

internal sealed class ProgressRow(Fields data)
{
    public string Id => data.Part("LevelName").Text;
    public string Title => Level.Lookup(Id).Label;
    public bool Completed { get => data.Part("HasCompleted").Flag; set => data.Part("HasCompleted").Flag = value; }
    public bool Hub { get => data.Part("HasUnlockedHub").Flag; set => data.Part("HasUnlockedHub").Flag = value; }
    public float Time { get => data.Part("Time").Number; set => data.Part("Time").Number = value; }
}

internal sealed class GameSave
{
    private readonly Gvas file;
    private Fields Root => file.Fields;
    private StructArray? progress;
    private readonly List<Player> players = [];
    private byte[] initialPlayers = [];
    public IReadOnlyList<Player> Players => players;
    public List<ProgressRow> Progress => progress?.Rows.Select(row => new ProgressRow(row)).ToList() ?? [];
    public Fields Properties => Root;

    public GameSave(byte[] bytes)
    {
        file = Gvas.Read(bytes);
        if (!file.ClassName.Contains("SaveGame") || file.ClassName.Contains("MySaveGame"))
            throw new InvalidDataException(Strings.Ui.NotProgress);
    }

    public void LoadDetails()
    {
        players.Clear();
        if (Root.Find("PlayerData") is { } map)
        {
            using var r = map.Data.Reader();
            int count = r.MapCount();
            for (int i = 0; i < count; i++) players.Add(new Player(r.Text(), Fields.Read(r)));
            r.End();
        }
        initialPlayers = PlayerBytes(players);
        if (Root.Find("LevelsCompleted") is { } levels) progress = StructArray.Read(levels);
    }

    private static byte[] PlayerBytes(IReadOnlyList<Player> list) => Binary.Pack(w =>
    {
        w.Write(0);
        w.Write(list.Count);
        foreach (var player in list) player.Write(w);
    });

    public GameSave WithDetails(IReadOnlyList<Player> list)
    {
        // Stage writes on a copy so validation errors never taint the editor.
        var copy = new GameSave(Write());
        var data = PlayerBytes(list);
        if (!initialPlayers.SequenceEqual(data))
        {
            if (list.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Count)
                throw new InvalidDataException(Strings.Ui.DuplicatePlayer);
            if (list.Count == 0) copy.Root.RemoveAll(t => t.Name == "PlayerData");
            else copy.Root.Ensure("PlayerData", "MapProperty", "StrProperty", "StructProperty").Data = data;
        }
        if (progress != null)
            copy.Root.Ensure("LevelsCompleted", "ArrayProperty", "StructProperty").Data = progress.Write();
        return copy;
    }

    public string Difficulty
    {
        get => Root.Find("Difficulty")?.Text switch
        {
            null => "Normal",
            "E_Difficulty::NewEnumerator0" => "Easy",
            "E_Difficulty::NewEnumerator1" => "Hard",
            "E_Difficulty::NewEnumerator2" => "Nightmare",
            _ => throw new InvalidDataException(Strings.Ui.UnknownDifficulty)
        };
        set
        {
            if (value == "Normal") Root.RemoveAll(t => t.Name == "Difficulty");
            else
            {
                int index = value switch
                {
                    "Easy" => 0, "Hard" => 1, "Nightmare" => 2,
                    _ => throw new InvalidDataException(Strings.Ui.InvalidDifficulty)
                };
                Root.Ensure("Difficulty", "ByteProperty", "E_Difficulty").Text = $"E_Difficulty::NewEnumerator{index}";
            }
        }
    }

    public Level Current
    {
        get
        {
            var key = Root.Find("CurrentLevel")?.Text ?? "Level0";
            if (key == "Pipes") key = Root.Find("UnlockedFun")?.Flag == true ? "Pipes2" : "Pipes1";
            return Level.Lookup(key);
        }
        set
        {
            var key = value.Id;
            if (key == "Level0") Root.RemoveAll(t => t.Name == "CurrentLevel");
            else
            {
                if (key is "Pipes1" or "Pipes2")
                {
                    Root.SetFlag("UnlockedFun", key == "Pipes2");
                    key = "Pipes";
                }
                Root.Ensure("CurrentLevel", "NameProperty").Text = key;
            }
        }
    }

    // Explicit preset, never run automatically on an existing save.
    public void GenerateProgress(Level target)
    {
        Current = target;
        var route = Catalog.Levels.Where(l => l.Display != null).ToList();
        bool branch = target.Display == null;
        bool meg = branch || route.IndexOf(target) > route.FindIndex(l => l.Id == "TheHub");
        foreach (var name in new[] { "IsMEGUnlocked", "IsMEGPowerOn", "IsMEGSecurityUnlocked" })
            Root.SetFlag(name, meg);
        Root.SetFlag("HasCompletedMainEnding", branch);
        Root.SetFlag("UnlockedFun", branch || route.IndexOf(target) >= route.FindIndex(l => l.Id == "Pipes2"));
        var template = Gvas.Read(Catalog.Template).Fields.Find("LevelsCompleted")!;
        progress = StructArray.Read(template);
        progress.Rows.Clear();
        foreach (var level in route)
        {
            var row = StructArray.Read(template).Rows.Single();
            row.Part("LevelName").Text = level.Id;
            row.Part("DisplayName").Text = level.Display!;
            row.Part("HasCompleted").Flag = row.Part("HasUnlockedHub").Flag = level != target;
            progress.Rows.Add(row);
            if (level == target) break;
        }
    }

    public byte[] Write() => file.Write();
}
