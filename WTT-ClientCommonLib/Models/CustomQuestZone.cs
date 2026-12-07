using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using EFT.Quests;

namespace WTTClientCommonLib.Models;

public class CustomQuestZone
{
    public string ZoneId { get; set; }
    public string ZoneName { get; set; }
    public string ZoneLocation { get; set; }
    public string ZoneType { get; set; }
    public string FlareType { get; set; }

    public ZoneTransform Position { get; set; }
    public ZoneTransform Rotation { get; set; }
    public ZoneTransform Scale { get; set; }

    public List<ZoneTransforms>? GroupPosition { get; set; }

    public SalvageConfig? Salvage { get; set; }

    [JsonConverter(typeof(ConditionTimeComparerConverter))]
    public ConditionTimeComparer? TimeRestriction { get; set; }
}

internal sealed class ConditionTimeComparerConverter : JsonConverter<ConditionTimeComparer>
{
    public ConditionTimeComparerConverter() { }

    public override ConditionTimeComparer Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var hours = JsonSerializer.Deserialize<TimeRestrictionHours>(ref reader, options);
        return new ConditionTimeComparer { from = hours.From ?? 0, to = hours.To ?? 0 };
    }

    public override void Write(Utf8JsonWriter writer, ConditionTimeComparer value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, new TimeRestrictionHours(value.from, value.to), options);
    }

    private readonly record struct TimeRestrictionHours(
        [property: JsonPropertyName("from")] int? From,
        [property: JsonPropertyName("to")] int? To
    );
}

public class SalvageConfig
{
    public string RequiredItemTpl { get; set; } = "";
    public float SalvageTime { get; set; } = 10f;
    public bool ConsumeRequiredItem { get; set; } = true;

    public List<SalvageRewardConfig> Rewards { get; set; } = [];
}

public class SalvageRewardConfig
{
    public string ItemTpl { get; set; } = "";
    public int Count { get; set; } = 1;
    public bool ToQuestInventory { get; set; } = false;
}
