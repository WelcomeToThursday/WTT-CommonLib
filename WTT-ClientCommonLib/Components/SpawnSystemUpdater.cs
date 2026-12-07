using System;
using UnityEngine;
using WTTClientCommonLib.Helpers;

namespace WTTClientCommonLib.Components;

public class SpawnSystemUpdater(IntPtr pointer) : MonoBehaviour(pointer)
{
    private void Start()
    {
        WTTClientCommonLib.Instance.StartClient();
    }

    private void Update()
    {
        try
        {
            WTTClientCommonLib.UpdateLocalPlayer();
            WTTClientCommonLib.Instance.SpawnCommands.UpdateEditMode();
        }
        catch (Exception ex)
        {
            LogHelper.LogError($"Updater failed: {ex}");
        }
    }
}
