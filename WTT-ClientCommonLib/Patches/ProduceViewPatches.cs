using System;
using System.Reflection;
using EFT.Hideout;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.UI;
using WTTClientCommonLib.Helpers;
using WTTClientCommonLib.Models;
using WTTClientCommonLib.Services;
using Object = UnityEngine.Object;

namespace WTTClientCommonLib.Patches;

public class ProduceViewShowPatch : ModulePatch
{
    private const string ResultsGroupName = "WTT_CraftResults";

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(ProduceView),
            nameof(ProduceView.Show),
            [
                typeof(ItemUiContext),
                typeof(InventoryController),
                typeof(ProductionScheme),
                typeof(ItemsProducerBase),
                typeof(Il2CppSystem.Action<string>),
                typeof(Il2CppSystem.Action<string>),
                typeof(bool),
            ]
        );
    }

    [PatchPrefix]
    private static void PatchPrefix(ProduceView __instance)
    {
        var originalFactory = __instance._resultItemIconViewFactory;
        if (originalFactory)
        {
            RestoreResultFactory(originalFactory.transform);
        }
    }

    [PatchPostfix]
    private static void PatchPostfix(
        ProduceView __instance,
        ItemUiContext itemUiContext,
        InventoryController inventoryController,
        ProductionScheme scheme
    )
    {
        var originalFactory = __instance._resultItemIconViewFactory;
        if (!originalFactory)
        {
            return;
        }

        var extendedScheme = ExtendedRecipeLoader.Instance?.GetExtendedScheme(scheme._id);
        if (extendedScheme == null)
        {
            return;
        }

        extendedScheme.LoadResultItems();
        if (extendedScheme.FirstResult is not { } firstStack)
        {
            return;
        }

        ShowResult(originalFactory, firstStack, inventoryController, itemUiContext);
        if (extendedScheme.ResultItemStacks.Count <= 1)
        {
            return;
        }

        var produceLayout = __instance.GetComponent<HorizontalLayoutGroup>();
        if (produceLayout)
        {
            produceLayout.childScaleHeight = true;
        }

        var factoryTransform = originalFactory.transform;
        var siblingIndex = factoryTransform.GetSiblingIndex();
        var resultGroup = new GameObject(ResultsGroupName);
        resultGroup.transform.SetParent(factoryTransform.parent, false);
        resultGroup.transform.SetSiblingIndex(siblingIndex);

        var layout = resultGroup.AddComponent<HorizontalLayoutGroup>();
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = 10f;

        factoryTransform.SetParent(resultGroup.transform, false);
        foreach (var stack in extendedScheme.ResultItemStacks.Values)
        {
            if (ReferenceEquals(stack, firstStack))
            {
                continue;
            }

            var factory = Object
                .Instantiate(originalFactory.gameObject, resultGroup.transform, false)
                .GetComponent<HideoutItemViewFactory>();
            var container = factory.transform.Find("ItemViewContainer");
            if (container)
            {
                foreach (var child in container.GetChildren())
                {
                    if (child.gameObject.name.Contains("hideout_layout", StringComparison.Ordinal))
                    {
                        Object.Destroy(child.gameObject);
                    }
                }
            }

            ShowResult(factory, stack, inventoryController, itemUiContext);
        }
    }

    private static void RestoreResultFactory(Transform factory)
    {
        var container = factory.parent;
        if (!container || container.name != ResultsGroupName)
        {
            return;
        }

        var siblingIndex = container.GetSiblingIndex();
        factory.SetParent(container.parent, false);
        factory.SetSiblingIndex(siblingIndex);
        container.gameObject.SetActive(false);
        Object.Destroy(container.gameObject);
    }

    private static void ShowResult(
        HideoutItemViewFactory factory,
        RecipeResultStack stack,
        InventoryController inventoryController,
        ItemUiContext context
    )
    {
        factory.Show(stack.Item, inventoryController, context);

        if (stack.MinStackCount >= 1 && stack.MinStackCount < stack.MaxStackCount)
        {
            var templateId = stack.Item.TemplateId.ToString();
            var minimum = StackCountDisplayHelper.GetShortBalance(stack.MinStackCount.Value, templateId);
            var maximum = StackCountDisplayHelper.GetShortBalance(stack.MaxStackCount.Value, templateId);
            factory.SetCounterText($"{minimum} - {maximum}");
            factory.ShowInfo(true, false);
        }
        else
        {
            factory.SetCounterText(stack.Count.ToString());
            factory.ShowInfo(stack.Count > 1, false);
        }
    }
}
