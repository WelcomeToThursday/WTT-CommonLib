using System;
using System.Collections.Generic;
using EFT;
using EFT.Interactive;
using WTTClientCommonLib.Components;

public class SalvageItemTrigger : TriggerWithId
{
    [Serializable]
    public class SalvageReward
    {
        public string ItemTpl;
        public int Count;
        public bool ToQuestInventory;
    }

    private string _requiredItemTpl = string.Empty;

    private float _salvageTime = 10f;

    private List<SalvageReward> _rewards = [];

    private bool _consumeRequiredItem = true;

    public SalvageItemTrigger(IntPtr pointer)
        : base(pointer) { }

    public string RequiredItemTpl => _requiredItemTpl;
    public float SalvageTime => _salvageTime;
    public IReadOnlyList<SalvageReward> Rewards => _rewards;
    public bool ConsumeRequiredItem => _consumeRequiredItem;

    public override void TriggerEnter(Player player)
    {
        player.AddTriggerZone(this);
        SalvageZoneTracker.Set(player, this);
        player.SearchForInteractions();
    }

    public override void TriggerExit(Player player)
    {
        player.RemoveTriggerZone(this);
        SalvageZoneTracker.Clear(player, this);
        player.SearchForInteractions();
    }

    public void Configure(string requiredTpl, float time, IEnumerable<SalvageReward> rewards, bool consumeRequiredItem = true)
    {
        _requiredItemTpl = requiredTpl;
        _salvageTime = time;
        _rewards = new List<SalvageReward>(rewards);
        _consumeRequiredItem = consumeRequiredItem;
    }
}
