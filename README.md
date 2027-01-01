# 波风水门 · 黄色闪光

《杀戮尖塔 2》独立角色 Mod，中文个人版 v0.2.0。命中三次留下飞雷神印记，接着用丝线从四个牌区选择下一张牌，每次续牌少花 1 费。

**[下载水门 v0.2.0 安装包](https://github.com/556414/sts2-character-mod-guide/raw/refs/heads/feature/minato/dist/Minato-v0.2.0.zip)** · [安装与玩法](Minato/README.md) · [版本说明](docs/本地版说明-v0.2.0.md) · [完整卡组](docs/水门卡组设计-飞雷神印记与丝线.md) · [语音索引](docs/水门语音索引.md)

适配 Windows Steam public-beta v0.115.0，依赖 BaseLib 3.4.10。关闭游戏，把安装包中的 `Minato` 文件夹解压到游戏的 `mods` 目录，然后在模组列表中启用 BaseLib 和波风水门。源码构建使用 [Build-Minato.ps1](Build-Minato.ps1)，详见[构建说明](Minato/README.md#源码构建)。

<img src="Minato/Minato/images/battle.png" alt="水门的背身待机姿势" width="215"> <img src="Minato/Minato/images/attack.png" alt="水门持苦无突刺" width="310">

## v0.2.0 金色攻击、专属遗物与战斗语音

- 8 张单人金色攻击与 1 张联机金色攻击加入取牌、挂印、连线、召唤、群体防守或协作效果。84 种常规奖励中有 30 种能直接提供格挡。
- 术式印章、玖辛奈的红绳结、修行水球和残影护额加入水门专属遗物池。
- 106 张牌各有独立卡画。营地水门双腿着地，战斗有普通与尾兽形态。图鉴可按基础或升级版查牌。
- 从玩家提供的五份录音剪出 97 段日语语音。106 张牌均有语音映射。击杀池包括 9 句奥义和胜利台词。可在 BaseLib 中调整音量、字幕、击杀台词与特效。

**离线图鉴**　[下载本分支源码](https://github.com/556414/sts2-character-mod-guide/archive/refs/heads/feature/minato.zip)，完整解压后用浏览器打开 [`docs/水门卡牌图鉴.html`](docs/水门卡牌图鉴.html)。请保留同级的 `docs` 和 `Minato` 文件夹，方便图鉴加载卡画和语音。在攻击牌详情中点「模拟击杀」可试听技能与随机收尾台词。

安装包 `Minato-v0.2.0.zip` 的 SHA-256 为 `B6CC66A47D539725F2037B8F49EEE9090E9E592BED87EF10458FC1B82E8AB301`。

## v0.1.2 格挡与消耗牌堆

- 7 张牌新增格挡。84 种常规奖励牌中，带有直接格挡效果的牌由 21 种增加到 28 种。普通牌中可优先尝试「归燕逐风·挽云归」「飞雷神互瞬回旋之术」和「追踪术式」。
- 「飞刃连掷」和「千络缚影·破九霄」可以一次连接四个牌区。「飞雷神之术·神速」可在弃牌堆和消耗牌堆间选牌。「踏弦而跃」和「解开封印」也扩大了消耗牌堆的可选范围。
- 「尸鬼封尽」基础费用从 3 费降为 1 费，升级后仍为 1 费，生命代价从 5 点降为 2 点。

## v0.1.1 试玩调整

- 丝线支持定费能力牌。打出「飞刃连掷」后，查看抽牌堆和弃牌堆就能看到连线标记。
- 「天翔燕舞光瞬影残零式」改为群攻，有印记时抽 1 张。「破空闪光燕舞·零式」升级后保持 7 点伤害，对已有印记的目标出牌可给 2 张手牌连线。
- 「掩护撤退」可以给手牌连线并弃掉。「飞雷神·导雷」全挡后向带印记的敌人反弹伤害。「守护木叶」在出过攻击牌的回合也能保留剩余格挡。

## 《杀戮尖塔 2》独立角色 Mod 开发指南

用 Windows、C# 和 BaseLib 从零建立一个独立角色工程。先用占位资源完成编译和打包，再替换角色内容。本文以 `ExampleChar` 为例，换一个工程名就能开始开发其他角色。

- [角色接入与排错](CHARACTER.md)覆盖角色注册、卡池、遗物、药水、中英文文本、选角和战斗场景。
- [协作规则](AGENTS.md)可供团队成员和代码助手在新项目中复用。
- [创建工程](New-CharacterMod.ps1) → [编译与打包](Build-CharacterMod.ps1) → [只读检查成品](Test-ModPackage.ps1)

## 先准备工具

这是 Windows x64 上实测过的一组版本。游戏更新后先核对 `release_info.json`，再决定是否升级模板和依赖。

| 组件 | 验证版本 | 用途 |
| --- | --- | --- |
| Steam《杀戮尖塔 2》 | public-beta v0.115.0，Build 27301894 | 本地引用游戏目录的 `sts2.dll` 和 `0Harmony.dll` |
| [PowerShell](https://github.com/PowerShell/PowerShell/releases) | 7.x | 在 `pwsh` 里运行下文命令 |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0.405 | 工程目标为 `net9.0`。游戏自带运行时无法代替 SDK |
| [Godot 4.5.1 .NET](https://godotengine.org/download/archive/4.5.1-stable/) | 4.5.1 Mono，Windows x64 | 导入和导出资源。选择 .NET 版，解压后保留旁边的 `GodotSharp` 目录 |
| [Alchyr 角色模板](https://www.nuget.org/packages/Alchyr.Sts2.Templates/2.5.4) | 2.5.4 | 通过下方命令安装 |
| [BaseLib](https://www.nuget.org/packages/Alchyr.Sts2.BaseLib/3.4.10) / [ModAnalyzers](https://www.nuget.org/packages/Alchyr.Sts2.ModAnalyzers/0.2.2) | 3.4.10 / 0.2.2 | 脚本固定编译依赖，首次还原需能访问 NuGet 或本地包缓存 |

运行游戏还需在测试环境单独安装并启用 [BaseLib](https://github.com/Alchyr/BaseLib-StS2/releases/tag/v3.4.10)。NuGet 只解决编译依赖。此分支包含水门工程和安装包，不含游戏本体、SDK、编辑器或存档。

## 第一次构建

下载或克隆本仓库，在仓库根目录打开 PowerShell 7。把下面两个路径换成自己电脑上的实际位置。第一项指向含 `release_info.json` 的游戏根目录，第二项指向解压后的编辑器控制台程序。路径只在当前终端生效。

```powershell
$env:STS2_GAME_DIR = 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'
$env:STS2_GODOT_EXE = 'D:\Tools\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64_console.exe'
dotnet --version
& $env:STS2_GODOT_EXE --version
Get-Content -LiteralPath "$env:STS2_GAME_DIR\release_info.json"
```

检查 SDK 主版本为 10、编辑器输出包含 `4.5.1.stable.mono`。首次使用安装模板，已安装这一版本可跳过。

```powershell
dotnet new install Alchyr.Sts2.Templates@2.5.4
dotnet new list alchyrsts2charmod
```

将 `ExampleChar` 替换成你的项目名，建议用英文大驼峰命名，例如 `RiverGuard`。`Author` 会写进公开清单，请使用希望展示的署名。

```powershell
.\New-CharacterMod.ps1 -Name ExampleChar -Author 'Example Author'
.\Build-CharacterMod.ps1 -ProjectDir .\work\ExampleChar
```

建项脚本只接受以英文字母开头的英数字工程名，遇到已有目录会停止。它创建同名 `.sln`、固定依赖、配置隔离输出，并补齐 `eng` 和 `zhs` 两套基础占位文本。遇到 `STS001` 时按分析器给出的键调整缩写或数字的分词。修改后只需重新运行构建脚本。

**预期结果**　控制台显示 `PackageStructure` 为“通过”。示例工程实测生成 56 个包内条目、16 张编译纹理。替换资源后这两个数量会变化。

```text
work/
  ExampleChar/                      角色工程和资源
    ExampleChar.sln
    ExampleChar.csproj
    ExampleChar.json
    ExampleCharCode/
    ExampleChar/localization/
  artifacts/
    ExampleChar-*.log               依赖还原、编译、导入和导出日志
    mods/ExampleChar/               本地成品
      ExampleChar.json
      ExampleChar.dll
      ExampleChar.pck
      ExampleChar.pdb               调试符号，分发时通常省略
```

`work/` 默认不纳入指南仓库的版本控制。若要单独维护角色源码，可在建项时指定 `-Destination ..\MyMods`，随后将 `-ProjectDir` 改为 `..\MyMods\ExampleChar`。**用自己的独立仓库保存角色工程**，不要只备份打包产物。

## 为什么要检查输出

上游模板的普通 Build 就会复制文件，默认位置可能是日常游戏的 `mods/`。本指南生成的工程显式指定 `ModsPath`，构建脚本在写入前核对解析后的路径。请把工程和产物放在游戏安装目录之外。

构建脚本依次运行还原、编译、Godot 资源导入和本地发布。它检查导出日志和 PCK 更新时间，以免一次失败的导出留下看似可用的旧包。`dotnet publish` 只在本地生成文件。已经有安装包时，可单独运行以下只读检查。

```powershell
.\Test-ModPackage.ps1 -PackageDir .\work\artifacts\mods\ExampleChar
```

该检查适用于本指南的 Godot 4.5.1 默认独立 PCK v3。它读取程序集名、清单和包目录，核对 BaseLib 依赖、四个非空本地化文件和编译纹理。它不会执行 Mod，也无法判断文本质量、动画表现或存档兼容性。

## 从模板到可玩角色

1. 先读[角色接入指南](CHARACTER.md)。替换 `TODO`、`待填写`、模板图标、作者说明和版本号，保持内部 ID 稳定。
2. 确认测试环境使用独立用户数据。仅复制游戏安装目录仍可能共用日常存档。
3. 将同名 JSON、DLL、PCK 放进测试游戏的 `mods/ExampleChar/`。启用 BaseLib 和该角色，重启游戏。
4. 按[实机清单](CHARACTER.md#5-按顺序排错和验收)核对选角、新开局、战斗、奖励和读档。当前示例已完成编译与包结构检查，尚未验证游戏内流程。

本文基于 [Alchyr 的环境配置说明](https://github.com/Alchyr/ModTemplate-StS2/wiki/Setup)、[角色模板源码](https://github.com/Alchyr/ModTemplate-StS2/tree/master/content/CharacterModTemplate)和 [BaseLib 开发文档](https://alchyr.github.io/BaseLib-Wiki/)。生成的模板文件及依赖沿用各自上游的许可与署名要求。
