using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using Diz.Jobs;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Injection;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;
using WTTClientCommonLib.Components;
using WTTClientCommonLib.Helpers;
using WTTClientCommonLib.Models;
using static SalvageItemTrigger;

namespace WTTClientCommonLib.Services;

internal class QuestZones
{
    private static readonly HashSet<string> _usedGroupPositions = [];
    private static readonly List<SalvageReward> _salvageRewards = [];

    private static string PosKey(ZoneTransform p) => $"{p.X}|{p.Y}|{p.Z}";

    public static void RegisterInteropTypes()
    {
        ClassInjector.RegisterTypeInIl2Cpp<ConditionSalvage>();
        ClassInjector.RegisterTypeInIl2Cpp<SalvageConditionChecker>();
        ClassInjector.RegisterTypeInIl2Cpp<LeaveItemAtLocationChecker>();
        ClassInjector.RegisterTypeInIl2Cpp<SalvageItemTrigger>();
    }

    public static List<CustomQuestZone> GetZones()
    {
        var request = Helpers.Utils.Get<List<CustomQuestZone>>("/wttcommonlib/zones/get");
        if (request == null || request.Count == 0)
        {
            LogHelper.LogDebug("[QuestZones.GetZones] No zones data loaded.");
            return [];
        }

        foreach (var zone in request)
        {
            if (zone.Position != null)
            {
                zone.Position.W ??= "0";
                zone.Rotation.W ??= "0";
                zone.Scale.W ??= "0";
            }
            else
            {
                if (zone.GroupPosition != null)
                {
                    foreach (var randomZone in zone.GroupPosition)
                    {
                        randomZone.Position.W ??= "0";
                        randomZone.Rotation.W ??= "0";
                        randomZone.Scale.W ??= "0";
                    }
                }
            }
        }
#if DEBUG
        var location = Singleton<GameWorld>.Instance?.MainPlayer?.Location;
        var loadedZoneCount = request.Count(zone => string.Equals(zone.ZoneLocation, location, StringComparison.OrdinalIgnoreCase));
        LogHelper.LogDebug($"Loaded {loadedZoneCount} custom quest zones for '{location}'.");
#endif
        return request;
    }

    private static void ZoneCreateItem(CustomQuestZone customQuestZone)
    {
        var newZone = new GameObject(customQuestZone.ZoneId);
        newZone.SetActive(false);

        var boxCollider = newZone.AddComponent<BoxCollider>();
        boxCollider.isTrigger = true;

        var position = new Vector3(
            float.Parse(customQuestZone.Position.X),
            float.Parse(customQuestZone.Position.Y),
            float.Parse(customQuestZone.Position.Z)
        );
        var scale = new Vector3(
            float.Parse(customQuestZone.Scale.X),
            float.Parse(customQuestZone.Scale.Y),
            float.Parse(customQuestZone.Scale.Z)
        );
        var rotation = new Quaternion(
            float.Parse(customQuestZone.Rotation.X),
            float.Parse(customQuestZone.Rotation.Y),
            float.Parse(customQuestZone.Rotation.Z),
            float.Parse(customQuestZone.Rotation.W)
        );

        newZone.transform.position = position;
        newZone.transform.localScale = scale;
        newZone.transform.rotation = rotation;

        var trigger = newZone.AddComponent<PlaceItemTrigger>();
        if (customQuestZone.TimeRestriction != null)
        {
            ZoneTimeRestrictionTracker.Set(trigger, customQuestZone.TimeRestriction);
        }
        trigger.SetId(customQuestZone.ZoneId);
        trigger._triggerId = customQuestZone.ZoneId;

        newZone.layer = LayerMask.NameToLayer("Triggers");
        newZone.SetActive(true);
    }

    private static void ZoneCreateVisit(CustomQuestZone customQuestZone)
    {
        var newZone = new GameObject(customQuestZone.ZoneId);
        newZone.SetActive(false);

        var boxCollider = newZone.AddComponent<BoxCollider>();
        boxCollider.isTrigger = true;

        var position = new Vector3(
            float.Parse(customQuestZone.Position.X),
            float.Parse(customQuestZone.Position.Y),
            float.Parse(customQuestZone.Position.Z)
        );
        var scale = new Vector3(
            float.Parse(customQuestZone.Scale.X),
            float.Parse(customQuestZone.Scale.Y),
            float.Parse(customQuestZone.Scale.Z)
        );
        var rotation = new Quaternion(
            float.Parse(customQuestZone.Rotation.X),
            float.Parse(customQuestZone.Rotation.Y),
            float.Parse(customQuestZone.Rotation.Z),
            float.Parse(customQuestZone.Rotation.W)
        );

        newZone.transform.position = position;
        newZone.transform.localScale = scale;
        newZone.transform.rotation = rotation;

        var trigger = newZone.AddComponent<ExperienceTrigger>();
        if (customQuestZone.TimeRestriction != null)
        {
            ZoneTimeRestrictionTracker.Set(trigger, customQuestZone.TimeRestriction);
        }
        trigger.SetId(customQuestZone.ZoneId);

        newZone.layer = LayerMask.NameToLayer("Triggers");
        newZone.SetActive(true);
    }

