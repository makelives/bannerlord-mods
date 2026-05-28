using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ZhaoAn;

/// <summary>
/// 同伴创建器：从强盗部队中转化兵种为同伴
/// </summary>
public static class CompanionCreator
{
    // 转化的基础几率 = 部队人数 × ChancePerTroop
    private const float ChancePerTroop = 0.01f;

    // 技能选择配置
    private const int NumSkillRounds = 2;
    private const int SkillsPerRound = 3;
    private const int BaseSkillPoints = 30;

    // 所有技能（来自 DefaultSkills）
    private static readonly SkillObject[] AllSkills = {
        DefaultSkills.OneHanded, DefaultSkills.TwoHanded, DefaultSkills.Polearm,
        DefaultSkills.Bow, DefaultSkills.Crossbow, DefaultSkills.Throwing,
        DefaultSkills.Riding, DefaultSkills.Athletics, DefaultSkills.Crafting,
        DefaultSkills.Tactics, DefaultSkills.Scouting, DefaultSkills.Roguery,
        DefaultSkills.Charm, DefaultSkills.Leadership, DefaultSkills.Trade,
        DefaultSkills.Steward, DefaultSkills.Medicine, DefaultSkills.Engineering
    };

    // 可选技能列表（全部）
    private static readonly SkillObject[] SoftSkills = {
        // 活力
        DefaultSkills.OneHanded, DefaultSkills.TwoHanded, DefaultSkills.Polearm,
        // 控制
        DefaultSkills.Bow, DefaultSkills.Crossbow, DefaultSkills.Throwing,
        // 耐力
        DefaultSkills.Riding, DefaultSkills.Athletics,
        // 狡诈
        DefaultSkills.Scouting, DefaultSkills.Tactics, DefaultSkills.Roguery,
        // 社交
        DefaultSkills.Charm, DefaultSkills.Leadership, DefaultSkills.Trade,
        // 智力
        DefaultSkills.Steward, DefaultSkills.Medicine, DefaultSkills.Engineering
    };

    // 技能中文名
    private static readonly Dictionary<string, string> SkillDisplayNames = new()
    {
        {"OneHanded", "单手"}, {"TwoHanded", "双手"}, {"Polearm", "长杆"},
        {"Bow", "弓"}, {"Crossbow", "弩"}, {"Throwing", "投掷"},
        {"Riding", "骑术"}, {"Athletics", "跑动"},
        {"Scouting", "侦察"}, {"Tactics", "战术"}, {"Roguery", "流氓习气"},
        {"Charm", "魅力"}, {"Leadership", "统御"}, {"Trade", "交易"},
        {"Steward", "管理"}, {"Medicine", "医术"}, {"Engineering", "工程学"}
    };

    // 水浒名字管理器
    private static WaterMarginNames? _nameManager;
    private static List<string> _usedTiangang = new();
    private static List<string> _usedDishanames = new();

    public static WaterMarginNames NameManager
    {
        get
        {
            _nameManager ??= new WaterMarginNames();
            return _nameManager;
        }
    }

    /// <summary>
    /// 从玩家俘虏中检测强盗并招募
    /// </summary>
    public static bool TryRecruitFromPrisoners(TroopRoster prisoners)
    {
        // 统计强盗俘虏
        var banditPrisoners = new List<(CharacterObject troop, int count)>();
        int totalBandits = 0;

        foreach (var element in prisoners.ToFlattenedRoster())
        {
            if (element.IsKilled || element.IsWounded)
                continue;
            CharacterObject co = element.Troop;
            if (co.IsHero || co.IsPlayerCharacter)
                continue;
            if (co.Occupation != Occupation.Bandit)
                continue;

            int count = prisoners.GetTroopCount(co);
            totalBandits += count;
            banditPrisoners.Add((co, count));
        }

        if (totalBandits <= 0)
            return false;

        // 几率 = 强盗总数 × ChancePerTroop
        float chance = MathF.Min(totalBandits * ChancePerTroop, 1.0f);
        if (MBRandom.RandomFloat >= chance)
            return false;

        // 找到最高等级的强盗
        CharacterObject bestTroop = null;
        int bestTier = -1;
        foreach (var (co, _) in banditPrisoners)
        {
            if (co.Tier > bestTier)
            {
                bestTier = co.Tier;
                bestTroop = co;
            }
        }

        if (bestTroop == null)
            return false;

        // 获取水浒名字
        string heroName = NameManager.GetRandomName(bestTier);

        // 创建英雄
        Hero hero = CreateHeroFromTroop(bestTroop, heroName);
        if (hero == null)
            return false;

        // 从俘虏中移除该兵种（1人）
        prisoners.RemoveTroop(bestTroop, 1, new UniqueTroopDescriptor(), 0);

        // 计算额外技能点
        int leadershipBonus = Hero.MainHero.GetSkillValue(DefaultSkills.Leadership) / 10;
        int excessKills = totalBandits / 10;
        int skillPoints = BaseSkillPoints + leadershipBonus + excessKills * 5;

        // 启动技能选择流程
        StartSkillSelection(hero, skillPoints, 1);

        return true;
    }

