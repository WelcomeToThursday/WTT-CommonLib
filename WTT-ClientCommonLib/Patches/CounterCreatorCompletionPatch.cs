using System.Reflection;
using EFT.Quests;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

internal class CounterCreatorCompletionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(Quest), nameof(Quest.CalculateConditionProgress));
    }

    [PatchPostfix]
    public static void Postfix(
        Quest __instance,
        Condition condition,
        ref Il2CppSystem.ValueTuple<float, float> __result
    )
    {
        if (__instance == null || condition == null)
        {
            return;
        }

        if (condition.TryCast<ConditionSalvage>() != null || condition.TryCast<ConditionLeaveItemAtLocation>() != null)
        {
            var parent = FindParentCounterCreator(__instance, condition);
            if (parent != null && IsCounterCreatorComplete(__instance, parent))
            {
                __result = new Il2CppSystem.ValueTuple<float, float>(__result.Item2, __result.Item2);
            }
        }
    }

    internal static bool IsCounterCreatorComplete(Quest quest, ConditionCounterCreator cc)
    {
        if (quest == null || cc == null)
        {
            return false;
        }

        if (quest.CompletedConditions?.Contains(cc) == true)
        {
            return true;
        }

        var target = cc.value;
        if (target <= 0)
        {
            target = 1;
        }

        var counter = quest.ConditionCountersManager?.GetCounter(cc.id);
        if (counter != null && counter.Value >= target)
        {
            return true;
        }

        if (
            quest.ProgressCheckers != null
            && quest.ProgressCheckers.TryGetValue(cc, out var ccCpc)
            && ccCpc != null
            && ccCpc.CurrentValue >= target
        )
        {
            return true;
        }

        return false;
    }

    private static ConditionCounterCreator? FindParentCounterCreator(Quest quest, Condition child)
    {
        if (quest == null || child == null || child.ParentId is not { HasValue: true } parent)
        {
            return null;
        }

        var parentId = parent.Value;

        if (quest.Conditions == null)
        {
            return null;
        }

        foreach (var kvp in quest.Conditions)
        {
            var conditions = kvp.Value;
            if (conditions == null)
            {
                continue;
            }

            foreach (var cond in conditions)
            {
                if (cond?.TryCast<ConditionCounterCreator>() is { } cc && cc.id == parentId)
                {
                    return cc;
                }
            }
        }

        return null;
    }
}
