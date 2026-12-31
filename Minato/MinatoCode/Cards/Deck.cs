using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Minato.MinatoCode.Cards;

// Closed list of concrete models. Stable keys are also used in the balance sheet and in saves.
public static class Deck
{
    public static MinatoCard Get(string key) => key switch
    {
        "S01" => ModelDb.Card<TechniqueS01>(),
        "S02" => ModelDb.Card<TechniqueS02>(),
        "S03" => ModelDb.Card<TechniqueS03>(),
        "S04" => ModelDb.Card<TechniqueS04>(),
        "S05" => ModelDb.Card<TechniqueS05>(),
        "S06" => ModelDb.Card<TechniqueS06>(),
        "C01" => ModelDb.Card<TechniqueC01>(),
        "C02" => ModelDb.Card<TechniqueC02>(),
        "C03" => ModelDb.Card<TechniqueC03>(),
        "C04" => ModelDb.Card<TechniqueC04>(),
        "C05" => ModelDb.Card<TechniqueC05>(),
        "C06" => ModelDb.Card<TechniqueC06>(),
        "C07" => ModelDb.Card<TechniqueC07>(),
        "C08" => ModelDb.Card<TechniqueC08>(),
        "C09" => ModelDb.Card<TechniqueC09>(),
        "C10" => ModelDb.Card<TechniqueC10>(),
        "C11" => ModelDb.Card<TechniqueC11>(),
        "C12" => ModelDb.Card<TechniqueC12>(),
        "C13" => ModelDb.Card<TechniqueC13>(),
        "C14" => ModelDb.Card<TechniqueC14>(),
        "C15" => ModelDb.Card<TechniqueC15>(),
        "C16" => ModelDb.Card<TechniqueC16>(),
        "C17" => ModelDb.Card<TechniqueC17>(),
        "C18" => ModelDb.Card<TechniqueC18>(),
        "C19" => ModelDb.Card<TechniqueC19>(),
        "C20" => ModelDb.Card<TechniqueC20>(),
        "U01" => ModelDb.Card<TechniqueU01>(),
        "U02" => ModelDb.Card<TechniqueU02>(),
        "U03" => ModelDb.Card<TechniqueU03>(),
        "U04" => ModelDb.Card<TechniqueU04>(),
        "U05" => ModelDb.Card<TechniqueU05>(),
        "U06" => ModelDb.Card<TechniqueU06>(),
        "U07" => ModelDb.Card<TechniqueU07>(),
        "U08" => ModelDb.Card<TechniqueU08>(),
        "U09" => ModelDb.Card<TechniqueU09>(),
        "U10" => ModelDb.Card<TechniqueU10>(),
        "U11" => ModelDb.Card<TechniqueU11>(),
        "U12" => ModelDb.Card<TechniqueU12>(),
        "U13" => ModelDb.Card<TechniqueU13>(),
        "U14" => ModelDb.Card<TechniqueU14>(),
        "U15" => ModelDb.Card<TechniqueU15>(),
        "U16" => ModelDb.Card<TechniqueU16>(),
        "U17" => ModelDb.Card<TechniqueU17>(),
        "U18" => ModelDb.Card<TechniqueU18>(),
        "U19" => ModelDb.Card<TechniqueU19>(),
        "U20" => ModelDb.Card<TechniqueU20>(),
        "U21" => ModelDb.Card<TechniqueU21>(),
        "U22" => ModelDb.Card<TechniqueU22>(),
        "U23" => ModelDb.Card<TechniqueU23>(),
        "U24" => ModelDb.Card<TechniqueU24>(),
        "U25" => ModelDb.Card<TechniqueU25>(),
        "U26" => ModelDb.Card<TechniqueU26>(),
        "U27" => ModelDb.Card<TechniqueU27>(),
        "U28" => ModelDb.Card<TechniqueU28>(),
        "U29" => ModelDb.Card<TechniqueU29>(),
        "U30" => ModelDb.Card<TechniqueU30>(),
        "U31" => ModelDb.Card<TechniqueU31>(),
        "U32" => ModelDb.Card<TechniqueU32>(),
        "U33" => ModelDb.Card<TechniqueU33>(),
        "U34" => ModelDb.Card<TechniqueU34>(),
        "U35" => ModelDb.Card<TechniqueU35>(),
        "U36" => ModelDb.Card<TechniqueU36>(),
        "U37" => ModelDb.Card<TechniqueU37>(),
        "R01" => ModelDb.Card<TechniqueR01>(),
        "R02" => ModelDb.Card<TechniqueR02>(),
        "R03" => ModelDb.Card<TechniqueR03>(),
        "R04" => ModelDb.Card<TechniqueR04>(),
        "R05" => ModelDb.Card<TechniqueR05>(),
        "R06" => ModelDb.Card<TechniqueR06>(),
        "R07" => ModelDb.Card<TechniqueR07>(),
        "R08" => ModelDb.Card<TechniqueR08>(),
        "R09" => ModelDb.Card<TechniqueR09>(),
        "R10" => ModelDb.Card<TechniqueR10>(),
        "R11" => ModelDb.Card<TechniqueR11>(),
        "R12" => ModelDb.Card<TechniqueR12>(),
        "R13" => ModelDb.Card<TechniqueR13>(),
        "R14" => ModelDb.Card<TechniqueR14>(),
        "R15" => ModelDb.Card<TechniqueR15>(),
        "R16" => ModelDb.Card<TechniqueR16>(),
        "R17" => ModelDb.Card<TechniqueR17>(),
        "R18" => ModelDb.Card<TechniqueR18>(),
        "R19" => ModelDb.Card<TechniqueR19>(),
        "R20" => ModelDb.Card<TechniqueR20>(),
        "R21" => ModelDb.Card<TechniqueR21>(),
        "R22" => ModelDb.Card<TechniqueR22>(),
        "R23" => ModelDb.Card<TechniqueR23>(),
        "R24" => ModelDb.Card<TechniqueR24>(),
        "R25" => ModelDb.Card<TechniqueR25>(),
        "R26" => ModelDb.Card<TechniqueR26>(),
        "R27" => ModelDb.Card<TechniqueR27>(),
        "M01" => ModelDb.Card<TechniqueM01>(),
        "M02" => ModelDb.Card<TechniqueM02>(),
        "M03" => ModelDb.Card<TechniqueM03>(),
        "M04" => ModelDb.Card<TechniqueM04>(),
        "M05" => ModelDb.Card<TechniqueM05>(),
        "A01" => ModelDb.Card<TechniqueA01>(),
        "A02" => ModelDb.Card<TechniqueA02>(),
        "D01" => ModelDb.Card<TechniqueD01>(),
        "D02" => ModelDb.Card<TechniqueD02>(),
        "D03" => ModelDb.Card<TechniqueD03>(),
        "D04" => ModelDb.Card<TechniqueD04>(),
        "D05" => ModelDb.Card<TechniqueD05>(),
        "D06" => ModelDb.Card<TechniqueD06>(),
        "D07" => ModelDb.Card<TechniqueD07>(),
        "D08" => ModelDb.Card<TechniqueD08>(),
        "D09" => ModelDb.Card<TechniqueD09>(),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown technique")
    };
}