    /// <summary>
    /// 从 Mission Agent 数据创建同伴（新入口，由 MissionLogic 调用）
    /// </summary>
    /// <param name="bestTroop">最高等级兵种</param>
    /// <param name="totalBandits">强盗总数</param>
    /// <param name="excessKills">Agent 的额外击杀数</param>
    public static bool TryCreateCompanion(CharacterObject bestTroop, int totalBandits, int excessKills)
    {
        if (totalBandits <= 0)
            return false;

        // 几率 = 强盗总数 × ChancePerTroop
        float chance = MathF.Min(totalBandits * ChancePerTroop, 1.0f);
        if (MBRandom.RandomFloat >= chance)
            return false;

        int bestTier = bestTroop.Tier;

        // 获取水浒名字
        string heroName = NameManager.GetRandomName(bestTier);

        // 创建英雄
        Hero? hero = CreateHeroFromTroop(bestTroop, heroName);
        if (hero == null)
            return false;

        // 计算额外技能点
        int leadershipBonus = Hero.MainHero.GetSkillValue(DefaultSkills.Leadership) / 10;
        int skillPoints = BaseSkillPoints + leadershipBonus + excessKills * 5;

        // 启动技能选择流程
        StartSkillSelection(hero, skillPoints, 1);

        return true;
    }

    private static Hero? CreateHeroFromTroop(CharacterObject troop, string heroName)
    {
        // 找同文化的流浪者模板（通过 CharacterObject.All 筛选）
        CharacterObject? wanderer = CharacterObject.All
            .FirstOrDefault(x => x.Occupation == Occupation.Wanderer
                && !x.IsFemale && x.Culture == troop.Culture);

        if (wanderer == null)
        {
            // 回退：尝试找任何流浪者
            wanderer = CharacterObject.All
                .FirstOrDefault(x => x.Occupation == Occupation.Wanderer && !x.IsFemale);
        }

        if (wanderer == null)
            return null;

        // 创建特殊英雄
        Hero hero = HeroCreator.CreateSpecialHero(wanderer, null, null, null, MBRandom.RandomInt(20, 50));
        if (hero == null)
            return null;

        // 设置水浒名
        TextObject nameObj = new(heroName);
        hero.SetName(nameObj, nameObj);

        // 设置文化
        hero.Culture = troop.Culture;

        // 复制原兵种装备
        hero.BattleEquipment.FillFrom(troop.RandomBattleEquipment);
        hero.CivilianEquipment.FillFrom(troop.RandomCivilianEquipment);

        // 设置初始技能等级（复制兵种技能）
        hero.HeroDeveloper.SetInitialLevel(troop.Level);
        foreach (SkillObject skill in AllSkills)
        {
            int troopSkill = troop.GetSkillValue(skill);
            if (troopSkill > 0)
                hero.HeroDeveloper.ChangeSkillLevel(skill, troopSkill, false);
        }

        // 激活并加入玩家阵营
        hero.ChangeState(Hero.CharacterStates.Active);
        AddCompanionAction.Apply(Clan.PlayerClan, hero);
        AddHeroToPartyAction.Apply(hero, MobileParty.MainParty, true);
        CampaignEventDispatcher.Instance.OnHeroCreated(hero, false);

        return hero;
    }

    private static void StartSkillSelection(Hero hero, int skillPointsPerPick, int currentRound)
    {
        var elements = new List<InquiryElement>();
        foreach (SkillObject skill in SoftSkills)
        {
            string skillId = skill.StringId;
            string displayName = SkillDisplayNames.ContainsKey(skillId) ? SkillDisplayNames[skillId] : skillId;
            elements.Add(new InquiryElement(skill, displayName, null, true,
                "+" + skillPointsPerPick + " " + displayName));
        }

        string title = currentRound == 1 ? "选择技能专精 (1/2)" : "选择技能专精 (2/2)";
        string desc = hero.Name + " 愿接受招安！\n选择 " + SkillsPerRound
            + " 个技能类别，每项 +" + skillPointsPerPick + " 点";

        var msid = new MultiSelectionInquiryData(
            title, desc, elements,
            true, SkillsPerRound, SkillsPerRound,
            "确认", "拒绝",
            (selected) =>
            {
                foreach (var sel in selected)
                {
                    if (sel.Identifier is SkillObject skill)
                        hero.HeroDeveloper.ChangeSkillLevel(skill, skillPointsPerPick, false);
                }

                if (currentRound < NumSkillRounds)
                    StartSkillSelection(hero, skillPointsPerPick, currentRound + 1);
            },
            null,
            "",
            false
        );
        MBInformationManager.ShowMultiSelectionInquiry(msid, true);
    }

    // === 持久化 ===

    public static void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("_usedTiangang", ref _usedTiangang);
        dataStore.SyncData("_usedDishanames", ref _usedDishanames);

        if (dataStore.IsLoading && _nameManager != null)
            _nameManager.RestoreUsedNames(_usedTiangang, _usedDishanames);
    }

    public static void SaveUsedNames()
    {
        if (_nameManager != null)
            (_usedTiangang, _usedDishanames) = _nameManager.GetUsedNames();
    }
}
