using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using EFT;
using EFT.Hideout;
using Il2CppInterop.Runtime;
using WTTClientCommonLib.Helpers;
using NativeJson = Newtonsoft.Json.JsonConvert;

namespace WTTClientCommonLib.Converters;

public class RequirementArrayConverter : JsonConverter<Requirement[]>
{
    public override Requirement[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        return ReadRequirements(document.RootElement.EnumerateArray());
    }

    internal static Requirement[] ReadRequirements(IEnumerable<JsonElement> tokens)
    {
        var result = new List<Requirement>();

        foreach (var token in tokens)
        {
            if (token.ValueKind != JsonValueKind.Object || !token.TryGetProperty("type", out var typeProperty))
            {
                continue;
            }

            var typeName = typeProperty.ToString();
            if (!Enum.TryParse(typeName, true, out ERequirementType requirementType))
            {
                LogHelper.LogWarn($"Unknown requirement type {typeName}");
                continue;
            }

            var json = token.GetRawText();
            var requirement = requirementType switch
            {
                ERequirementType.Area => ReadRequirement<AreaRequirement>(json),
                ERequirementType.BodyPartBuff => ReadRequirement<BodyPartBuffRequirement>(json),
                ERequirementType.GameVersion => ReadRequirement<GameVersionRequirement>(json),
                ERequirementType.Health => ReadRequirement<HealthRequirement>(json),
                ERequirementType.Item => ReadRequirement<ItemRequirement>(json),
                ERequirementType.QuestComplete => ReadRequirement<QuestRequirement>(json),
                ERequirementType.Resource => ReadRequirement<ResourceRequirement>(json),
                ERequirementType.Skill => ReadRequirement<SkillRequirement>(json),
                ERequirementType.Tool => ReadRequirement<ToolRequirement>(json),
                ERequirementType.TraderLoyalty => ReadRequirement<TraderLoyaltyRequirement>(json),
                ERequirementType.TraderUnlock => ReadRequirement<TraderUnlockRequirement>(json),
                _ => null,
            };

            if (requirement == null)
            {
                LogHelper.LogWarn($"Could not read requirement type {typeName}");
                continue;
            }

            result.Add(requirement);
        }

        return result.ToArray();
    }

    private static Requirement? ReadRequirement<T>(string json)
        where T : Requirement
    {
        return NativeJson.DeserializeObject(json, Il2CppType.Of<T>(), EftJsonConverters.SerializerSettings)?.Cast<T>();
    }

    public override void Write(Utf8JsonWriter writer, Requirement[] value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, WriteRequirements(value), options);
    }

    internal static JsonElement[] WriteRequirements(IEnumerable<Requirement> requirements)
    {
        return requirements
            .Select(requirement => JsonElement.Parse(NativeJson.SerializeObject(requirement, EftJsonConverters.SerializerSettings)))
            .ToArray();
    }
}
