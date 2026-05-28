using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace TurbulentDays;

/// <summary>
/// 乱世已至 — 新游戏开始时，所有城市忠诚度设为10，每个王国随机一个城市被叛军占领
/// </summary>
public class TurbulentDaysBehavior : CampaignBehaviorBase
{
    public override void RegisterEvents()
    {
        CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, OnNewGameCreated);
    }

    public override void SyncData(IDataStore dataStore)
    {
    }

    private void OnNewGameCreated(CampaignGameStarter starter)
    {
        // 第一步：所有城市忠诚度设为 10
        foreach (Settlement settlement in Settlement.All)
        {
            if (!settlement.IsTown || settlement.Town == null)
                continue;
            settlement.Town.Loyalty = 10f;
        }

        // 第二步：每个王国随机一个城市被叛军占领
        var rebellionsBehavior = Campaign.Current
            .GetCampaignBehavior<RebellionsCampaignBehavior>();

        foreach (Kingdom kingdom in Kingdom.All)
        {
            var towns = Settlement.All
                .Where(s => s.IsTown && s.MapFaction == kingdom)
                .ToList();

            if (towns.Count == 0)
                continue;

            Settlement targetTown = towns[new System.Random().Next(towns.Count)];

            // 设置叛乱条件并触发叛乱
            targetTown.Town.Loyalty = 0f;
            rebellionsBehavior.StartRebellionEvent(targetTown);
        }
    }
}
