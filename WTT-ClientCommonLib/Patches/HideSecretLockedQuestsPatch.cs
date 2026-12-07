using System.Reflection;
using EFT.Quests;
using EFT.UI;
using SPTushonka.Reflection.Patching;

namespace WTTClientCommonLib.Patches;

public class HideSecretLockedQuestsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        typeof(FlatQuestListDisplayView).GetMethod(nameof(FlatQuestListDisplayView.UpdateSingleQuestVisibility))!;

    [PatchPostfix]
    private static void Postfix(QuestListItemView questView) => HideIfSecretAndLocked(questView);

    internal static void HideIfSecretAndLocked(QuestListItemView view)
    {
        var quest = view?.Quest;
        if (quest != null && quest.ServerOnly && quest.QuestStatus == EQuestStatus.Locked)
        {
            view!.gameObject.SetActive(false);
        }
    }
}

internal class HideSecretLockedFlatQuestListPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        typeof(FlatQuestListDisplayView).GetMethod(nameof(FlatQuestListDisplayView.UpdateVisibility))!;

    [PatchPostfix]
    private static void Postfix(FlatQuestListDisplayView __instance)
    {
        foreach (var view in __instance.GetSelectableQuestViews())
        {
            HideSecretLockedQuestsPatch.HideIfSecretAndLocked(view);
        }
    }
}

internal class HideSecretLockedTierQuestListPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        typeof(QuestAccessoryTierGroupView).GetMethod(nameof(QuestAccessoryTierGroupView.SyncQuestsList))!;

    [PatchPostfix]
    private static void Postfix(QuestAccessoryTierGroupView __instance)
    {
        foreach (var view in __instance.GetQuestViews())
        {
            HideSecretLockedQuestsPatch.HideIfSecretAndLocked(view);
        }
    }
}

internal class HideSecretLockedQuestChainListPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        typeof(QuestAccessoryChainGroupView).GetMethod(nameof(QuestAccessoryChainGroupView.SyncChainsList))!;

    [PatchPostfix]
    private static void Postfix(QuestAccessoryChainGroupView __instance)
    {
        foreach (var view in __instance.GetQuestViews())
        {
            HideSecretLockedQuestsPatch.HideIfSecretAndLocked(view);
        }
    }
}
