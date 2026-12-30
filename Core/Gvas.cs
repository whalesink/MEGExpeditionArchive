using System.IO;
using System.Text;

namespace MEGExpeditionArchive.Core;

// UE 4.27 tagged properties. Keep the original header, tag metadata and opaque
// payloads so editing one property doesn't reinterpret unrelated game state.
internal static class Binary
{
    public static BinaryReader Reader(this byte[] bytes) => new(new MemoryStream(bytes, false));

    public static byte[] Pack(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        write(writer);
        return stream.ToArray();
    }

    public static byte[] TakeBytes(this BinaryReader r, int count)
    {
        if (count < 0 || count > r.BaseStream.Length - r.BaseStream.Position)
            throw new InvalidDataException(Strings.Ui.BadLength);
        return r.ReadBytes(count);
    }

    public static int Count32(this BinaryReader r)
    {
        int n = r.ReadInt32();
        return n is >= 0 and <= 100000 ? n : throw new InvalidDataException(Strings.Ui.BadCount);
    }

    public static string Text(this BinaryReader r)
    {
        int size = r.ReadInt32();
        if (size == 0) return "";
        bool wide = size < 0;
        var bytes = r.TakeBytes(wide ? checked(-2 * size) : size);
        var str = (wide ? Encoding.Unicode : Encoding.Latin1).GetString(bytes);
        if (!str.EndsWith('\0')) throw new InvalidDataException(Strings.Ui.BadString);
        return str[..^1];
    }

    public static void Text(this BinaryWriter w, string str)
    {
        bool wide = !Ascii.IsValid(str);
        w.Write((str.Length + 1) * (wide ? -1 : 1));
        w.Write((wide ? Encoding.Unicode : Encoding.ASCII).GetBytes(str + '\0'));
    }

    public static void End(this BinaryReader r)
    {
        if (r.BaseStream.Position != r.BaseStream.Length)
            throw new InvalidDataException(Strings.Ui.UnknownData);
    }

    public static int MapCount(this BinaryReader r)
    {
        if (r.ReadInt32() != 0) throw new InvalidDataException(Strings.Ui.UnsupportedMap);
        return r.Count32();
    }
}

internal sealed class Tag(string name, string type, byte[] meta, byte[] data, int index = 0)
{
    public string Name { get; } = name;
    public string Type { get; } = type;
    public byte[] Meta { get; } = meta;
    public byte[] Data { get; set; } = data;
    public int Index { get; } = index;
    public bool Flag { get => Meta[0] != 0; set => Meta[0] = (byte)(value ? 1 : 0); }
    public string Text { get => Data.Reader().Text(); set => Data = Binary.Pack(w => w.Text(value)); }
    public float Number { get => BitConverter.ToSingle(Data); set => Data = BitConverter.GetBytes(value); }

    public static Tag Read(BinaryReader r, string name)
    {
        var type = r.Text();
        int size = r.ReadInt32(), index = r.ReadInt32();
        var start = r.BaseStream.Position;
        switch (type)
        {
            case "BoolProperty": r.ReadByte(); break;
            case "ByteProperty": case "EnumProperty": case "ArrayProperty": case "SetProperty":
                r.Text(); break;
            case "MapProperty": r.Text(); r.Text(); break;
            case "StructProperty": r.Text(); r.TakeBytes(16); break;
        }
        if (r.ReadBoolean()) r.TakeBytes(16);
        int length = checked((int)(r.BaseStream.Position - start));
        r.BaseStream.Position = start;
        return new(name, type, r.TakeBytes(length), r.TakeBytes(size), index);
    }

    public void Write(BinaryWriter w)
    {
        w.Text(Name);
        w.Text(Type);
        w.Write(Data.Length);
        w.Write(Index);
        w.Write(Meta);
        w.Write(Data);
    }

    public List<string> Strings()
    {
        using var r = Data.Reader();
        var values = Enumerable.Range(0, r.Count32()).Select(_ => r.Text()).ToList();
        r.End();
        return values;
    }

    public void SetStrings(List<string> values) => Data = Binary.Pack(w =>
    {
        w.Write(values.Count);
        foreach (var value in values) w.Text(value);
    });
}

internal sealed class Fields : List<Tag>
{
    public static Fields Read(BinaryReader r)
    {
        var fields = new Fields();
        while (r.Text() is { } name && name != "None")
            fields.Add(Tag.Read(r, name));
        return fields;
    }

    public void Write(BinaryWriter w)
    {
        foreach (var tag in this) tag.Write(w);
        w.Text("None");
    }

    public Tag? Find(string name) => Find(t => t.Name == name && t.Index == 0);
    public Tag Part(string prefix) => this.First(t => t.Name.StartsWith(prefix + "_", StringComparison.Ordinal));

    public Tag Ensure(string name, string type, params string[] types)
    {
        if (Find(name) is { } existing)
        {
            if (existing.Type != type) throw new InvalidDataException(Strings.Ui.WrongType(name));
            return existing;
        }
        var meta = Binary.Pack(w =>
        {
            foreach (var t in types) w.Text(t);
            if (type == "BoolProperty") w.Write(false);
            w.Write(false);
        });
        var tag = new Tag(name, type, meta, []);
        Add(tag);
        return tag;
    }

    public void SetFlag(string name, bool value)
    {
        if (value || Find(name) != null) Ensure(name, "BoolProperty").Flag = value;
    }
}

internal sealed class Gvas(byte[] header, Fields fields, byte[] tail, string className)
{
    public Fields Fields { get; } = fields;
    public string ClassName { get; } = className;

    public static Gvas Read(byte[] data)
    {
        using var r = data.Reader();
        if (r.ReadUInt32() != 0x53415647 || r.ReadInt32() != 2)
            throw new InvalidDataException(Strings.Ui.BadFormat);
        r.TakeBytes(14);
        r.Text();
        if (r.ReadInt32() != 3) throw new InvalidDataException(Strings.Ui.BadVersion);
        r.TakeBytes(r.Count32() * 20);
        string type = r.Text();
        var header = data[..(int)r.BaseStream.Position];
        var fields = Fields.Read(r);
        return new(header, fields, data[(int)r.BaseStream.Position..], type);
    }

    public byte[] Write() => Binary.Pack(w =>
    {
        w.Write(header);
        Fields.Write(w);
        w.Write(tail);
    });
}

// Struct arrays contain one additional tag whose size spans all records.
internal sealed class StructArray(Tag inner, List<Fields> rows)
{
    public List<Fields> Rows { get; } = rows;

    public static StructArray Read(Tag array)
    {
        using var r = array.Data.Reader();
        int count = r.Count32();
        var inner = Tag.Read(r, r.Text());
        r.End();
        using var body = inner.Data.Reader();
        var rows = Enumerable.Range(0, count).Select(_ => Fields.Read(body)).ToList();
        body.End();
        return new(inner, rows);
    }

    public byte[] Write() => Binary.Pack(w =>
    {
        w.Write(Rows.Count);
        inner.Data = Binary.Pack(body => Rows.ForEach(row => row.Write(body)));
        inner.Write(w);
    });
}
