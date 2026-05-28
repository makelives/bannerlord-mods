using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace RebelArmy;

public class RebelArmyAiBehavior : CampaignBehaviorBase
{
    private const float SearchRadius = 25f;
    private const float EngageRadius = 15f;
    private const float FleeRadius = 10f;

    public override void RegisterEvents()
    {
        CampaignEvents.HourlyTickPartyEvent.AddNonSerializedListener(this, OnHourlyTickParty);
    }

    public override void SyncData(IDataStore dataStore)
    {
        // 派系和定居点映射由 RebelPartySpawner 持久化
    }

    private void OnHourlyTickParty(MobileParty party)
    {
        if (party.StringId == null || !party.StringId.StartsWith("rebel_army_"))
            return;

        // 已在战斗中或攻城，不干预
        if (party.MapEvent != null)
            return;

        // 查找目标阵营和家乡
        if (!RebelPartySpawner.PartyTargetFactions.TryGetValue(party.StringId, out IFaction targetFaction))
            return;

        if (!RebelPartySpawner.PartyHomeSettlements.TryGetValue(party.StringId, out Settlement homeSettlement))
            return;

        Vec2 partyPos = party.GetPosition2D;
        float rebelStrength = party.Party.EstimatedStrength;

        // 收集附近目标阵营部队（非战斗中）
        var nearbyEnemies = new List<(MobileParty party, float strength, float distance)>();

        foreach (MobileParty other in MobileParty.All)
        {
            if (other == party)
                continue;
            if (other.MapFaction != targetFaction)
                continue;
            if (other.MapEvent != null)
                continue;
            if (!other.IsActive || other.IsDisbanding)
                continue;

            float dist = partyPos.Distance(other.GetPosition2D);
            if (dist > SearchRadius)
                continue;

            nearbyEnemies.Add((other, other.Party.EstimatedStrength, dist));
        }

        if (nearbyEnemies.Count == 0)
            return;

        // 优先攻击：范围内有比自己弱 15% 以上的敌人
        var weakTargets = nearbyEnemies
            .Where(e => e.strength < rebelStrength * 0.85f && e.distance < EngageRadius)
            .OrderBy(e => e.distance)
            .ToList();

        if (weakTargets.Count > 0)
        {
            party.SetMoveEngageParty(weakTargets[0].party, MobileParty.NavigationType.Default);
            return;
        }

        // 其次是逃离：近距离有比自己强 15% 以上的敌人
        var strongEnemies = nearbyEnemies
            .Where(e => e.strength > rebelStrength * 1.15f && e.distance < FleeRadius)
            .OrderByDescending(e => e.strength)
            .ToList();

        if (strongEnemies.Count > 0)
        {
            // 向远离最强敌人的方向撤退
            Vec2 enemyPos = strongEnemies[0].party.GetPosition2D;
            Vec2 awayDir = partyPos - enemyPos;
            float len = awayDir.Length;
            if (len > 0.01f)
            {
                awayDir = awayDir * (1f / len);
                CampaignVec2 fleePoint = new(partyPos + awayDir * 20f, true);
                party.SetMoveGoToPoint(fleePoint, MobileParty.NavigationType.Default);
            }
        }
    }
}
