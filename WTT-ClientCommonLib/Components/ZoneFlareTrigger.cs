using System;
using EFT.Interactive;
using UnityEngine;

namespace WTTClientCommonLib.Components;

public class ZoneFlareTrigger : TriggerWithId
{
    public int Experience;

    public ZoneFlareTrigger(IntPtr pointer)
        : base(pointer) { }

    public override void Awake()
    {
        gameObject.layer = LayerMask.NameToLayer("Triggers");
    }
}
