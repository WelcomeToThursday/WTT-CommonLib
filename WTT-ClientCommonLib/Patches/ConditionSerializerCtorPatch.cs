using System.Reflection;
using EFT.Quests;
using HarmonyLib;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

internal class ConditionSerializerCtorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return typeof(ConditionSerializer).GetConstructor([])!;
    }

    [PatchPostfix]
    public static void Postfix(ConditionSerializer __instance)
    {
        var salvageType = Il2CppType.Of<ConditionSalvage>();
        if (!__instance._types.Contains(salvageType))
        {
            __instance._types.Add(salvageType);
        }
    }
}

internal class ConditionSerializerDeserializePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(ConditionSerializer), nameof(ConditionSerializer.Deserialize));
    }

    [PatchPostfix]
    public static void Postfix(Condition __result)
    {
        if (__result?.TryCast<ConditionCounterCreator>() is { } counter)
        {
            CounterCreatorChildConditionsPatch.AddZoneChildren(counter);
        }

        if (
            __result?.TryCast<ConditionSalvage>() is { } salvage
            && salvage.zoneIds is not { Length: > 0 }
            && salvage.zoneId.Value is { Length: > 0 } zoneId
        )
        {
            salvage.zoneIds = new[] { zoneId };
        }
    }
}
