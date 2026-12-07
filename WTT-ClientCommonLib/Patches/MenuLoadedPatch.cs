using System.Reflection;
using EFT;
using EFT.Expansions;
using EFT.SeasonalRewards;
using EFT.UI;
using EFT.UI.Matchmaker;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using WTTClientCommonLib.Services;

namespace WTTClientCommonLib.Patches;

public class MenuLoadedPatch : ModulePatch
{
    private static bool _menuShown = false;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(MenuScreen),
            nameof(MenuScreen.Show),
            [
                typeof(MatchmakerPlayersController),
                typeof(ExpansionsPlayerInfo),
                typeof(GameModeDescriptor),
                typeof(Profile),
                typeof(SeasonalRewardController),
            ]
        );
    }

    [PatchPostfix]
    private static void PatchPostfix()
    {
        if (!_menuShown)
        {
            ExtendedRecipeLoader.Instance.LoadExtendedRecipeResults();

            _menuShown = true;
        }
    }
}
