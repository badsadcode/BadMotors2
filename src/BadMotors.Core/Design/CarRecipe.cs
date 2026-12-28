using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BadMotors.Core;

/// <summary>What goes under the skin. Both only show on the closest level of detail.</summary>
public sealed record CarInclude(bool Interior = true, bool Engine = true);

/// <summary>
/// Everything needed to build the same car again. The JSON has the same shape as in the old version, so recipes can move between the two.
/// Seed 0 is the pure design; any other seed varies it a little.
/// </summary>
public sealed record CarRecipe
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, Converters = { new SettingConverter() },
    };

    public string Type { get; init; } = "sedan";
    public string Era { get; init; } = "80s";
    public string? Purpose { get; init; }
    public long? Seed { get; init; }
    /// <summary>Numbers (double) and choices (string) that replace those of the design. This is what the sliders write.</summary>
    public SortedDictionary<string, object>? Set { get; init; }
    public string? Paint { get; init; }
    /// <summary>Lettering on the flanks, up to 18 characters, and a number of up to 6.</summary>
    public string? Text { get; init; }
    public string? Number { get; init; }
    /// <summary>Colour of the lettering. Without it, whatever can be read on the paint.</summary>
    public string? Ink { get; init; }
    /// <summary>The name of a picture you painted yourself, see <see cref="PictureGallery"/>.</summary>
    public string? Art { get; init; }
    /// <summary>Level of detail: 0 close by, 1 in the middle, 2 far away.</summary>
    public int? Lod { get; init; }
    public CarInclude? Include { get; init; }

    /// <summary>The same recipe with one setting changed, or without it when the value is null.</summary>
    public CarRecipe With(string key, object? value)
    {
        var set = Set is null ? [] : new SortedDictionary<string, object>(Set);
        if (value is null) set.Remove(key); else set[key] = value;
        return this with { Set = set.Count == 0 ? null : set };
    }

    public string ToJson(bool indented = true) => JsonSerializer.Serialize(this, indented ? new JsonSerializerOptions(Json) { WriteIndented = true } : Json);

    public static CarRecipe FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<CarRecipe>(json, Json) ?? throw new FormatException("This recipe is empty."); }
        catch (JsonException e) { throw new FormatException("This isn't a BadMotors recipe: " + e.Message, e); }
    }

    /// <summary>Two recipes are equal when they say the same thing. (A record would compare the two dictionaries by address.)</summary>
    public bool Equals(CarRecipe? other) => other is not null && ToJson(false) == other.ToJson(false);
    public override int GetHashCode() => ToJson(false).GetHashCode();

    /// <summary>Reads a setting as a plain number or text instead of a JsonElement.</summary>
    private sealed class SettingConverter : JsonConverter<object>
    {
        public override object Read(ref Utf8JsonReader reader, System.Type type, JsonSerializerOptions options) => reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetDouble(),
            JsonTokenType.String => reader.GetString()!,
            _ => throw new JsonException("a setting is a number or a text"),
        };

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            if (value is string text) writer.WriteStringValue(text); else writer.WriteNumberValue(Convert.ToDouble(value));
        }
    }
}
