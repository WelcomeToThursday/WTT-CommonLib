using System;
using EFT.Quests;
using Il2CppInterop.Runtime.Injection;

namespace WTTClientCommonLib.Components;

public class SalvageConditionChecker : ConditionProgressChecker
{
    private bool _done;
    private readonly double _target;

    public SalvageConditionChecker(IntPtr pointer)
        : base(pointer) { }

    public SalvageConditionChecker(ConditionSalvage condition)
        : base(ClassInjector.DerivedConstructorPointer<SalvageConditionChecker>())
    {
        ClassInjector.DerivedConstructorBody(this);
        ClassInjector.InvokeBaseConstructor(this, condition);
        _target = condition.value;

        SetCurrentValueGetter(
            (Func<ConditionProgressChecker, double>)(
                checker => checker.TryCast<SalvageConditionChecker>() is { _done: true } salvage ? salvage._target : 0.0
            )
        );
    }

    internal bool TestTarget()
    {
        var result = base.Test(_target);

        if (result)
        {
            _done = true;
        }

        return result;
    }
}

public class LeaveItemAtLocationChecker : ConditionProgressChecker
{
    public LeaveItemAtLocationChecker(IntPtr pointer)
        : base(pointer) { }

    public LeaveItemAtLocationChecker(ConditionLeaveItemAtLocation condition)
        : base(ClassInjector.DerivedConstructorPointer<LeaveItemAtLocationChecker>())
    {
        ClassInjector.DerivedConstructorBody(this);
        ClassInjector.InvokeBaseConstructor(this, condition);
    }
}
