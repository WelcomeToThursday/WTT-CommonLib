using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Comfort.Common;
using EFT;
using Il2CppInterop.Runtime.Injection;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using WTTClientCommonLib.CommandProcessor;
using WTTClientCommonLib.Components;
using WTTClientCommonLib.Configuration;
using WTTClientCommonLib.Helpers;
using WTTClientCommonLib.Models;
using WTTClientCommonLib.Services;

namespace WTTClientCommonLib;

[BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("com.sptushonka.core")]
[BepInDependency("com.sptushonka.custom")]
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class WTTClientCommonLib : BasePlugin
{
    public static Player Player;
    public AssetLoader AssetLoader;
    private PlayerWorldStats _playerWorldStats;
    private SpawnSystemUpdater _updater;
    public SpawnCommands SpawnCommands;

    private static object _fikaHelper;
    private static Assembly _fikaAssembly;
    private static Type _fikaHelperType;
    private static MethodInfo _sendFikaPacketMethod;

    public static bool FikaInstalled { get; private set; }
    public static WTTClientCommonLib Instance { get; private set; }

    public override void Load()
    {
        try
        {
            Instance = this;
            LogHelper.SetLogger(Log);

            FikaInstalled = IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.core");

            if (FikaInstalled)
            {
                LogHelper.LogInfo("Fika detected - loading Fika support");
                LoadFikaModule();
            }

            AssetLoader = new AssetLoader(Log);
            SpawnCommands = new SpawnCommands(Log, AssetLoader);
            _playerWorldStats = new PlayerWorldStats(Log);

            UniversalConfigManager.Initialize(Config);
            ZoneConfigManager.Initialize(Config);
            StaticSpawnSystemConfigManager.Initialize(Config);

            RadioSettings.Init(Config);

            ClassInjector.RegisterTypeInIl2Cpp<AudioClipCache>();
            ClassInjector.RegisterTypeInIl2Cpp<CharacterAudioHandler>();
            ClassInjector.RegisterTypeInIl2Cpp<HideoutRadioStateTracker>();
            ClassInjector.RegisterTypeInIl2Cpp<RevertClipComponent>();
            QuestZones.RegisterInteropTypes();

            _updater = AddComponent<SpawnSystemUpdater>();

            var resourceLoader = new ResourceLoader(Log, AssetLoader);
            resourceLoader.LoadAllResourcesFromServer();

            var extendedRecipeLoader = new ExtendedRecipeLoader();
            extendedRecipeLoader.FetchExtendedRecipesFromServer();

            var customParentLoader = new CustomItemParentLoader();
            customParentLoader.FetchCustomParentsFromServer();

            var patchManager = new PatchManager(this, true);
            patchManager.EnablePatches();
        }
        catch (Exception e)
        {
            Log.LogError($"Failed to initialize WTT-ClientCommonLib: {e}");
        }
    }

    internal void RunCoroutine(IEnumerator routine)
    {
        _updater.StartCoroutine(routine.WrapToIl2Cpp());
    }

    private void LoadFikaModule()
    {
        try
        {
            var pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            var fikaAssemblyPath = Path.Combine(pluginDir, "WTT-ClientCommonLibFika.dll");

            if (!File.Exists(fikaAssemblyPath))
            {
                LogHelper.LogError($"Fika module not found at: {fikaAssemblyPath}");
                FikaInstalled = false;
                return;
            }

            _fikaAssembly = Assembly.LoadFrom(fikaAssemblyPath);
            _fikaHelperType = _fikaAssembly.GetType("WTTClientCommonLib.Fika.Helpers.StaticSpawnFikaHelpers");

            if (_fikaHelperType != null)
            {
                _fikaHelper = Activator.CreateInstance(_fikaHelperType);
                var subscribeMethod = _fikaHelperType.GetMethod("SubscribeToFikaEvents");
                subscribeMethod?.Invoke(_fikaHelper, null);

                _sendFikaPacketMethod = _fikaHelperType.GetMethod("SendFikaSpawnPacket", BindingFlags.Public | BindingFlags.Static);
            }
            else
            {
                LogHelper.LogError("Could not find StaticSpawnFikaHelpers type in Fika assembly");
                FikaInstalled = false;
            }
        }
        catch (Exception ex)
        {
            LogHelper.LogError($"Failed to load Fika module: {ex}");
            FikaInstalled = false;
        }
    }

    public static void SendFikaPacket(CustomSpawnConfig config, Quaternion rotation)
    {
        if (!FikaInstalled || _sendFikaPacketMethod == null)
        {
            return;
        }

        try
        {
            _sendFikaPacketMethod.Invoke(null, new object[] { config, rotation });
        }
        catch (Exception ex)
        {
            LogHelper.LogError($"Failed to send Fika packet: {ex}");
        }
    }

    internal async void StartClient()
    {
        try
        {
            new CommandProcessor.CommandProcessor(_playerWorldStats, SpawnCommands).RegisterCommandProcessor();
        }
        catch (Exception e)
        {
            Log.LogError($"Failed to register CommonLib console commands: {e}");
        }

        try
        {
            var customParentLoader = CustomItemParentLoader.Instance;
            if (customParentLoader != null)
            {
                await customParentLoader.RegisterCustomParents();
            }
        }
        catch (Exception e)
        {
            Log.LogError($"Failed to register CommonLib item parents: {e}");
        }
    }

    internal static void UpdateLocalPlayer()
    {
        Player = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance?.MainPlayer : null;
    }
}
