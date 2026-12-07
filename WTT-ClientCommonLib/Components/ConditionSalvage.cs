using System;
using EFT.Quests;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes.Fields;

namespace WTTClientCommonLib.Components;

public class ConditionSalvage : ConditionZone
{
    // Il2CppInterop initializes these wrappers when the native constructor runs.
    public Il2CppValueField<float> plantTime = null!;
    public Il2CppStringField zoneId = null!;

    public ConditionSalvage(IntPtr pointer)
        : base(pointer) { }

    public ConditionSalvage()
        : base(ClassInjector.DerivedConstructorPointer<ConditionSalvage>())
    {
        ClassInjector.DerivedConstructorBody(this);
        ClassInjector.InvokeBaseConstructor(this);
    }

    public override string FormattedDescription
    {
        get
        {
            var firstZoneId = zoneIds is { Length: > 0 } ? zoneIds[0] : zoneId.Value;
            return string.Format(GenerateFormattedDescription(), firstZoneId, plantTime.Value);
        }
    }
}
