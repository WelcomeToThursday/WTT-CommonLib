using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Components;

namespace WTTClientCommonLib.Patches;

internal class Salvage_InteractionsChangedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GamePlayerOwner), nameof(GamePlayerOwner.InteractionsChangedHandler));
    }

    [PatchPrefix]
    private static bool Prefix(GamePlayerOwner __instance)
    {
        var player = __instance.Player;
        if (player == null)
        {
            return true;
        }

        if (
            player.InteractableObject != null
            || player.PlaceItemZone != null
            || player.BtrInteractionSide != null
            || player.TripwireInteractionTrigger != null
            || player.EventObjectInteractive != null
            || player.ExfiltrationPoint != null
        )
        {
            return true;
        }

        var salvage = SalvageZoneTracker.Get(player);
        if (salvage == null)
        {
            return true;
        }

        var actions = GetActionsPatch.GetSalvageActions(__instance, salvage);
        ClientTransitController transit;
        if (actions == null && TransitController.Exist(out transit))
        {
            actions = transit._availableInteractionState;
        }

        if (actions != null)
        {
            actions.InitSelected();
        }

        __instance.AvailableInteractionState.Value = actions;
        return false;
    }
}
