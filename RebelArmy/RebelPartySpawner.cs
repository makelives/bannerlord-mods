using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace RebelArmy;

public static class RebelPartySpawner
{
    // 每个城市最多同时存在的起义军数量
    private const int MaxRebelPartiesPerTown = 3;
    // 生成距离城市的最小半径（避免卡在城市模型里）
    private const float MinSpawnDistance = 6f;
    // 生成距离城市的最大半径
    private const float MaxSpawnDistance = 10f;

    public static void SpawnRebelParty(Settlement settlement, float loyalty)
    {
        // 检查该城市已有的起义军数量
        int existingCount = CountRebelPartiesNearSettlement(settlement);
        if (existingCount >= MaxRebelPartiesPerTown)
            return;

        // Step 1: 计算总等级 X：loyalty=24 → 300, loyalty=0 → 900
        float x = 500f + (24f - loyalty) / 24f * 500f;

        // 获取城市归属阵营的文化兵种数据
        CultureObject? ownerCulture = GetSettlementOwnerCulture(settlement);
        if (ownerCulture == null)
            return;

        CultureTroopData? troopData = GetCultureTroopData(ownerCulture);
        if (troopData == null || troopData.IsEmpty)
            return;

        // 起义军派系（复用逃兵属性，改名）
        Clan? banditClan = GetRebelClan();
        if (banditClan == null)
            return;

        // Step 2-3: 生成兵种数量数组并组建部队
        TroopRoster roster = BuildTroopRoster(x, troopData);
        if (roster.TotalManCount == 0)
            return;

        // 在城市周围随机位置生成
        Vec2 pos = settlement.GetPosition2D;
        float angle = MBRandom.RandomFloat * 2f * MathF.PI;
        float distance = MinSpawnDistance + MBRandom.RandomFloat * (MaxSpawnDistance - MinSpawnDistance);
        Vec2 spawnPos = new(pos.X + MathF.Cos(angle) * distance, pos.Y + MathF.Sin(angle) * distance);
        CampaignVec2 spawnPosition = new(spawnPos, true);

        // 使用静态工厂方法创建强盗部队（带 Looter 行为组件）
        string partyId = "rebel_army_" + settlement.StringId + "_" + MBRandom.RandomInt(int.MaxValue).ToString("X8");
        MobileParty rebelParty = BanditPartyComponent.CreateLooterParty(
            partyId, banditClan, settlement, false, null, spawnPosition);

        if (rebelParty == null)
            return;

        // 设置部队名称：城市名 + 起义军
        string partyName = settlement.Name.ToString() + "起义军";
        rebelParty.Party.SetCustomName(new TextObject(partyName));

        // 替换默认兵种为自定义部队
        rebelParty.MemberRoster.Clear();
        rebelParty.MemberRoster.Add(roster);

        // 记录目标阵营和家乡城市，供 AI 行为使用
        PartyTargetFactions[partyId] = settlement.MapFaction;
        PartyHomeSettlements[partyId] = settlement;
    }

    private static TroopRoster BuildTroopRoster(float x, CultureTroopData data)
    {
        TroopRoster roster = TroopRoster.CreateDummyTroopRoster();

        // Step 2a: 解 5e + 6f = x/2，生成 (e, f)
        float highHalf = x / 2f;
        var validHighPairs = new List<(int e, int f)>();
        int maxF = (int)(highHalf / 6);
        for (int fi = 0; fi <= maxF; fi++)
        {
            int remainder = (int)(highHalf - 6 * fi);
            if (remainder % 5 == 0)
            {
                int ei = remainder / 5;
                if (ei >= 0)
                    validHighPairs.Add((ei, fi));
            }
        }

        int e = 0, f = 0;
        if (validHighPairs.Count > 0)
        {
            var pair = validHighPairs[MBRandom.RandomInt(validHighPairs.Count)];
            e = pair.e;
            f = pair.f;
        }

        // Step 2b: 解 a + 2b + 3c + 4d = x/2，随机顺序依次分配
        float lowHalf = x / 2f;
        int a = 0, b = 0, c = 0, d = 0;
        int[] tierWeights = { 4, 3, 2 };
        // 随机打乱 d,c,b 的分配顺序，避免总是某阶占大头
        for (int i = tierWeights.Length - 1; i > 0; i--)
        {
            int j = MBRandom.RandomInt(i + 1);
            (tierWeights[i], tierWeights[j]) = (tierWeights[j], tierWeights[i]);
        }

        int remaining = (int)lowHalf;
        for (int i = 0; i < tierWeights.Length; i++)
        {
            int weight = tierWeights[i];
            int maxCount = remaining / weight;
            int count = maxCount > 0 ? MBRandom.RandomInt(maxCount + 1) : 0;
            remaining -= weight * count;

            if (weight == 4) d = count;
            else if (weight == 3) c = count;
            else if (weight == 2) b = count;
        }
        a = remaining; // 最后剩余的给 a

        // Step 3: 按数量填充各阶级兵种
        // tier 1-5: 平民树；tier 6: 贵族树
        AddTroopsToRoster(roster, data.CommonerByTier, 1, a);
        AddTroopsToRoster(roster, data.CommonerByTier, 2, b);
        AddTroopsToRoster(roster, data.CommonerByTier, 3, c);
        AddTroopsToRoster(roster, data.CommonerByTier, 4, d);
        AddTroopsToRoster(roster, data.CommonerByTier, 5, e);
        AddTroopsToRoster(roster, data.NobleByTier, 6, f);

        return roster;
    }