// 打击
public sealed class TechniqueS01() : MinatoCard("S01", 1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy);

// 防御
public sealed class TechniqueS02() : MinatoCard("S02", 1, CardType.Skill, CardRarity.Basic, TargetType.Self);

// 电光火石
public sealed class TechniqueS03() : MinatoCard("S03", 1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy);

// 瞬身之术
public sealed class TechniqueS04() : MinatoCard("S04", 1, CardType.Skill, CardRarity.Basic, TargetType.Self);

// 命运的红线
public sealed class TechniqueS05() : MinatoCard("S05", 0, CardType.Skill, CardRarity.Basic, TargetType.Self);

// 螺旋丸
public sealed class TechniqueS06() : MinatoCard("S06", 1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy), ITranscendenceCard
{
    public CardModel GetTranscendenceTransformedCard() => Deck.Get("A01");
}

// 飞雷神之术·流星
public sealed class TechniqueC01() : MinatoCard("C01", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 一瞬的攻防
public sealed class TechniqueC02() : MinatoCard("C02", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 天翔燕舞光瞬影残零式
public sealed class TechniqueC03() : MinatoCard("C03", 1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies);

// 归燕逐风·挽云归
public sealed class TechniqueC04() : MinatoCard("C04", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 飞雷神互瞬回旋之术
public sealed class TechniqueC05() : MinatoCard("C05", 0, CardType.Skill, CardRarity.Common, TargetType.Self);

// 瞬身前踢
public sealed class TechniqueC06() : MinatoCard("C06", 0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 阴九尾之力
public sealed class TechniqueC07() : MinatoCard("C07", 1, CardType.Skill, CardRarity.Common, TargetType.Self);

// 金翎初展·破长空
public sealed class TechniqueC08() : MinatoCard("C08", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 踏弦而跃
public sealed class TechniqueC09() : MinatoCard("C09", 1, CardType.Skill, CardRarity.Common, TargetType.Self);

// 飞刃连掷
public sealed class TechniqueC10() : MinatoCard("C10", 0, CardType.Skill, CardRarity.Common, TargetType.Self);

// 契约封印
public sealed class TechniqueC11() : MinatoCard("C11", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 飞雷神·导雷
public sealed class TechniqueC12() : MinatoCard("C12", 2, CardType.Skill, CardRarity.Common, TargetType.Self);

// 疾风超级闪光裂空螺旋丸
public sealed class TechniqueC13() : MinatoCard("C13", 2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 起爆符
public sealed class TechniqueC14() : MinatoCard("C14", 2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 破空闪光燕舞·零式
public sealed class TechniqueC15() : MinatoCard("C15", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 飞雷神反击
public sealed class TechniqueC16() : MinatoCard("C16", 1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy);

// 替身术
public sealed class TechniqueC17() : MinatoCard("C17", 1, CardType.Skill, CardRarity.Common, TargetType.Self);

// 掩护撤退
public sealed class TechniqueC18() : MinatoCard("C18", 0, CardType.Skill, CardRarity.Common, TargetType.Self);

// 静候战机
public sealed class TechniqueC19() : MinatoCard("C19", 1, CardType.Skill, CardRarity.Common, TargetType.Self);

// 追踪术式
public sealed class TechniqueC20() : MinatoCard("C20", 1, CardType.Skill, CardRarity.Common, TargetType.Self);

// 查克拉感知
public sealed class TechniqueU01() : MinatoCard("U01", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 飞雷神苦无·瞬
public sealed class TechniqueU02() : MinatoCard("U02", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 飞雷神之术
public sealed class TechniqueU03() : MinatoCard("U03", 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 飞雷神之术·神速
public sealed class TechniqueU04() : MinatoCard("U04", 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 飞雷阵之术
public sealed class TechniqueU05() : MinatoCard("U05", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 丝切染喉·一线寒
public sealed class TechniqueU06() : MinatoCard("U06", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 八卦封印式
public sealed class TechniqueU07() : MinatoCard("U07", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 螺旋光舞瞬影残·零式
public sealed class TechniqueU08() : MinatoCard("U08", 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 坠星缠丝·碎岳惊
public sealed class TechniqueU09() : MinatoCard("U09", 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 悬绡落羽·斩云烟
public sealed class TechniqueU10() : MinatoCard("U10", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 踏影游丝步太虚
public sealed class TechniqueU11() : MinatoCard("U11", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 黄色闪光
public sealed class TechniqueU12() : MinatoCard("U12", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 螺旋天光极锐闪
public sealed class TechniqueU13() : MinatoCard("U13", 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 时空间·螺旋连丸
public sealed class TechniqueU14() : MinatoCard("U14", 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 转移落点
public sealed class TechniqueU15() : MinatoCard("U15", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 天之段
public sealed class TechniqueU16() : MinatoCard("U16", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 飞雷神苦无·连投
public sealed class TechniqueU17() : MinatoCard("U17", 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 回身一闪
public sealed class TechniqueU18() : MinatoCard("U18", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 拔刃
public sealed class TechniqueU19() : MinatoCard("U19", 0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 闪光折返
public sealed class TechniqueU20() : MinatoCard("U20", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies);

// 四象封印
public sealed class TechniqueU21() : MinatoCard("U21", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 时空间结界
public sealed class TechniqueU22() : MinatoCard("U22", 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy);

// 落脚点
public sealed class TechniqueU23() : MinatoCard("U23", 0, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 解开封印
public sealed class TechniqueU24() : MinatoCard("U24", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 战场转移
public sealed class TechniqueU25() : MinatoCard("U25", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 飞雷神术式
public sealed class TechniqueU26() : MinatoCard("U26", 0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy);

// 忍具整备
public sealed class TechniqueU27() : MinatoCard("U27", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 上忍的贺礼
public sealed class TechniqueU28() : MinatoCard("U28", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 螺旋丸的修行
public sealed class TechniqueU29() : MinatoCard("U29", 2, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 先读
public sealed class TechniqueU30() : MinatoCard("U30", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 残光
public sealed class TechniqueU31() : MinatoCard("U31", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 飞刃余势
public sealed class TechniqueU32() : MinatoCard("U32", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 忍者的心得
public sealed class TechniqueU33() : MinatoCard("U33", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 封印中的查克拉
public sealed class TechniqueU34() : MinatoCard("U34", 2, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 水门班
public sealed class TechniqueU35() : MinatoCard("U35", 1, CardType.Power, CardRarity.Uncommon, TargetType.Self);

// 螺旋天光极锐闪·二式
public sealed class TechniqueU36() : MinatoCard("U36", 2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 影分身·换位
public sealed class TechniqueU37() : MinatoCard("U37", 1, CardType.Skill, CardRarity.Uncommon, TargetType.Self);

// 通灵之术
public sealed class TechniqueR01() : MinatoCard("R01", 1, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 千络缚影·破九霄
public sealed class TechniqueR02() : MinatoCard("R02", 2, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 飞雷神·时空疾风闪光连段·零式
public sealed class TechniqueR03() : MinatoCard("R03", 2, CardType.Power, CardRarity.Rare, TargetType.Self);

// 飞雷神·二段
public sealed class TechniqueR04() : MinatoCard("R04", 3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy);

// 九喇嘛连结
public sealed class TechniqueR05() : MinatoCard("R05", 2, CardType.Power, CardRarity.Rare, TargetType.Self);

// 裂空天光斩空闪·零式
public sealed class TechniqueR06() : MinatoCard("R06", 2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies);

// 螺旋天光极锐斩空闪壹式
public sealed class TechniqueR07() : MinatoCard("R07", 3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy);

// 飞雷神·尾兽连丸
public sealed class TechniqueR08() : MinatoCard("R08", 3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy);

// 尾兽玉
public sealed class TechniqueR09() : MinatoCard("R09", 3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies);

// 螺旋闪光超轮舞吼参式
public sealed class TechniqueR10() : MinatoCard("R10", 0, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy);

// 超越雷影
public sealed class TechniqueR11() : MinatoCard("R11", 1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy);

// 四赤阳阵
public sealed class TechniqueR12() : MinatoCard("R12", 2, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 尸鬼封尽
public sealed class TechniqueR13() : MinatoCard("R13", 1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy);

// 影分身之术
public sealed class TechniqueR14() : MinatoCard("R14", 1, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 神无毗桥之战
public sealed class TechniqueR15() : MinatoCard("R15", 2, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 转瞬之间
public sealed class TechniqueR16() : MinatoCard("R16", 0, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 通灵·蛤蟆文太
public sealed class TechniqueR17() : MinatoCard("R17", 3, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 最后的嘱托
public sealed class TechniqueR18() : MinatoCard("R18", 1, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 仙人模式
public sealed class TechniqueR19() : MinatoCard("R19", 3, CardType.Power, CardRarity.Rare, TargetType.Self);

// 四代目火影
public sealed class TechniqueR20() : MinatoCard("R20", 2, CardType.Power, CardRarity.Rare, TargetType.Self);

// 尾兽模式
public sealed class TechniqueR21() : MinatoCard("R21", 3, CardType.Power, CardRarity.Rare, TargetType.Self);

// 因为我是父亲
public sealed class TechniqueR22() : MinatoCard("R22", 1, CardType.Power, CardRarity.Rare, TargetType.Self);

// 追踪印记
public sealed class TechniqueR23() : MinatoCard("R23", 2, CardType.Power, CardRarity.Rare, TargetType.Self);

// 闪光的轨迹
public sealed class TechniqueR24() : MinatoCard("R24", 2, CardType.Power, CardRarity.Rare, TargetType.Self);

// 守护木叶
public sealed class TechniqueR25() : MinatoCard("R25", 1, CardType.Power, CardRarity.Rare, TargetType.Self);

// 影分身
public sealed class TechniqueR26() : MinatoCard("R26", 2, CardType.Skill, CardRarity.Rare, TargetType.Self);

// 九喇嘛连结·连续追打
public sealed class TechniqueR27() : MinatoCard("R27", 3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy);

// 循印驰援
public sealed class TechniqueM01() : MinatoCard("M01", 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly);

// 夹击
public sealed class TechniqueM02() : MinatoCard("M02", 1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy);

// 水门的特制苦无
public sealed class TechniqueM03() : MinatoCard("M03", 1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly);

// 真·太极螺旋丸
public sealed class TechniqueM04() : MinatoCard("M04", 2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy);

// 忍者联军
public sealed class TechniqueM05() : MinatoCard("M05", 2, CardType.Power, CardRarity.Rare, TargetType.Self);

// 亲子螺旋丸
public sealed class TechniqueA01() : MinatoCard("A01", 1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy);

// 永不消失的术式
public sealed class TechniqueA02() : MinatoCard("A02", 2, CardType.Power, CardRarity.Ancient, TargetType.Self), ITomeCard
{
    public CharacterModel TomeCharacter => ModelDb.Character<Character.Minato>();
}

// 追打·破空闪光燕舞·零式
public sealed class TechniqueD01() : MinatoCard("D01", 0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy);

// 追打·阴九尾之力·一式
public sealed class TechniqueD02() : MinatoCard("D02", 0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy);

// 追打·螺旋光舞瞬影残·零式
public sealed class TechniqueD03() : MinatoCard("D03", 0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy);

// 追打·螺旋丸
public sealed class TechniqueD04() : MinatoCard("D04", 0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy);

// 追打·阴九尾之力·二式
public sealed class TechniqueD05() : MinatoCard("D05", 0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy);

// 追打·裂空天光斩空闪·零式
public sealed class TechniqueD06() : MinatoCard("D06", 0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies);

// 追打·螺旋丸·飞雷神二段
public sealed class TechniqueD07() : MinatoCard("D07", 0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy);

// 追打·螺旋丸·尾兽玉
public sealed class TechniqueD08() : MinatoCard("D08", 0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies);

// 追打·阴九尾之力·三式
public sealed class TechniqueD09() : MinatoCard("D09", 0, CardType.Attack, CardRarity.Token, TargetType.AllEnemies);
