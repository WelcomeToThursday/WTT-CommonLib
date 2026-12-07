using EFT.UI;
using SPTushonka.Reflection.Commands;
using WTTClientCommonLib.Configuration;
using WTTClientCommonLib.Helpers;

namespace WTTClientCommonLib.CommandProcessor;

public class CommandProcessor(PlayerWorldStats playerWorldStats, SpawnCommands spawnCommands)
{
    private static PlayerWorldStats _playerWorldStats = null!;
    private static SpawnCommands _spawnCommands = null!;

    public void RegisterCommandProcessor()
    {
        ConsoleCommandRegistry.RegisterCommandGroup(typeof(CommonCommands));
        if (UniversalConfigManager.DeveloperMode.Value)
        {
            _playerWorldStats = playerWorldStats;
            _spawnCommands = spawnCommands;
            ConsoleCommandRegistry.RegisterCommandGroup(typeof(DeveloperCommands));
        }
    }

    private static class CommonCommands
    {
        [ConsoleCommand("clear")]
        public static void Clear() => MonoBehaviourSingleton<PreloaderUI>.Instance.Console.Clear();
    }

    private static class DeveloperCommands
    {
        [ConsoleCommand("GetPlayerWorldStats")]
        public static void GetPlayerWorldStats() => _playerWorldStats.GetPlayerWorldStats();

        [ConsoleCommand("EnterEditMode")]
        public static void EnterEditMode() => _spawnCommands.StartEditMode();

        [ConsoleCommand("ExitEditMode")]
        public static void ExitEditMode() => _spawnCommands.ExitEditMode();

        [ConsoleCommand("ExportSpawnedObjectInfo")]
        public static void ExportSpawnedObjectInfo() => _spawnCommands.ExportSpawnedObjectsLocations();

        [ConsoleCommand("SpawnObject", description: "Spawn a static object from a bundle and prefab name")]
        public static void SpawnObject(string bundleName, string prefabName) => _spawnCommands.SpawnObject(bundleName, prefabName);
    }
}
