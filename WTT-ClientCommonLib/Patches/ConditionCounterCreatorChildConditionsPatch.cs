using EFT.Quests;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

internal static class CounterCreatorChildConditionsPatch
{
    public static void AddZoneChildren(ConditionCounterCreator counter)
    {
        var nested = counter.Conditions;
        if (nested == null || nested.Count == 0)
        {
            return;
        }

        var childList = counter.ChildConditions;
        if (childList == null)
        {
            return;
        }

        foreach (var cond in nested)
        {
            if (cond == null)
            {
                continue;
            }

            if (cond.TryCast<ConditionSalvage>() == null && cond.TryCast<ConditionLeaveItemAtLocation>() == null)
            {
                continue;
            }

            if (!childList.Contains(cond))
            {
                childList.Add(cond);
            }
        }
    }
}
