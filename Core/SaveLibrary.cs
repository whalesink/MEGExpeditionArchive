using System.IO;
using System.Text.RegularExpressions;

namespace MEGExpeditionArchive.Core;

internal sealed record Entry(string Slot, string Title, DateTime Created, DateTime Modified,
                             string Difficulty, Level Level, byte[] Bytes)
{
    public string DifficultyText => Strings.Ui.Difficulty(Difficulty);
    public string DateText => Strings.Ui.CreatedAt(Created);
    public string Mode => Slot.Split('_')[0];
    public string Filename => Slot + ".sav";
    public override string ToString() => $"{Title}  ·  {DifficultyText}  ·  {Level.Title}";
}

internal sealed class RegistrySave
{
    private readonly Gvas file;
    private readonly List<string> visible;
    private readonly Dictionary<string, string> names = new(StringComparer.OrdinalIgnoreCase);

    public RegistrySave(byte[] bytes)
    {
        file = Gvas.Read(bytes);
        if (!file.ClassName.Contains("MySaveGame"))
            throw new InvalidDataException(Strings.Ui.WrongIndex);
        visible = file.Fields.Find("SingleplayerSaves")?.Strings() ?? [];
        if (file.Fields.Find("SaveDisplayNamesLookup") is not { } map) return;
        using var r = map.Data.Reader();
        int count = r.MapCount();
        for (int i = 0; i < count; i++) names.Add(r.Text(), r.Text());
        r.End();
    }

    public string Title(string slot, string fallback) =>
        names.TryGetValue(slot, out var name) && !string.IsNullOrWhiteSpace(name) ? name : fallback;

    public byte[] Change(string? old, string? next, string title)
    {
        if (old != null)
        {
            visible.RemoveAll(s => s.Equals(old, StringComparison.OrdinalIgnoreCase));
            names.Remove(old);
        }
        if (next != null)
        {
            if (visible.Contains(next, StringComparer.OrdinalIgnoreCase) || names.ContainsKey(next))
                throw new IOException(Strings.Ui.DuplicateIndex);
            visible.Insert(0, next);
            names.Add(next, title);
        }
        file.Fields.Ensure("SingleplayerSaves", "ArrayProperty", "StrProperty").SetStrings(visible);
        file.Fields.Ensure("SaveDisplayNamesLookup", "MapProperty", "StrProperty", "StrProperty").Data =
            Binary.Pack(w =>
            {
                w.Write(0);
                w.Write(names.Count);
                foreach (var pair in names)
                {
                    w.Text(pair.Key);
                    w.Text(pair.Value);
                }
            });
        return file.Write();
    }
}

internal sealed class SaveLibrary(string folder)
{
    private static readonly Regex Pattern = new(@"^(MULTIPLAYER|SINGLEPLAYER)_(.+)_([^_]+)$", RegexOptions.IgnoreCase);
    public string Folder { get; } = Path.GetFullPath(folder);
    // Keep existing backup histories together, even across an application upgrade.
    public string Backups
    {
        get
        {
            var legacy = Path.Combine(Folder, ".ETBSaver");
            return Directory.Exists(legacy) ? legacy : Path.Combine(Folder, ".MEGExpeditionArchive");
        }
    }
    private string Main => Path.Combine(Folder, "MAINSAVE.sav");
    private byte[]? indexBytes;
    public List<string> Warnings { get; } = [];

