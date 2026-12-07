using System.Reflection;
using EFT.Quests;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

public class CreateConditionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ConditionProgressCheckersFactory), nameof(ConditionProgressCheckersFactory.Create));
    }

    [PatchPrefix]
    public static bool Prefix(Condition condition, ref ConditionProgressChecker __result)
    {
        if (condition?.TryCast<ConditionSalvage>() is { } salvage)
        {
            __result = new SalvageConditionChecker(salvage);
            return false;
        }

        return true;
    }
}