    private static void ZoneCreateBotKillZone(CustomQuestZone customQuestZone)
    {
        var newZone = new GameObject(customQuestZone.ZoneId);
        newZone.SetActive(false);

        var boxCollider = newZone.AddComponent<BoxCollider>();
        boxCollider.isTrigger = true;

        var position = new Vector3(
            float.Parse(customQuestZone.Position.X),
            float.Parse(customQuestZone.Position.Y),
            float.Parse(customQuestZone.Position.Z)
        );
        var scale = new Vector3(
            float.Parse(customQuestZone.Scale.X),
            float.Parse(customQuestZone.Scale.Y),
            float.Parse(customQuestZone.Scale.Z)
        );
        var rotation = new Quaternion(
            float.Parse(customQuestZone.Rotation.X),
            float.Parse(customQuestZone.Rotation.Y),
            float.Parse(customQuestZone.Rotation.Z),
            float.Parse(customQuestZone.Rotation.W)
        );

        newZone.transform.position = position;
        newZone.transform.localScale = scale;
        newZone.transform.rotation = rotation;

        var trigger = newZone.AddComponent<TriggerWithId>();
        if (customQuestZone.TimeRestriction != null)
        {
            ZoneTimeRestrictionTracker.Set(trigger, customQuestZone.TimeRestriction);
        }
        trigger.SetId(customQuestZone.ZoneId);

        newZone.layer = LayerMask.NameToLayer("Triggers");
        newZone.SetActive(true);
    }

    private static void ZoneCreateSalvage(CustomQuestZone customQuestZone)
    {
        var salvage = customQuestZone.Salvage;
        if (salvage == null)
        {
            LogHelper.LogWarn($"Salvage zone '{customQuestZone.ZoneId}' missing Salvage config");
            return;
        }

        var newZone = new GameObject(customQuestZone.ZoneId);
        newZone.SetActive(false);

        var boxCollider = newZone.AddComponent<BoxCollider>();
        boxCollider.isTrigger = true;

        var position = new Vector3(
            float.Parse(customQuestZone.Position.X),
            float.Parse(customQuestZone.Position.Y),
            float.Parse(customQuestZone.Position.Z)
        );

        var scale = new Vector3(
            float.Parse(customQuestZone.Scale.X),
            float.Parse(customQuestZone.Scale.Y),
            float.Parse(customQuestZone.Scale.Z)
        );

        var rotation = new Quaternion(
            float.Parse(customQuestZone.Rotation.X),
            float.Parse(customQuestZone.Rotation.Y),
            float.Parse(customQuestZone.Rotation.Z),
            float.Parse(customQuestZone.Rotation.W)
        );

        newZone.transform.position = position;
        newZone.transform.localScale = scale;
        newZone.transform.rotation = rotation;

        var trigger = newZone.AddComponent<SalvageItemTrigger>();
        if (customQuestZone.TimeRestriction != null)
        {
            ZoneTimeRestrictionTracker.Set(trigger, customQuestZone.TimeRestriction);
        }
        trigger.SetId(customQuestZone.ZoneId);

        var rewards =
            salvage.Rewards?.Select(r => new SalvageItemTrigger.SalvageReward
            {
                ItemTpl = r.ItemTpl,
                Count = r.Count,
                ToQuestInventory = r.ToQuestInventory,
            }) ?? Array.Empty<SalvageItemTrigger.SalvageReward>();

        _salvageRewards.AddRange(rewards);

        trigger.Configure(salvage.RequiredItemTpl, salvage.SalvageTime, rewards, salvage.ConsumeRequiredItem);

        newZone.layer = LayerMask.NameToLayer("Triggers");
        newZone.SetActive(true);
    }

