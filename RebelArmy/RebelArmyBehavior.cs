using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.SaveSystem;

namespace RebelArmy;

public class RebelArmyBehavior : CampaignBehaviorBase
{
    // 持久化：每座城市的当前生成概率
    [SaveableField(1)]
    private Dictionary<string, float> _rebelSpawnChances = new();

    public override void RegisterEvents()
    {
        CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, OnDailyTickSettlement);
    }

    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("_rebelSpawnChances", ref _rebelSpawnChances);
    }

    private void OnDailyTickSettlement(Settlement settlement)
    {
        if (!settlement.IsTown)
            return;

        Town town = settlement.Town;
        if (town == null)
            return;

        float loyalty = town.Loyalty;
        if (loyalty >= 24f)
            return;

        string settlementId = settlement.StringId;

        if (!_rebelSpawnChances.TryGetValue(settlementId, out float chance))
            chance = 0.5f;

        if (MBRandom.RandomFloat < chance)
        {
            RebelPartySpawner.SpawnRebelParty(settlement, loyalty);
            _rebelSpawnChances[settlementId] = 0.5f;
        }
        else
        {
            _rebelSpawnChances[settlementId] = MathF.Min(chance + 0.05f, 1.0f);
        }
    }
}