    public List<Entry> Scan()
    {
        Warnings.Clear();
        indexBytes = null;
        List<Entry> entries = [];
        RegistrySave? registry = null;
        try
        {
            if (!File.Exists(Main)) throw new IOException(Strings.Ui.MissingIndex);
            var bytes = File.ReadAllBytes(Main);
            registry = new(bytes);
            indexBytes = bytes;
        }
        catch (Exception ex) { Warnings.Add(Strings.Ui.ReadOnly(ex.Message)); }
        if (!Directory.Exists(Folder)) return entries;

        foreach (var path in Directory.EnumerateFiles(Folder, "*.sav"))
        {
            var slot = Path.GetFileNameWithoutExtension(path);
            var match = Pattern.Match(slot);
            if (!match.Success) continue;
            try
            {
                var bytes = File.ReadAllBytes(path);
                var save = new GameSave(bytes);
                var fallback = match.Groups[2].Value;
                string difficulty = save.Properties.Find("Difficulty") == null
                    ? Catalog.Difficulties.FirstOrDefault(d => d.Equals(match.Groups[3].Value, StringComparison.OrdinalIgnoreCase)) ?? "Normal"
                    : save.Difficulty;
                entries.Add(new(slot, registry?.Title(slot, fallback) ?? fallback, File.GetCreationTime(path),
                    File.GetLastWriteTime(path), difficulty, save.Current, bytes));
            }
            catch (Exception ex) { Warnings.Add($"{slot} · {ex.Message}"); }
        }
        return entries.OrderByDescending(e => e.Modified).ToList();
    }

    public void Save(Entry? original, string name, GameSave game)
    {
        name = name.Trim();
        if (name.Length is 0 or > 100 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException(Strings.Ui.InvalidName);
        string stem = original != null && name == original.Title
            ? original.Slot[..original.Slot.LastIndexOf('_')]
            : $"{original?.Mode ?? "MULTIPLAYER"}_{name}";
        string slot = $"{stem}_{game.Difficulty}";
        var bytes = game.Write();
        _ = new GameSave(bytes).Difficulty;
        Apply(original, slot, name, bytes);
    }

    public void Delete(Entry entry) => Apply(entry, null, "", null);

    private static void Verify(string path, byte[] expected)
    {
        if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(expected))
            throw new IOException(Strings.Ui.ExternalChange);
    }

    private static void Replace(string path, byte[] bytes, bool overwrite, DateTime? created = null)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, bytes);
            if (created.HasValue) File.SetCreationTime(temp, created.Value);
            File.Move(temp, path, overwrite);
        }
        finally { File.Delete(temp); }
    }

    private void Apply(Entry? old, string? slot, string name, byte[]? bytes)
    {
        if (indexBytes == null) throw new IOException(Strings.Ui.InvalidIndex);
        var source = old == null ? null : Path.Combine(Folder, old.Filename);
        var target = slot == null ? null : Path.Combine(Folder, slot + ".sav");
        bool same = string.Equals(source, target, StringComparison.OrdinalIgnoreCase);
        // Both application versions must contend for the same lock.
        using var guard = new FileStream(Path.Combine(Folder, ".etbsaver.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        Verify(Main, indexBytes);
        if (source != null) Verify(source, old!.Bytes);
        if (!same && File.Exists(target)) throw new IOException(Strings.Ui.DuplicateSave);
        var updated = new RegistrySave(indexBytes).Change(old?.Slot, slot, name);
        _ = new RegistrySave(updated);

        string dir = Path.Combine(Backups, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        File.Copy(Main, Path.Combine(dir, "MAINSAVE.sav"));
        if (source != null) File.Copy(source, Path.Combine(dir, old!.Filename));

        bool wroteSave = false, wroteIndex = false;
        try
        {
            if (target != null)
            {
                Replace(target, bytes!, same, old?.Created);
                wroteSave = true;
            }
            Verify(Main, indexBytes);
            Replace(Main, updated, true);
            wroteIndex = true;
            if (source != null && !same)
            {
                Verify(source, old!.Bytes);
                File.Delete(source);
            }
            indexBytes = updated;
        }
        catch (Exception failure)
        {
            try
            {
                if (wroteIndex) Replace(Main, indexBytes, true);
                if (wroteSave)
                {
                    if (same) Replace(source!, old!.Bytes, true, old.Created);
                    else File.Delete(target!);
                }
            }
            catch (Exception rollback)
            {
                throw new IOException(Strings.Ui.RestoreFailed(dir, rollback.Message), failure);
            }
            throw;
        }
    }
}
