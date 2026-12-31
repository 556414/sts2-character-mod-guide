# 波风水门 · 黄色闪光

《杀戮尖塔 2》角色 Mod v0.1.2，中文测试版。目标游戏版本为 Windows Steam public-beta v0.115.0，依赖 BaseLib 3.4.10。安装包未附游戏和 BaseLib。

## 安装

1. 关闭游戏，确认已经订阅并启用 BaseLib。
2. 把安装包内的 Minato 文件夹解压到游戏安装目录的 mods 文件夹中。如果 mods 不存在，可以新建。
3. 检查目录层级。Minato 目录下应直接出现下列三个文件，避免重复套一层 Minato。
4. 启动游戏，在模组列表中启用「波风水门 · 黄色闪光」。如果游戏提示重启，重启后新开一局选择水门。建议先用单人新档试跑。

```text
Slay the Spire 2/
  mods/
    Minato/
      Minato.dll
      Minato.json
      Minato.pck
```

在 Steam 中右键游戏，选择「管理」→「浏览本地文件」可打开安装目录。升级时关闭游戏，只替换 `mods/Minato` 下的同名文件。停用前先结束使用该角色的进行中对局，避免继续游戏时缺少角色或卡牌。

## 第一次战斗

水门有 70 点初始生命。开局 3 张打击、3 张防御，另有电光火石、瞬身之术、命运的红线和螺旋丸各 1 张。

- 同一敌人累计命中 3 次后获得飞雷神印记。试着先用「电光火石」打两下，再用「打击」挂印，随后「螺旋丸」就能打出 12 点基础伤害。
- 定费攻击牌、技能牌和能力牌都能连线。已连线的牌带有「丝·」前缀，查看抽牌堆、弃牌堆或消耗牌堆时还有金色「丝线」标记。打出第一张后，可从四个牌区任选下一张，每张续牌各减 1 费，最低 0 费。跳过就会清掉这一组的剩余丝线。需要改目标时可取消瞄准重选。
- 「掩护撤退」可以给一张手牌连线并弃掉。先给另一张手牌连线，再打出它，就能从弃牌堆接打。
- 「飞刃连掷」指定 1 张手牌，并从抽牌堆、弃牌堆、消耗牌堆各随机连 1 张。「飞雷神之术·神速」能指定消耗牌堆里的牌。没有合格牌的牌堆会跳过，从消耗牌堆续打的牌结算后仍回到消耗牌堆。
- 「追踪术式」和「查克拉感知」现在可边抽牌边获得格挡。「神无毗桥之战」每主动弃掉 1 张牌，多获得 5 点格挡。
- 「飞雷神·导雷」完全格挡整轮攻击后，将实际挡下的攻击伤害总和反弹给每个带有自己印记的敌人。无人攻击或分身代受时不反弹。
- 「影分身」「螺旋天光极锐闪·二式」「影分身·换位」都可以召唤分身。至多保留 1 个。分身在场时加击使敌人多受 50% 伤害，螺旋丸伤害再翻倍。先扣本体格挡，再为一次攻击抽签，分身接下的攻击不会继续伤到本体。
- 「九喇嘛连结·连续追打」建议最后出。三段各二选一，派生牌不进奖励或商店。完整出招或提前跳过都会结束回合，追打抽到的手牌保留。没有分身时可试 112，有分身时可试 121，需要格挡时可试 222。
- 「仙人模式」基础 3 费，升级 2 费。下回合开始每回合获得 1 点力量、1 点敏捷和 1 点能量。

## 范围与验证

97 种角色牌包含 6 种初始牌、84 种常规奖励、5 种联机专属、2 种先古牌。另有 9 种专属无色追打。攻击、技能、能力各共用一幅草图。角色以用户提供的参考图为基础，使用 2D 精灵和 Godot 动画。中文文本也用作英文环境的后备。牌面采用基础数值，实战由游戏结算增减伤与格挡修正。

已用本机游戏程序集与 BaseLib 做独立载入测试，核验角色、牌池、升级、中文文本、丝线、分身伤害分摊和派生路径。已在独立 Godot 项目从最终 PCK 加载四个场景。尚未在 Steam 客户端完成实际对局、跨版本存档、联机同步及其他 Mod 兼容测试。数值为首轮设计。

## 源码构建

准备 .NET SDK 10、Godot 4.5.1 .NET 和游戏本体。在 PowerShell 7 中进入仓库根目录，按实际目录替换下面的示例路径。首次还原需要能访问 NuGet 或已具备缓存。

```powershell
$env:STS2_GAME_DIR = 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'
$env:STS2_GODOT_EXE = 'D:\Tools\Godot_v4.5.1-stable_mono_win64_console.exe'
# 可选，指定已安装的 BaseLib 以运行牌组与战斗逻辑测试
$env:STS2_BASELIB_DLL = 'D:\SteamLibrary\steamapps\workshop\content\2868840\3737335127\BaseLib\BaseLib.dll'
.\Build-Minato.ps1
```

脚本先编译和导出资源，再检查安装目录结构、双语文本和场景。设置了 BaseLib 路径时，还会执行游戏程序集测试。构建产物在 `output/mods/Minato`，安装包在 `output/Minato-v0.1.2.zip`，脚本不会写入游戏目录。仓库中的 `dist` 保存本次发布的安装包。

- MinatoCode/Cards/Deck.cs 声明具体牌和获取途径，MinatoCard.cs 控制费用、升级、牌面和标签，Techniques.cs 处理牌效。
- MinatoCode/Weave.cs 处理四牌区丝线、选敌、折扣和三段追打。
- MinatoCode/Powers、Relics 分别管理状态、能力和初始遗物。
- Minato/scenes/battle.tscn 控制待机、攻击、施法、受伤、倒地、复活和影分身。Minato/images/battle.png 为背身待机，attack.png 为前倾突刺。
- Minato/localization/zhs 为中文文本，eng 为中文后备。

## 与其他 Mod 的交互

本分支在 v0.115.0 上通过 Harmony 接入下列方法。补丁会注册到游戏的共享类型上，作用范围由本场战斗中玩家与卡牌的状态决定。与改写相同方法的其他 Mod 尚未做联合测试。

| 接入位置 | 触发条件与效果 |
| --- | --- |
| CardModel.OnPlayWrapper、Hook.ModifyCardPlayResultLocation | 追踪连线与派生牌的结算。消耗堆中续打的牌返回消耗堆，追打派生牌结算后移出战斗。 |
| CardEnergyCost.GetWithModifiers、CardModel.ShouldGlowGold、Title、GetDescriptionForPile | 仅对有丝线、折扣或追打选项的牌显示标记、费用和提示。 |
| NGridCardHolder._Ready、OnCardReassigned、_ExitTree | 按实际卡牌绑定丝线标记。滚动复用卡槽时重新绑定，离开牌堆时解除监听。升级预览沿用原牌标记。 |
| PotionModel.OnUseWrapper、CombatManager.SetReadyToEndTurn | 使用药水或结束回合会中断该玩家正在进行的连携。 |
| CardCmd.AutoPlay、CardModel.CanPlay | 九喇嘛追打期间限制该玩家的自动出牌和普通手牌，其他玩家不受此限制。 |

本作为同人 Mod。角色立绘与选角背景基于用户提供的水门参考图，角色及原作图像的权利归原权利人。详见[技能命名与出处](../docs/水门技能命名与出处.md)。
