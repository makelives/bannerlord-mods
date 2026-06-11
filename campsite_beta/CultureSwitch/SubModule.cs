using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace CampsiteCulture;

public class SubModule : MBSubModuleBase
{
    protected override void OnGameStart(Game game, IGameStarter gameStarter)
    {
        if (game.GameType is Campaign && gameStarter is CampaignGameStarter campaignStarter)
        {
            campaignStarter.AddBehavior(new CultureSwitchBehaviour());
        }
    }
}

public class CultureSwitchBehaviour : CampaignBehaviorBase
{
    private int _tickCount;
    private bool _firstDayDone;

    public override void RegisterEvents()
    {
        CampaignEvents.TickEvent.AddNonSerializedListener(this, new System.Action<float>(OnTick));
        CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, new System.Action(OnDailyTick));
    }

    private void OnTick(float dt)
    {
        _tickCount++;
        if (_tickCount < 120) return;
        if (Campaign.Current == null) return;

        SwitchPlayerCulture();
        ForceLiuminForAllSettlements();

        // 第一天立即混入一次流民兵
        if (!_firstDayDone)
        {
            MixLiuminTroops(0.8f);
            _firstDayDone = true;
        }
    }

    private void OnDailyTick()
    {
        MixLiuminTroops(0.5f);
    }

    private static void MixLiuminTroops(float probability)
    {
        var troops = new List<CharacterObject>();
        foreach (var id in new[] {
            "liumin_t1_refugee", "liumin_t2_militia" })
        {
            var t = MBObjectManager.Instance.GetObject<CharacterObject>(id);
            if (t != null) troops.Add(t);
        }
        if (troops.Count == 0) return;

        foreach (var party in MobileParty.AllBanditParties)
        {
            if (party?.MemberRoster == null) continue;
            if (party.MemberRoster.TotalManCount == 0) continue;

            if (MBRandom.RandomFloat > probability) continue;

            var troop = troops[MBRandom.RandomInt(troops.Count)];
            party.MemberRoster.AddToCounts(troop, MBRandom.RandomInt(3, 7));
        }
    }

    private void SwitchPlayerCulture()
    {
        var liumin = MBObjectManager.Instance.GetObject<CultureObject>("liumin");
        if (liumin == null) return;

        if (Clan.PlayerClan != null && Clan.PlayerClan.Culture != liumin)
        {
            Clan.PlayerClan.Culture = liumin;
        }
    }

    private static void ForceLiuminForAllSettlements()
    {
        // 通过反射设置 ForcePlayerCulture=true, AutoAllocateVillageType=true
        // 使城堡和村庄也强制使用玩家文化（流民）
        var mainType = System.Type.GetType(
            "BannerlordPlayerSettlement.Main, PlayerSettlement");
        if (mainType == null) return;
        var settingsProp = mainType.GetProperty("Settings",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (settingsProp == null) return;
        var settings = settingsProp.GetValue(null);
        if (settings == null) return;

        var forceProp = settings.GetType().GetProperty("ForcePlayerCulture");
        if (forceProp != null)
            forceProp.SetValue(settings, true);

        var autoProp = settings.GetType().GetProperty("AutoAllocateVillageType");
        if (autoProp != null)
            autoProp.SetValue(settings, true);
    }

    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("_firstDayDone", ref _firstDayDone);
    }
}
