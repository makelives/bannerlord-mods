using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.SaveSystem;

namespace ZhaoAn;

/// <summary>
/// 招安 Mod 行为：战斗结束后从俘虏中检测强盗并招募
/// </summary>
public class ZhaoAnBehavior : CampaignBehaviorBase
{
    public override void RegisterEvents()
    {
        CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(this, OnPlayerBattleEnd);
    }

    public override void SyncData(IDataStore dataStore)
    {
        CompanionCreator.SaveUsedNames();
        CompanionCreator.SyncData(dataStore);
    }

    private static void OnPlayerBattleEnd(MapEvent mapEvent)
    {
        // 检查玩家是否获胜
        if (!mapEvent.HasWinner || mapEvent.WinningSide != mapEvent.PlayerSide)
            return;

        // 从玩家俘虏中检测强盗
        TroopRoster prisoners = MobileParty.MainParty.PrisonRoster;
        if (prisoners.TotalManCount <= 0)
            return;

        CompanionCreator.TryRecruitFromPrisoners(prisoners);
    }
}
