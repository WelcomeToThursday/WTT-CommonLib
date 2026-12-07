#if !UNITY_EDITOR
using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes;
using WTTClientCommonLib.Helpers;

namespace WTTClientCommonLib.Services;

public abstract class CustomTemplateIdToObjectService
{
    /// <summary>
    /// Registers IL2CPP-compatible item and template types for custom template IDs.
    /// </summary>
    public static void AddNewTemplateIdToObjectMapping(List<TemplateIdToObjectType> mappings)
    {
        foreach (var mapping in mappings)
        {
            try
            {
                RegisterMapping(mapping);
            }
            catch (Exception exception)
            {
                LogHelper.LogError($"Failed to register custom item mapping {mapping.TemplateId}: {exception}");
            }
        }
    }

    private static void RegisterMapping(TemplateIdToObjectType mapping)
    {
        var id = mapping.TemplateId;
        var itemTypes = JsonTypes.TypeTable;
        var templateTypes = JsonTypes.TemplateTypeTable;
        var constructors = JsonTypes.ItemConstructors;

        var itemType = mapping.ItemType != null && !itemTypes.ContainsKey(id) ? GetNativeType(mapping.ItemType) : null;
        var templateType = mapping.TemplateType != null && !templateTypes.ContainsKey(id) ? GetNativeType(mapping.TemplateType) : null;

        Il2CppSystem.Func<string, Il2CppSystem.Object, Item>? constructor = null;
        if (mapping.ItemType != null && mapping.Constructor is { } create && !constructors.ContainsKey(id))
        {
            var templateCast =
                mapping.TemplateType == null
                    ? null
                    : typeof(Il2CppObjectBase).GetMethod(nameof(Il2CppObjectBase.Cast))!.MakeGenericMethod(mapping.TemplateType);

            Func<string, Il2CppSystem.Object, Item> createItem = (itemId, nativeTemplate) =>
                create(itemId, templateCast == null ? nativeTemplate : templateCast.Invoke(nativeTemplate, null)!);
            constructor = DelegateSupport.ConvertDelegate<Il2CppSystem.Func<string, Il2CppSystem.Object, Item>>(createItem);
        }

        if (itemType != null)
        {
            itemTypes.Add(id, itemType);
        }
        if (templateType != null)
        {
            templateTypes.Add(id, templateType);
        }
        if (constructor != null)
        {
            constructors.Add(id, constructor);
        }
    }

    private static Il2CppSystem.Type GetNativeType(Type type)
    {
        var nativeType = Il2CppType.From(type, throwOnFailure: false);
        if (nativeType != null)
        {
            return nativeType;
        }

        ClassInjector.RegisterTypeInIl2Cpp(type);
        return Il2CppType.From(type);
    }
}
#endif
