using System.Collections.Generic;
using EFT.Quests;
using WTTClientCommonLib.Patches;

namespace WTTClientCommonLib.Helpers;

internal static class ZoneConditionLookup
{
    public static IEnumerable<ConditionProgressChecker> GetCheckers(QuestBook quests, string zoneId, bool nestedOnly = false)
    {
        foreach (var quest in quests)
        {
            if (
                quest == null
                || quest.QuestStatus is not (EQuestStatus.Started or EQuestStatus.AvailableForFinish)
                || quest.Conditions == null
                || quest.ProgressCheckers == null
            )
            {
                continue;
            }

            foreach (var conditions in quest.Conditions)
            {
                if (
                    conditions.Value == null
                    || (conditions.Key != quest.QuestStatus && !quest.CurrentStatusTransitions.Contains(conditions.Key))
                )
                {
                    continue;
                }

                foreach (var root in conditions.Value)
                {
                    if (!nestedOnly && GetChecker(quest, root, zoneId) is { } direct)
                    {
                        yield return direct;
                    }

                    var counter = root?.TryCast<ConditionCounterCreator>();
                    if (counter?.Conditions == null || CounterCreatorCompletionPatch.IsCounterCreatorComplete(quest, counter))
                    {
                        continue;
                    }

                    foreach (var child in counter.Conditions)
                    {
                        if (GetChecker(quest, child, zoneId) is { } nested)
                        {
                            yield return nested;
                        }
                    }
                }
            }
        }
    }

    private static ConditionProgressChecker? GetChecker(Quest quest, Condition? condition, string zoneId)
    {
        var zone = condition?.TryCast<ConditionZone>();
        if (condition == null || zone == null || !zone.ContainsZone(zoneId))
        {
            return null;
        }

        return quest.ProgressCheckers.TryGetValue(condition, out var checker) && checker != null && checker.CurrentValue < condition.value
            ? checker
            : null;
    }
}
