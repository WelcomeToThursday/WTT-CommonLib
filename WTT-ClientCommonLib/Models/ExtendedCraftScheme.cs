using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Comfort.Common;
using EFT;
using EFT.Hideout;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using JsonType;
using WTTClientCommonLib.Converters;
using NativeJson = Newtonsoft.Json.JsonConvert;

namespace WTTClientCommonLib.Models;

[JsonConverter(typeof(ExtendedProductionSchemeConverter))]
public class ExtendedProductionScheme : BaseHideoutScheme
{
    private bool _itemsLoaded;

    public Dictionary<string, CustomCraftResult> EndProductItems { get; set; } = [];
    public new Requirement[] requirements
    {
        get => base.requirements?.ToArray() ?? [];
        set => base.requirements = value;
    }

    public Dictionary<string, RecipeResultStack> ResultItemStacks = [];
    public RecipeResultStack? FirstResult;

    public void LoadResultItems()
    {
        if (_itemsLoaded)
        {
            return;
        }

        foreach (var (resultId, craftResult) in EndProductItems)
        {
            if (craftResult?.Items is not { Length: > 0 } flatItems || ResultItemStacks.ContainsKey(resultId))
            {
                continue;
            }

            var root = Array.Find(flatItems, item => item != null && string.IsNullOrEmpty(item.slotId));
            if (root == null)
            {
                continue;
            }

            var items = Singleton<ItemFactory>.Instance.FlatItemsToTree(flatItems).Items;
            if (!items.TryGetValue(root._id.ToString(), out var item))
            {
                continue;
            }

            var resultStack = new RecipeResultStack { Item = item, Count = craftResult.Count };
            if (craftResult.MinStackCount.HasValue && craftResult.MaxStackCount.HasValue)
            {
                resultStack.MinStackCount = craftResult.MinStackCount;
                resultStack.MaxStackCount = craftResult.MaxStackCount;
            }

            ResultItemStacks.Add(resultId, resultStack);
            FirstResult ??= resultStack;
        }

        _itemsLoaded = true;
    }
}

public class RecipeResultStack
{
    public Item Item;
    public int Count;
    public int? MinStackCount;
    public int? MaxStackCount;
}

[JsonConverter(typeof(CustomCraftResultConverter))]
public class CustomCraftResult
{
    public int Count { get; set; }

    public int? MinStackCount { get; set; }

    public int? MaxStackCount { get; set; }

    public FlatItem[] Items { get; set; } = [];
}

internal sealed class ExtendedProductionSchemeConverter : JsonConverter<ExtendedProductionScheme>
{
    public ExtendedProductionSchemeConverter() { }

    public override ExtendedProductionScheme Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var recipe = JsonSerializer.Deserialize<RecipeJson>(ref reader, options)!;
        return new ExtendedProductionScheme
        {
            _id = recipe.Id,
            areaType = recipe.AreaType,
            count = recipe.Count,
            continuous = recipe.Continuous,
            productionLimitCount = recipe.ProductionLimitCount,
            isCodeProduction = recipe.IsCodeProduction,
            productionTime = recipe.ProductionTime,
            needFuelForAllProductionTime = recipe.NeedFuelForAllProductionTime,
            locked = recipe.Locked,
            requirements = RequirementArrayConverter.ReadRequirements(recipe.Requirements ?? []),
            EndProductItems = recipe.EndProductItems?.ToDictionary(pair => pair.Key, pair => pair.Value.ToCraftResult()) ?? [],
        };
    }

    public override void Write(Utf8JsonWriter writer, ExtendedProductionScheme value, JsonSerializerOptions options)
    {
        var recipe = new RecipeJson(
            value._id,
            value.areaType,
            value.count,
            value.continuous,
            value.productionLimitCount,
            value.isCodeProduction,
            value.productionTime,
            value.needFuelForAllProductionTime,
            value.locked,
            RequirementArrayConverter.WriteRequirements(value.requirements),
            value.EndProductItems.ToDictionary(pair => pair.Key, pair => CraftResultJson.FromCraftResult(pair.Value))
        );
        JsonSerializer.Serialize(writer, recipe, options);
    }

    // Keep native wrappers outside the serializer's metadata graph. Their generated
    // members include implementation details such as Il2CppSystem.Action.Method.
    internal sealed record RecipeJson(
        [property: JsonPropertyName("_id")] string Id,
        [property: JsonPropertyName("areaType")] int AreaType,
        [property: JsonPropertyName("count")] int Count,
        [property: JsonPropertyName("continuous")] bool Continuous,
        [property: JsonPropertyName("productionLimitCount")] int ProductionLimitCount,
        [property: JsonPropertyName("isCodeProduction")] bool IsCodeProduction,
        [property: JsonPropertyName("productionTime")] float ProductionTime,
        [property: JsonPropertyName("needFuelForAllProductionTime")] bool NeedFuelForAllProductionTime,
        [property: JsonPropertyName("locked")] bool Locked,
        [property: JsonPropertyName("requirements")] JsonElement[]? Requirements,
        [property: JsonPropertyName("endProductItems")] Dictionary<string, CraftResultJson>? EndProductItems
    );
}

internal sealed class CustomCraftResultConverter : JsonConverter<CustomCraftResult>
{
    public CustomCraftResultConverter() { }

    public override CustomCraftResult Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return JsonSerializer.Deserialize<CraftResultJson>(ref reader, options)!.ToCraftResult();
    }

    public override void Write(Utf8JsonWriter writer, CustomCraftResult value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, CraftResultJson.FromCraftResult(value), options);
    }
}

internal sealed record CraftResultJson(
    [property: JsonPropertyName("count")] int Count,
    [property: JsonPropertyName("minStackCount")] int? MinStackCount,
    [property: JsonPropertyName("maxStackCount")] int? MaxStackCount,
    [property: JsonPropertyName("items")] JsonElement[]? Items
)
{
    public CustomCraftResult ToCraftResult()
    {
        var items = new List<FlatItem>();
        foreach (var item in Items ?? [])
        {
            if (item.ValueKind == JsonValueKind.Object)
            {
                var wrapper = NativeJson.DeserializeObject(
                    item.GetRawText(),
                    Il2CppType.Of<FlatItem>(),
                    EftJsonConverters.SerializerSettings
                );
                if (wrapper != null)
                {
                    items.Add(wrapper.Cast<FlatItem>());
                }
            }
        }

        return new CustomCraftResult
        {
            Count = Count,
            MinStackCount = MinStackCount,
            MaxStackCount = MaxStackCount,
            Items = items.ToArray(),
        };
    }

    public static CraftResultJson FromCraftResult(CustomCraftResult result)
    {
        var items = result
            .Items.Select(item => JsonElement.Parse(NativeJson.SerializeObject(item, EftJsonConverters.SerializerSettings)))
            .ToArray();
        return new CraftResultJson(result.Count, result.MinStackCount, result.MaxStackCount, items);
    }
}
