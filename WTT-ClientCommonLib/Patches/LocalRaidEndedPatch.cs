using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

internal class LocalRaidEndedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EftClientBackendSession), nameof(EftClientBackendSession.LocalRaidEnded));
    }

    [PatchPostfix]
    public static void Postfix()
    {
        var world = Singleton<GameWorld>.Instance;
        var player = world?.MainPlayer;
        var questController = player?.QuestController;
        var questBook = questController?.Quests;

        if (questBook == null)
        {
            NestedQuestZonesCounterState.ClearAll();
            return;
        }

        foreach (var quest in questBook)
        {
            NestedQuestZonesCounterState.ResetForQuest(quest);
        }
    }
}