    private static void AddTroopsToRoster(TroopRoster roster,
        Dictionary<int, List<CharacterObject>> troopsByTier, int tier, int count)
    {
        if (count <= 0)
            return;

        if (!troopsByTier.TryGetValue(tier, out var list) || list.Count == 0)
        {
            // 该阶级无兵种，降级到下一阶
            if (troopsByTier.TryGetValue(tier - 1, out var lowerList) && lowerList.Count > 0)
            {
                for (int i = 0; i < count; i++)
                    roster.AddToCounts(lowerList[MBRandom.RandomInt(lowerList.Count)], 1);
            }
            return;
        }

        for (int i = 0; i < count; i++)
            roster.AddToCounts(list[MBRandom.RandomInt(list.Count)], 1);
    }

    private static int CountRebelPartiesNearSettlement(Settlement settlement)
    {
        int count = 0;
        Vec2 townPos = settlement.GetPosition2D;
        float checkRadius = MaxSpawnDistance * 2f;
        string prefix = "rebel_army_" + settlement.StringId;

        foreach (MobileParty party in MobileParty.AllBanditParties)
        {
            if (party.StringId != null && party.StringId.StartsWith(prefix))
            {
                float dist = townPos.Distance(party.GetPosition2D);
                if (dist < checkRadius)
                    count++;
            }
        }

        return count;
    }

    // 起义军 partyId → 攻击目标阵营
    public static Dictionary<string, IFaction> PartyTargetFactions = new();
    // 起义军 partyId → 家乡城市
    public static Dictionary<string, Settlement> PartyHomeSettlements = new();

    private static Clan? _rebelClan;

    private static Clan? GetRebelClan()
    {
        if (_rebelClan != null)
            return _rebelClan;

        // 找逃兵派系，复用其属性，只改名字为"起义军"
        foreach (Clan clan in Clan.All)
        {
            if (clan.StringId != null && clan.StringId.ToLower().Contains("deserter"))
            {
                clan.ChangeClanName(new TextObject("起义军"), new TextObject("起义军"));
                _rebelClan = clan;
                return clan;
            }
        }
        // 降级：用任意强盗派系
        var banditClans = Clan.All.Where(c => c.IsBanditFaction).ToList();
        if (banditClans.Count > 0)
        {
            var clan = banditClans[MBRandom.RandomInt(banditClans.Count)];
            clan.ChangeClanName(new TextObject("起义军"), new TextObject("起义军"));
            _rebelClan = clan;
            return clan;
        }
        return null;
    }

    private static CultureObject? GetSettlementOwnerCulture(Settlement settlement)
    {
        Clan? ownerClan = settlement.OwnerClan;
        if (ownerClan != null && ownerClan.Culture != null)
            return ownerClan.Culture;

        // 降级：使用城市自身的文化
        return settlement.Culture;
    }

    /// <summary>
    /// 文化兵种数据：按阶级分组的平民树和贵族树
    /// </summary>
    private class CultureTroopData
    {
        // tier → 该阶级的平民兵种列表
        public Dictionary<int, List<CharacterObject>> CommonerByTier = new();
        // tier → 该阶级的贵族兵种列表
        public Dictionary<int, List<CharacterObject>> NobleByTier = new();
        public bool IsEmpty => CommonerByTier.Count == 0 && NobleByTier.Count == 0;
    }

    private static CultureTroopData? GetCultureTroopData(CultureObject culture)
    {
        // 第一轮：收集符合基本条件的候选兵种
        var candidates = new List<CharacterObject>();
        foreach (CharacterObject character in CharacterObject.All)
        {
            if (character.Culture == culture && !character.IsHero && !character.IsPlayerCharacter
                && character.Occupation == Occupation.Soldier
                && !character.IsTemplate)
            {
                candidates.Add(character);
            }
        }

        if (candidates.Count == 0)
            return null;

        // 构建兵种树 ID 集合 + 反向升级映射
        var treeIds = new HashSet<string>();
        var upgradedFrom = new Dictionary<string, List<CharacterObject>>();

        foreach (var c in candidates)
        {
            if (c.UpgradeTargets != null && c.UpgradeTargets.Length > 0)
            {
                treeIds.Add(c.StringId);
                foreach (var target in c.UpgradeTargets)
                {
                    treeIds.Add(target.StringId);
                    if (!upgradedFrom.ContainsKey(target.StringId))
                        upgradedFrom[target.StringId] = new List<CharacterObject>();
                    upgradedFrom[target.StringId].Add(c);
                }
            }
        }

        // 只保留兵种树中的兵种
        var treeTroops = candidates.Where(c => treeIds.Contains(c.StringId)).ToList();

        // 分类平民/贵族：能追溯到 1 阶即为平民，否则贵族
        bool IsCommoner(CharacterObject troop)
        {
            var visited = new HashSet<string>();
            var queue = new Queue<CharacterObject>();
            queue.Enqueue(troop);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (!visited.Add(current.StringId))
                    continue;

                if (current.Tier == 1)
                    return true;

                if (upgradedFrom.TryGetValue(current.StringId, out var parents))
                {
                    foreach (var parent in parents)
                        queue.Enqueue(parent);
                }
            }
            return false;
        }

        var data = new CultureTroopData();

        foreach (var troop in treeTroops)
        {
            int tier = troop.Tier;
            if (tier < 1 || tier > 6)
                continue;

            if (tier <= 5 && IsCommoner(troop))
            {
                if (!data.CommonerByTier.ContainsKey(tier))
                    data.CommonerByTier[tier] = new List<CharacterObject>();
                data.CommonerByTier[tier].Add(troop);
            }
            else if (tier == 6 || !IsCommoner(troop))
            {
                // tier 6 必然是贵族，tier 1-5 非平民的也归入贵族（如贵族新兵）
                if (!data.NobleByTier.ContainsKey(tier))
                    data.NobleByTier[tier] = new List<CharacterObject>();
                data.NobleByTier[tier].Add(troop);
            }
        }

        return data;
    }
}
