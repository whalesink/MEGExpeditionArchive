using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MEGExpeditionArchive.Core;

internal static class StateJson
{
    private static bool Managed(string name) => name is "PlayerData" or "Difficulty" or "CurrentLevel"
        or "LevelsCompleted" or "IsMEGUnlocked" or "IsMEGPowerOn" or "IsMEGSecurityUnlocked" or "HasCompletedMainEnding" or "UnlockedFun";

    private static JsonNode? Value(Tag t) => t.Type switch
    {
        "BoolProperty" => t.Flag,
        "IntProperty" => BitConverter.ToInt32(t.Data),
        "FloatProperty" => t.Number,
        "StrProperty" or "NameProperty" => t.Text,
        "ArrayProperty" when t.Meta.Reader().Text() is "StrProperty" or "NameProperty" =>
            JsonSerializer.SerializeToNode(t.Strings()),
        "ArrayProperty" when t.Meta.Reader().Text() == "BoolProperty" =>
            JsonSerializer.SerializeToNode(t.Data.Skip(4).Select(b => b != 0).ToArray()),
        _ => "hex:" + Convert.ToHexString(t.Data)
    };

    public static string Export(Fields fields)
    {
        var json = new JsonObject();
        foreach (var tag in fields.Where(t => t.Index == 0 && !Managed(t.Name)))
            json.Add(tag.Name, Value(tag));
        return json.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    public static void Apply(Fields fields, string text)
    {
        var json = JsonNode.Parse(text)?.AsObject() ?? throw new InvalidDataException(Strings.Ui.JsonObject);
        foreach (var key in json.Select(p => p.Key))
        {
            if (Managed(key) || string.IsNullOrWhiteSpace(key) || key.Contains('\0') || key == "None")
                throw new InvalidDataException(Strings.Ui.ManagedKey(key));
            var value = json[key] ?? throw new InvalidDataException(Strings.Ui.NullValue(key));
            var tag = fields.Find(key);
            if (tag != null && JsonNode.DeepEquals(value, Value(tag))) continue;
            tag ??= fields.Ensure(key, value.GetValueKind() switch
            {
                JsonValueKind.True or JsonValueKind.False => "BoolProperty",
                JsonValueKind.Number when value.AsValue().TryGetValue<int>(out _) => "IntProperty",
                JsonValueKind.Number => "FloatProperty",
                JsonValueKind.String => "StrProperty",
                _ => throw new InvalidDataException(Strings.Ui.UnknownType(key))
            });
            switch (tag.Type)
            {
                case "BoolProperty": tag.Flag = value.GetValue<bool>(); break;
                case "IntProperty": tag.Data = BitConverter.GetBytes(value.GetValue<int>()); break;
                case "FloatProperty": tag.Number = value.GetValue<float>(); break;
                case "StrProperty": case "NameProperty": tag.Text = value.GetValue<string>(); break;
                case "ArrayProperty" when tag.Meta.Reader().Text() is "StrProperty" or "NameProperty":
                    tag.SetStrings(value.AsArray().Select(v => v!.GetValue<string>()).ToList());
                    break;
                case "ArrayProperty" when tag.Meta.Reader().Text() == "BoolProperty":
                    tag.Data = Binary.Pack(w =>
                    {
                        w.Write(value.AsArray().Count);
                        foreach (var cell in value.AsArray()) w.Write(cell!.GetValue<bool>());
                    });
                    break;
                default:
                    var hex = value.GetValue<string>();
                    if (!hex.StartsWith("hex:", StringComparison.Ordinal)) throw new InvalidDataException(Strings.Ui.HexRequired(key));
                    tag.Data = Convert.FromHexString(hex[4..]);
                    break;
            }
        }
        fields.RemoveAll(t => t.Index == 0 && !Managed(t.Name) && !json.ContainsKey(t.Name));
    }
}
