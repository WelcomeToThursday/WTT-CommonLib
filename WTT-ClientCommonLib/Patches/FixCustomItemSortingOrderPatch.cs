using System.Reflection;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace WTTClientCommonLib.Patches;

public class FixCustomItemSortingOrderPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSorter), nameof(ItemSorter.IndexOf));
    }

    [PatchPostfix]
    public static void Postfix(Il2CppSystem.Type t, ref int __result)
    {
        if (__result >= 0)
        {
            return;
        }

        for (var type = t?.BaseType; type != null; type = type.BaseType)
        {
            var index = ItemSorter._itemSuccessors.IndexOf(type);
            if (index >= 0)
            {
                __result = index;
                return;
            }
        }
    }
}
