using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace WTTServerCommonLib.Models;

/// <summary>
///     Reads item override properties and remembers which keys the JSON held, because every value type field the
///     JSON leaves out still reads as 0 or false
/// </summary>
public class OverridePropertiesConverter : JsonConverter<TemplateItemProperties>
{
    private static readonly ConditionalWeakTable<TemplateItemProperties, HashSet<string>> ReadKeys = new();

    /// <summary>
    ///     Get the JSON keys an override object was read from
    /// </summary>
    /// <param name="overrides">Override properties</param>
    /// <param name="keys">Keys of the JSON object, compared without case</param>
    /// <returns>False when the overrides were not read through this converter</returns>
    public static bool TryGetKeys(TemplateItemProperties overrides, out HashSet<string>? keys)
    {
        return ReadKeys.TryGetValue(overrides, out keys);
    }

    public override TemplateItemProperties? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var overrides = document.RootElement.Deserialize<TemplateItemProperties>(options);
        if (overrides is not null && document.RootElement.ValueKind == JsonValueKind.Object)
        {
            var keys = document.RootElement.EnumerateObject().Select(property => property.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            ReadKeys.AddOrUpdate(overrides, keys);
        }

        return overrides;
    }

    public override void Write(Utf8JsonWriter writer, TemplateItemProperties value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, options);
    }
}
