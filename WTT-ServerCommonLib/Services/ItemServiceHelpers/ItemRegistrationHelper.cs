using System.Reflection;
using System.Text.Json.Serialization;
using SPTarkov.Common.Extensions;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Items;
using WTTServerCommonLib.Models;

namespace WTTServerCommonLib.Services.ItemServiceHelpers;

[Injectable(InjectionType.Singleton)]
public class ItemRegistrationHelper(
    ISptLogger<ItemRegistrationHelper> logger,
    TemplateTable templateTable,
    LocaleTable localeTable,
    ItemBaseClassService itemBaseClassService,
    ItemHelper itemHelper
)
{
    public void UpdateBaseItemPropertiesWithOverrides(TemplateItemProperties? overrideProperties, TemplateItem itemClone)
    {
        if (overrideProperties is null || itemClone.Properties is null)
        {
            return;
        }

        var target = itemClone.Properties;
        var targetType = target.GetType();

        // A value type field the JSON leaves out still reads as 0 or false, so only keys the JSON held are copied
        OverridePropertiesConverter.TryGetKeys(overrideProperties, out var keys);

        foreach (var member in overrideProperties.GetType().GetMembers())
        {
            var value = member.MemberType switch
            {
                MemberTypes.Property => ((PropertyInfo)member).GetValue(overrideProperties),
                MemberTypes.Field => ((FieldInfo)member).GetValue(overrideProperties),
                _ => null,
            };

            if (value is null)
            {
                continue;
            }

            if (keys is not null && !keys.Contains(member.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? member.Name))
            {
                // Keys the model does not know are added to the clone's own instead of replacing them
                if (
                    member.IsDefined(typeof(JsonExtensionDataAttribute))
                    && value is Dictionary<string, object> extra
                    && target.TryGetExtensionData(out var targetExtra)
                )
                {
                    foreach (var (key, item) in extra)
                    {
                        targetExtra![key] = item;
                    }
                }

                continue;
            }

            var targetMember = targetType.GetMember(member.Name).FirstOrDefault();
            if (targetMember is null)
            {
                continue;
            }

            switch (targetMember.MemberType)
            {
                case MemberTypes.Property:
                    var prop = (PropertyInfo)targetMember;
                    if (prop.CanWrite)
                    {
                        prop.SetValue(target, value);
                    }

                    break;

                case MemberTypes.Field:
                    var field = (FieldInfo)targetMember;
                    if (!field.IsInitOnly)
                    {
                        field.SetValue(target, value);
                    }

                    break;
            }
        }
    }

    public void AddToItemsDb(string newItemId, TemplateItem itemToAdd)
    {
        if (!templateTable.Items.TryAdd(newItemId, itemToAdd))
        {
            logger.Warning($"Unable to add: {newItemId} To Database");
        }
    }

    public void AddToHandbookDb(string newItemId, string parentId, int priceRoubles)
    {
        templateTable.Handbook.Items.Add(
            new HandbookItem
            {
                Id = new MongoId(newItemId),
                ParentId = parentId,
                Price = priceRoubles,
            }
        );
    }

    // TODO: Use return value in validation errors logic
    // ReSharper disable once UnusedMethodReturnValue.Global
    public bool AddParentExtensionData(string newItemId)
    {
        if (!templateTable.Items.TryGetValue(newItemId, out var item))
        {
            logger.Warning($"Unable to add extension data for {newItemId}: not found in template table.");
            return false;
        }

        if (!templateTable.Items.TryGetValue(item.Parent, out var parent))
        {
            logger.Warning($"Unable to find parent of {newItemId} in template table.");
            return false;
        }

        var itemProps = item.Properties;
        if (itemProps is null)
        {
            logger.Warning($"OverrideProperties of {item.Id} is null.");
            return false;
        }

        var parentProps = parent.Properties;
        if (parentProps is null)
        {
            logger.Warning($"OverrideProperties of {parent.Id} is null.");
            return false;
        }

        // Only Release server builds give models an ExtensionData property
        if (!parentProps.TryGetExtensionData(out var parentPropsExtensionData))
        {
            logger.Warning($"Extension data of {parent.Id}'s properties is unavailable.");
            return false;
        }

        if (!itemProps.TryGetExtensionData(out var itemPropsExtensionData))
        {
            logger.Warning($"Extension data of {item.Id}'s properties is unavailable.");
            return false;
        }

        foreach (var (key, value) in parentPropsExtensionData!)
        {
            itemPropsExtensionData!.TryAdd(key, value);
        }

        return true;
    }

    public void AddToLocaleDbs(Dictionary<string, LocaleDetails> localeDetails, string newItemId)
    {
        var defaultLocale = localeDetails.Keys.FirstOrDefault();
        if (defaultLocale == null)
        {
            return;
        }

        var languages = localeTable.Languages;
        foreach (var shortNameKey in languages)
        {
            localeDetails.TryGetValue(shortNameKey.Key, out var newLocaleDetails);
            newLocaleDetails ??= localeDetails[defaultLocale];

            if (newLocaleDetails.Name == null)
            {
                continue;
            }

            if (localeTable.Global.TryGetValue(shortNameKey.Key, out var lazyLoad))
            {
                lazyLoad.AddTransformer(localeData =>
                {
                    localeData![$"{newItemId} Name"] = newLocaleDetails.Name;
                    localeData[$"{newItemId} ShortName"] = newLocaleDetails.ShortName ?? "";
                    localeData[$"{newItemId} Description"] = newLocaleDetails.Description ?? "";
                    return localeData;
                });
            }
        }
    }

    public void AddToFleaPriceDb(string newItemId, int fleaPriceRoubles)
    {
        templateTable.Prices[newItemId] = fleaPriceRoubles;
    }

    public void AddItemToBaseClassCache(Assembly _, string newItemId)
    {
        itemBaseClassService.AddItemToCache(newItemId);
        //modItemCacheService.AddModItem(_, newItemId);
    }

    public void AddToWeaponShelf(string newItemId)
    {
        List<MongoId> wallStashIds =
        [
            ItemTpl.HIDEOUTAREACONTAINER_WEAPONSTAND_STASH_1,
            ItemTpl.HIDEOUTAREACONTAINER_WEAPONSTAND_STASH_2,
            ItemTpl.HIDEOUTAREACONTAINER_WEAPONSTAND_STASH_3,
        ];

        foreach (var wallId in wallStashIds)
        {
            var wall = itemHelper.GetItem(wallId);
            if (wall.Key)
            {
                wall.Value.Properties.Grids.First().Properties.Filters.First().Filter.Add(newItemId);
            }
        }
    }

    public void AddParentData(string newItemId)
    {
        if (
            !templateTable.Items.TryGetValue(newItemId, out var item)
            || !templateTable.Items.TryGetValue(item.Parent, out var parent)
            || item.Properties == null
            || parent.Properties == null
        )
        {
            return;
        }

        var type = typeof(TemplateItemProperties);
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var property in properties)
        {
            if (!property.CanRead || !property.CanWrite)
            {
                continue;
            }
            if (property.Name == "ExtensionData")
            {
                continue;
            }

            var target = property.GetValue(item.Properties);
            if (target != null)
            {
                continue;
            }

            var source = property.GetValue(parent.Properties);
            if (source != null)
            {
                property.SetValue(item.Properties, source);
            }
        }
    }
}
