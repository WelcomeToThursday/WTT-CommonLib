using System;
using EFT.Utilities;

namespace WTTClientCommonLib.Helpers;

public static class ResourceHelper
{
    public static void AddEntry(string key, object value)
    {
        if (value is not Il2CppSystem.Object nativeValue)
        {
            throw new ArgumentException("Resource cache entries must be IL2CPP objects.", nameof(value));
        }

        if (!ResourcesCache._storage.ContainsKey(key))
        {
            ResourcesCache._storage.Add(key, nativeValue);
            LogHelper.LogDebug($"[WTT-ClientCommonLib] Registered {key}.");
        }
        else
        {
            LogHelper.LogDebug($"[WTT-ClientCommonLib] Duplicate key ignored: {key}");
        }
    }
}
