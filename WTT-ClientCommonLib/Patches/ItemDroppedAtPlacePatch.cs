using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Quests;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

internal class ItemDroppedAtPlacePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(
            typeof(InteractionContextHelper.__c__DisplayClass8_0),
            nameof(InteractionContextHelper.__c__DisplayClass8_0._GetAvailableActions_b__3)
        );
    }

    [PatchPostfix]
    public static void Postfix(InteractionContextHelper.__c__DisplayClass8_0 __instance, IResult discardResult)
    {
        if (
            discardResult?.Succeed == true
            && __instance.owner?.Player is { } player
            && __instance.itemTrigger is { } trigger
            && __instance.resultLeaveItem is { } condition
        )
        {
            CompleteZoneCondition(player, trigger.Id, salvage: false, condition);
        }
    }

    internal static void CompleteZoneCondition(Player player, string zoneId, bool salvage, ConditionLeaveItemAtLocation? placed = null)
    {
        var questBook = player.QuestController?.Quests;
        if (questBook == null)
        {
            return;
        }

        foreach (var quest in questBook)
        {
            if (
                quest == null
                || quest.QuestStatus is not (EQuestStatus.Started or EQuestStatus.AvailableForFinish)
                || quest.ProgressCheckers == null
                || quest.Conditions == null
            )
            {
                continue;
            }

            foreach (var kvp in quest.Conditions)
            {
                var status = kvp.Key;
                var bucket = kvp.Value;
                if (bucket == null || (status != quest.QuestStatus && !quest.CurrentStatusTransitions.Contains(status)))
                {
                    continue;
                }

                foreach (var root in bucket)
                {
                    if (
                        salvage
                        && root?.TryCast<ConditionSalvage>() is { } directSalvage
                        && directSalvage.ContainsZone(zoneId)
                        && quest.ProgressCheckers.TryGetValue(root, out var direct)
                        && direct?.TryCast<SalvageConditionChecker>() is { } directChecker
                    )
                    {
                        if (directChecker.TestTarget())
                        {
                            SignalConditionCompleted(player, quest, status, directSalvage);
                        }
                        return;
                    }

                    var cc = root?.TryCast<ConditionCounterCreator>();
                    if (cc?.Conditions == null || CounterCreatorCompletionPatch.IsCounterCreatorComplete(quest, cc))
                    {
                        continue;
                    }

                    ConditionSalvage? salvageCond = null;
                    ConditionLeaveItemAtLocation? leaveCond = null;
                    SalvageConditionChecker? salvageCpc = null;
                    ConditionProgressChecker? leaveCpc = null;
                    var ccCpc = quest.ProgressCheckers.TryGetValue(cc, out var cpc) ? cpc : null;

                    foreach (var child in cc.Conditions)
                    {
                        var zoneChild = child?.TryCast<ConditionZone>();
                        if (child == null || zoneChild == null || !zoneChild.ContainsZone(zoneId))
                        {
                            continue;
                        }

                        if (!quest.ProgressCheckers.TryGetValue(child, out var checker))
                        {
                            continue;
                        }

                        if (salvage && child.TryCast<ConditionSalvage>() is { } salvageCondition)
                        {
                            salvageCond = salvageCondition;
                            salvageCpc = checker?.TryCast<SalvageConditionChecker>();
                        }
                        else if (
                            !salvage
                            && placed != null
                            && child.id == placed.id
                            && child.TryCast<ConditionLeaveItemAtLocation>() is { } location
                        )
                        {
                            leaveCond = location;
                            leaveCpc = checker;
                        }
                    }

                    if (salvageCond == null && leaveCond == null)
                    {
                        continue;
                    }

                    var ccCounter = quest.ConditionCountersManager?.GetCounter(cc.id);
                    var state = NestedQuestZonesCounterState.GetOrCreate(quest, cc);

                    if (ccCpc != null && !ccCpc.HasGetter())
                    {
                        var target = cc.value;
                        if (target <= 0)
                        {
                            target = 1;
                        }

                        ccCpc.SetCurrentValueGetter(
                            (Func<ConditionProgressChecker, double>)(_ => state.SalvageDone && state.LeaveDone ? target : 0.0)
                        );
                    }

                    if (salvageCond != null && salvageCpc != null)
                    {
                        if (state.SalvageDone)
                        {
                            return;
                        }

                        var needed = salvageCond.value;
                        var salvageDone = salvageCpc.TestTarget();

                        if (salvageDone)
                        {
                            state.SalvageDone = true;
                            salvageCpc._currentValue = new Il2CppSystem.Nullable<double>(needed);
                            SignalConditionCompleted(player, quest, status, salvageCond);
                        }

                        if (TryCompleteCounterCreator(cc, ccCounter, state, ccCpc))
                        {
                            SignalConditionCompleted(player, quest, status, cc);
                        }

                        return;
                    }

                    if (leaveCond != null && leaveCpc != null)
                    {
                        var leaveDone = leaveCpc.IsCompleted() || leaveCpc.Test(leaveCond.value);

                        if (leaveDone)
                        {
                            state.LeaveDone = true;
                            leaveCpc._currentValue = new Il2CppSystem.Nullable<double>(leaveCond.value);
                            SignalConditionCompleted(player, quest, status, leaveCond);
                        }
                        var completed = TryCompleteCounterCreator(cc, ccCounter, state, ccCpc);
                        if (completed)
                        {
                            SignalConditionCompleted(player, quest, status, cc);
                        }
                        return;
                    }
                }
            }
        }
    }

    private static void SignalConditionCompleted(Player? player, Quest quest, EQuestStatus status, Condition condition)
    {
        var controller = player?.QuestController;
        if (controller == null)
        {
            return;
        }

        controller.OnConditionValueChanged(quest, status, condition, true);
    }

    private static bool TryCompleteCounterCreator(
        ConditionCounterCreator cc,
        TaskConditionCounter? ccCounter,
        NestedQuestZonesCounterState.State state,
        ConditionProgressChecker? ccCpc
    )
    {
        if (!state.SalvageDone || !state.LeaveDone)
        {
            return false;
        }

        if (ccCpc == null)
        {
            return false;
        }

        var target = cc.value;
        if (target <= 0)
        {
            target = 1;
        }

        if (ccCounter != null && ccCounter.Value < target)
        {
            ccCounter.Value = (int)target;
        }

        return ccCpc.Test(target);
    }
}
