using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Comfort.Common;
using Diz.Utils;
using EFT;
using EFT.Communications;
using EFT.Interactive;
using EFT.InventoryLogic;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
using JsonType;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;
using WTTClientCommonLib.Helpers;

namespace WTTClientCommonLib.Patches;

internal class GetActionsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(InteractionContextHelper),
            nameof(InteractionContextHelper.GetAvailableActions),
            [typeof(GamePlayerOwner), typeof(PlaceItemTrigger)]
        );
    }

    [PatchPostfix]
    public static void Postfix(GamePlayerOwner owner, PlaceItemTrigger itemTrigger, ref AvailableInteractionState? __result)
    {
        var player = owner.Player;
        if (!IsZoneAvailable(player, itemTrigger))
        {
            __result = null;
            return;
        }

        if (__result?.Actions is { Count: > 0 } || player.QuestController?.Quests is not { } quests)
        {
            return;
        }

        foreach (var checker in ZoneConditionLookup.GetCheckers(quests, itemTrigger.Id, nestedOnly: true))
        {
            if (checker.Condition.TryCast<ConditionLeaveItemAtLocation>() is not { } condition)
            {
                continue;
            }

            // Use the game's item matcher and placement action for nested objectives.
            var context = new InteractionContextHelper.__c__DisplayClass8_0
            {
                owner = owner,
                resultLeaveItem = condition,
                itemTrigger = itemTrigger,
            };
            var matcher = new InteractionContextHelper.__c__DisplayClass8_1
            {
                conditionZone = condition,
                field_Public___c__DisplayClass8_0_0 = context,
            };
            foreach (var item in player.Inventory.GetPlayerItems(EPlayerItems.InRaidItems))
            {
                if (!matcher.Method_Internal_Boolean_Item_PDM_0(item))
                {
                    continue;
                }

                context.resultItem = item;
                var placement = new InteractionContextHelper.__c__DisplayClass8_2 { field_Public___c__DisplayClass8_0_0 = context };
                __result = new AvailableInteractionState
                {
                    Actions = new Il2CppSystem.Collections.Generic.List<InteractionAction>
                    {
                        new() { Name = "place".Localized(null), Action = (Action)placement._GetAvailableActions_b__1 },
                    },
                };
                return;
            }
        }
    }

    private static bool IsZoneAvailable(Player player, TriggerWithId trigger)
    {
        if (!trigger.TryGetTimeRestrictions(out var restrictions))
        {
            return true;
        }

        var hour = player.GameWorld.GameDateTime.Calculate().Hour;
        return hour >= restrictions!.from && (long)hour < (long)restrictions.from + restrictions.to;
    }

    internal static AvailableInteractionState? GetSalvageActions(GamePlayerOwner owner, SalvageItemTrigger salvageTrigger)
    {
        var player = owner.Player;
        if (!IsZoneAvailable(player, salvageTrigger))
        {
            return null;
        }

        var inventoryController = player.InventoryController?.TryCast<InventoryController>();
        if (inventoryController == null)
        {
            LogHelper.LogError("InventoryController is null");
            return null;
        }

        var questBook = player.QuestController?.Quests;
        if (questBook == null)
        {
            return null;
        }

        if (
            !ZoneConditionLookup
                .GetCheckers(questBook, salvageTrigger.Id)
                .Any(checker => checker.Condition?.TryCast<ConditionSalvage>() != null)
        )
        {
            return null;
        }

        var actions = new Il2CppSystem.Collections.Generic.List<InteractionAction>
        {
            new()
            {
                Name = "SALVAGE_ZONE".Localized(null),
                Action = (Action)(() => StartSalvage(owner, salvageTrigger, inventoryController)),
            },
        };

        return new AvailableInteractionState { Actions = actions };
    }

    private static void StartSalvage(GamePlayerOwner owner, SalvageItemTrigger trigger, InventoryController inventoryController)
    {
        var player = owner.Player;
        var items = player.Inventory.GetPlayerItems(EPlayerItems.InRaidItems).ToArray();

        MongoID requiredTpl = trigger.RequiredItemTpl;
        var requiredItem = items.FirstOrDefault(i => i.TemplateId == requiredTpl);

        if (requiredItem == null)
        {
            var itemName = requiredTpl.LocalizedName();
            var message = string.Format("YOU_NEED_ITEM_TO_SALVAGE".Localized(null), itemName);

            NotificationManager.DisplaySingletonWarningNotification(message);
            return;
        }

        if (player.CurrentState?.TryCast<IdlePlayerState>() == null)
        {
            NotificationManager.DisplaySingletonWarningNotification("CANT_SALVAGE_WHILE_MOVING".Localized(null));
            return;
        }

        owner.ShowObjectivesPanel("SALVAGING_OBJECTIVE", trigger.SalvageTime);

        var state = player.CurrentManagedState;
        var isSilent = true;
        var isMultitool = false;
        var time = trigger.SalvageTime;
        async void OnPlantComplete(bool success)
        {
            player.PlantItem(requiredItem.TemplateId, trigger.Id, success);
            owner.CloseObjectivesPanel();

            if (!success)
            {
                owner.ClearInteractionState();
                return;
            }

            owner.ClearInteractionState();
            await ApplySalvageAsync(trigger, requiredItem, inventoryController, owner);
        }
        state.Plant(isSilent, isMultitool, time, (Action<bool>)OnPlantComplete);
    }

    private static async Task ApplySalvageAsync(
        SalvageItemTrigger trigger,
        Item requiredItem,
        InventoryController inventoryController,
        GamePlayerOwner owner
    )
    {
        var player = owner.Player;
        var itemUiContext = ItemUiContext.Instance;

        if (itemUiContext == null)
        {
            LogHelper.LogError("ItemUiContext.Instance is null");
            return;
        }

        if (trigger.ConsumeRequiredItem)
        {
            try
            {
                var removeResult = ItemManipulator.Remove(requiredItem, inventoryController, simulate: true);

                if (removeResult.Failed)
                {
                    LogHelper.LogError($"Failed to remove required item: {removeResult.Error}");
                    return;
                }

                var netResult = await inventoryController.TryRunNetworkTransaction(removeResult, null).AsManaged();
                if (!netResult.Succeed)
                {
                    LogHelper.LogError("Network transaction for removing required item failed");
                    return;
                }
            }
            catch (Exception ex)
            {
                LogHelper.LogError($"Exception removing required item: {ex}");
                return;
            }
        }

        foreach (var reward in trigger.Rewards)
        {
            for (var i = 0; i < reward.Count; i++)
            {
                try
                {
                    var itemFactory = Singleton<ItemFactory>.Instance;
                    if (itemFactory == null)
                    {
                        LogHelper.LogError("ItemFactoryClass.Instance is null");
                        return;
                    }

                    var fakeStash = itemFactory.CreateFakeStash(null);
                    var fakeGrid = new Grid("salvage fake stash", 5, 5, false, Array.Empty<ItemFilter>(), fakeStash);

                    fakeStash.Grids[0] = fakeGrid;

                    fakeStash.CurrentAddress = inventoryController.CreateItemAddress();

                    IDatabaseIdGenerator idGen = inventoryController;
                    var newId = new MongoID(idGen.NextId);
                    var rootMongo = new MongoID(fakeStash.Id);

                    var flat = new FlatItem
                    {
                        _id = newId,
                        _tpl = new MongoID(reward.ItemTpl),
                        parentId = rootMongo,
                        slotId = fakeGrid.ID,
                        location = null,
                        upd = null,
                    };

                    var flatArray = new[] { flat };

                    Singleton<ItemFactory>.Instance.FlatItemsToTree(
                        flatArray,
                        false,
                        new Il2CppSystem.Collections.Generic.Dictionary<string, Item> { { fakeStash.Id, fakeStash } }
                    );

                    foreach (var item in fakeGrid.Items.ToArray())
                    {
                        item.SpawnedInSession = true;

                        var targets = new Il2CppSystem.Collections.Generic.List<CompoundItem>();
                        if (reward.ToQuestInventory)
                        {
                            var questInventory = inventoryController.Inventory.QuestRaidItems;
                            if (questInventory != null)
                            {
                                targets.Add(questInventory);
                            }
                        }
                        else
                        {
                            foreach (var equipment in inventoryController.Inventory.Equipment.ToEnumerable())
                            {
                                if (equipment?.TryCast<CompoundItem>() is { } compoundItem)
                                {
                                    targets.Add(compoundItem);
                                }
                            }
                        }

                        if (targets.Count == 0)
                        {
                            LogHelper.LogError($"No in-raid targets for salvage reward {reward.ItemTpl}");
                            continue;
                        }

                        const ItemManipulator.EMoveItemOrder flags =
                            ItemManipulator.EMoveItemOrder.PickUp | ItemManipulator.EMoveItemOrder.IgnoreItemParent;

                        var op = ItemManipulator.QuickFindAppropriatePlace(item, inventoryController, targets, flags, simulate: true);

                        if (op.Failed)
                        {
                            LogHelper.LogError($"QuickFind failed for salvage reward {reward.ItemTpl}: {op.Error}");
                            continue;
                        }

                        var tx = await inventoryController.TryRunNetworkTransaction(op, null).AsManaged();
                        if (!tx.Succeed)
                        {
                            LogHelper.LogError($"Network transaction failed for salvage reward {reward.ItemTpl}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.LogError($"Error preparing salvage reward {reward.ItemTpl}: {ex}");
                }
            }
        }

        try
        {
            ItemDroppedAtPlacePatch.CompleteZoneCondition(player, trigger.Id, salvage: true);
            player.RemoveTriggerZone(trigger);
            SalvageZoneTracker.Clear(player, trigger);
        }
        catch (Exception ex)
        {
            LogHelper.LogError($"Error removing salvage trigger: {ex}");
        }
    }
}
