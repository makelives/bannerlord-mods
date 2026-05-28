using System.Collections.Generic;
using TaleWorlds.Core;

namespace ZhaoAn;

/// <summary>
/// 水浒108将名字管理（含绰号），支持持久化追踪已用名字
/// </summary>
public class WaterMarginNames
{
    // 天罡星 36 将（5-6级兵种使用），格式：名字, 绰号
    private static readonly (string name, string title)[] TiangangPool = {
        ("宋江", "及时雨"), ("卢俊义", "玉麒麟"), ("吴用", "智多星"), ("公孙胜", "入云龙"),
        ("关胜", "大刀"), ("林冲", "豹子头"), ("秦明", "霹雳火"), ("呼延灼", "双鞭"),
        ("花荣", "小李广"), ("柴进", "小旋风"), ("李应", "扑天雕"), ("朱仝", "美髯公"),
        ("鲁智深", "花和尚"), ("武松", "行者"), ("董平", "双枪将"), ("张清", "没羽箭"),
        ("杨志", "青面兽"), ("徐宁", "金枪手"), ("索超", "急先锋"), ("戴宗", "神行太保"),
        ("刘唐", "赤发鬼"), ("李逵", "黑旋风"), ("史进", "九纹龙"), ("穆弘", "没遮拦"),
        ("雷横", "插翅虎"), ("李俊", "混江龙"), ("阮小二", "立地太岁"), ("张横", "船火儿"),
        ("阮小五", "短命二郎"), ("张顺", "浪里白条"), ("阮小七", "活阎罗"), ("杨雄", "病关索"),
        ("石秀", "拼命三郎"), ("解珍", "两头蛇"), ("解宝", "双尾蝎"), ("燕青", "浪子")
    };

    // 地煞星 72 将（1-4级兵种使用），格式：名字, 绰号
    private static readonly (string name, string title)[] DishanamesPool = {
        ("朱武", "神机军师"), ("黄信", "镇三山"), ("孙立", "病尉迟"), ("宣赞", "丑郡马"),
        ("郝思文", "井木犴"), ("韩滔", "百胜将"), ("彭玘", "天目将"), ("单廷圭", "圣水将军"),
        ("魏定国", "神火将军"), ("萧让", "圣手书生"), ("裴宣", "铁面孔目"), ("欧鹏", "摩云金翅"),
        ("邓飞", "火眼狻猊"), ("燕顺", "锦毛虎"), ("杨林", "锦豹子"), ("凌振", "轰天雷"),
        ("蒋敬", "神算子"), ("吕方", "小温侯"), ("郭盛", "赛仁贵"), ("安道全", "神医"),
        ("皇甫端", "紫髯伯"), ("王英", "矮脚虎"), ("扈三娘", "一丈青"), ("鲍旭", "丧门神"),
        ("樊瑞", "混世魔王"), ("孔明", "毛头星"), ("孔亮", "独火星"), ("项充", "八臂哪吒"),
        ("李衮", "飞天大圣"), ("金大坚", "玉臂匠"), ("马麟", "铁笛仙"), ("童威", "出洞蛟"),
        ("童猛", "翻江蜃"), ("孟康", "玉幡竿"), ("侯健", "通臂猿"), ("陈达", "跳涧虎"),
        ("杨春", "白花蛇"), ("郑天寿", "白面郎君"), ("陶宗旺", "九尾龟"), ("宋清", "铁扇子"),
        ("乐和", "铁叫子"), ("龚旺", "花项虎"), ("丁得孙", "中箭虎"), ("穆春", "小遮拦"),
        ("曹正", "操刀鬼"), ("宋万", "云里金刚"), ("杜迁", "摸着天"), ("薛永", "病大虫"),
        ("施恩", "金眼彪"), ("李忠", "打虎将"), ("周通", "小霸王"), ("汤隆", "金钱豹子"),
        ("杜兴", "鬼脸儿"), ("邹渊", "出林龙"), ("邹润", "独角龙"), ("朱贵", "旱地忽律"),
        ("朱富", "笑面虎"), ("蔡福", "铁臂膊"), ("蔡庆", "一枝花"), ("李立", "催命判官"),
        ("李云", "青眼虎"), ("焦挺", "没面目"), ("石勇", "石将军"), ("孙新", "小尉迟"),
        ("顾大嫂", "母大虫"), ("张青", "菜园子"), ("孙二娘", "母夜叉"), ("王定六", "活闪婆"),
        ("郁保四", "险道神"), ("白胜", "白日鼠"), ("时迁", "鼓上蚤"), ("段景住", "金毛犬")
    };

    // 已用名字追踪
    private readonly HashSet<string> _usedTiangang = new();
    private readonly HashSet<string> _usedDishanames = new();

    /// <summary>
    /// 根据兵种等级获取随机水浒名字（含绰号），避免重复。格式: "绰号 姓名"
    /// </summary>
    public string GetRandomName(int tier)
    {
        if (tier >= 5)
            return GetRandomFromPool(TiangangPool, _usedTiangang);
        else
            return GetRandomFromPool(DishanamesPool, _usedDishanames);
    }

    private static string GetRandomFromPool((string name, string title)[] pool, HashSet<string> used)
    {
        // 找到所有未使用的条目
        var available = new List<int>();
        for (int i = 0; i < pool.Length; i++)
        {
            if (!used.Contains(pool[i].name))
                available.Add(i);
        }

        // 全部用完则重置
        if (available.Count == 0)
        {
            used.Clear();
            for (int i = 0; i < pool.Length; i++)
                available.Add(i);
        }

        int index = available[MBRandom.RandomInt(available.Count)];
        var (name, title) = pool[index];
        used.Add(name);
        return title + " " + name;
    }

    /// <summary>
    /// 持久化已用名字列表
    /// </summary>
    public (List<string> tiangang, List<string> disha) GetUsedNames()
    {
        return (new List<string>(_usedTiangang), new List<string>(_usedDishanames));
    }

    /// <summary>
    /// 从存档恢复已用名字列表
    /// </summary>
    public void RestoreUsedNames(List<string> tiangang, List<string> disha)
    {
        _usedTiangang.Clear();
        _usedDishanames.Clear();
        foreach (var n in tiangang) _usedTiangang.Add(n);
        foreach (var n in disha) _usedDishanames.Add(n);
    }
}