    private static void ZoneCreateFlareZone(CustomQuestZone customQuestZone)
    {
        if (!Enum.TryParse<FlareEventType>(customQuestZone.FlareType, out var flareType))
        {
            LogHelper.LogWarn($"Flare zone '{customQuestZone.ZoneId}' has an invalid flare type '{customQuestZone.FlareType}'.");
            return;
        }

        var newZone = new GameObject(customQuestZone.ZoneId);
        newZone.SetActive(false);

        var boxCollider = newZone.AddComponent<BoxCollider>();
        boxCollider.isTrigger = true;

        var position = new Vector3(
            float.Parse(customQuestZone.Position.X),
            float.Parse(customQuestZone.Position.Y),
            float.Parse(customQuestZone.Position.Z)
        );
        var scale = new Vector3(
            float.Parse(customQuestZone.Scale.X),
            float.Parse(customQuestZone.Scale.Y),
            float.Parse(customQuestZone.Scale.Z)
        );
        var rotation = new Quaternion(
            float.Parse(customQuestZone.Rotation.X),
            float.Parse(customQuestZone.Rotation.Y),
            float.Parse(customQuestZone.Rotation.Z),
            float.Parse(customQuestZone.Rotation.W)
        );

        newZone.transform.position = position;
        newZone.transform.localScale = scale;
        newZone.transform.rotation = rotation;

        var flareTrigger = newZone.AddComponent<TriggerWithId>();
        if (customQuestZone.TimeRestriction != null)
        {
            ZoneTimeRestrictionTracker.Set(flareTrigger, customQuestZone.TimeRestriction);
        }
        flareTrigger.SetId(customQuestZone.ZoneId);

        newZone.AddComponent<MoveObjectsToAdditionalPhysSceneMarker>();

        var triggerHandler = newZone.AddComponent<PhysicsTriggerHandler>();
        triggerHandler.trigger = boxCollider;

        var flareDetector = newZone.AddComponent<FlareShootDetectorZone>();
        flareDetector.zoneID = customQuestZone.ZoneId;
        flareDetector.flareTypeForHandle = flareType;
        var triggerHandlers = flareDetector._triggerHandlers ?? new Il2CppSystem.Collections.Generic.List<PhysicsTriggerHandler>();
        triggerHandlers.Add(triggerHandler);
        flareDetector._triggerHandlers = triggerHandlers;

        newZone.layer = LayerMask.NameToLayer("Triggers");
        newZone.SetActive(true);
    }

    public static void CreateZones(List<CustomQuestZone> zones)
    {
        _usedGroupPositions.Clear();
        _salvageRewards.Clear();
        ZoneTimeRestrictionTracker.Clear();

        foreach (var zone in zones)
        {
            ApplyGroupPositionIfAny(zone);

            var type = zone.ZoneType.ToLowerInvariant();
            if (type == "placeitem")
            {
                ZoneCreateItem(zone);
            }

            if (type == "visit")
            {
                ZoneCreateVisit(zone);
            }

            if (type == "flarezone")
            {
                ZoneCreateFlareZone(zone);
            }

            if (type == "botkillzone")
            {
                ZoneCreateBotKillZone(zone);
            }

            if (type == "salvage")
            {
                ZoneCreateSalvage(zone);
            }
        }

        _ = PreloadSalvageRewards();
    }

    private static async Task PreloadSalvageRewards()
    {
        var poolManager = Singleton<ObjectsFactory>.Instance;
        if (poolManager == null)
        {
            return;
        }

        var itemFactory = Singleton<ItemFactory>.Instance;
        if (itemFactory == null)
        {
            return;
        }

        var keys = new Il2CppSystem.Collections.Generic.List<ResourceKey>();

        foreach (var reward in _salvageRewards)
        {
            if (!itemFactory.ItemTemplates.TryGetValue(reward.ItemTpl, out var template))
            {
                continue;
            }

            if (template.Prefab != null)
            {
                keys.Add(template.Prefab);
            }

            if (template.UsePrefab != null)
            {
                keys.Add(template.UsePrefab);
            }
        }

        if (keys.Count == 0)
        {
            return;
        }

        await poolManager
            .LoadBundlesAndCreatePools(
                ObjectsFactory.PoolsCategory.Raid,
                ObjectsFactory.AssemblyType.Local,
                keys,
                JobYieldPriority.Immediate,
                null,
                Il2CppSystem.Threading.CancellationToken.None
            )
            .AsManaged();
    }

    private static void ApplyGroupPositionIfAny(CustomQuestZone zone)
    {
        if (zone.GroupPosition == null || zone.GroupPosition.Count == 0)
        {
            return;
        }

        var candidates = new List<int>();
        for (var i = 0; i < zone.GroupPosition.Count; i++)
        {
            var pos = zone.GroupPosition[i];
            var key = PosKey(pos.Position);
            if (!_usedGroupPositions.Contains(key))
            {
                candidates.Add(i);
            }
        }

        int index;

        if (candidates.Count > 0)
        {
            index = UnityEngine.Random.Range(0, candidates.Count);
            index = candidates[index];
        }
        else
        {
            LogHelper.LogWarn($"All GroupPosition positions for {zone.ZoneId} are already used; allowing reuse.");
            index = UnityEngine.Random.Range(0, zone.GroupPosition.Count);
        }

        var selectedPose = zone.GroupPosition[index];

        zone.Position = selectedPose.Position;
        zone.Rotation = selectedPose.Rotation;
        zone.Scale = selectedPose.Scale;

        var usedKey = PosKey(selectedPose.Position);
        _usedGroupPositions.Add(usedKey);

#if DEBUG
        LogHelper.LogDebug(
            $"GroupPosition[{index}] selected for {zone.ZoneId} "
                + $"pos=({selectedPose.Position.X},{selectedPose.Position.Y},{selectedPose.Position.Z})"
        );
#endif
    }
}
