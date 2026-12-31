# 从角色模板到可测试的独立角色

以下用 `ExampleChar` 表示你的工程名。示例路径从 `ExampleChar.csproj` 所在目录算起。建议先用模板占位资源验证选角和新开局，再逐项替换内容和美术。这样出错时能判断问题出在角色注册、资源加载还是具体内容。

**验证范围**　已在 Windows x64、游戏 public-beta v0.115.0、.NET SDK 10.0.405、Godot 4.5.1 .NET 下，用 Alchyr 角色模板 2.5.4、BaseLib 3.4.10 和 ModAnalyzers 0.2.2 完成通用样例的编译与资源导出。已检查 DLL、清单和 PCK 内的双语文本及图片条目。下文的选角、战斗和读档步骤仍需在游戏中逐项验证。

## 1. 先确认游戏能发现角色

| 检查位置 | 需要一致的内容 |
| --- | --- |
| `ExampleChar.json` | `id` 为 `ExampleChar`，`has_dll`、`has_pck`、`affects_gameplay` 均为 `true`。`dependencies` 声明 BaseLib，核对 `min_version` 和实际安装版本 |
| `ExampleCharCode/MainFile.cs` | `ModId` 与清单 ID 相同，资源根为 `res://ExampleChar/`。`[ModInitializer]` 指向 `Initialize` |
| `ExampleCharCode/Character/ExampleChar.cs` | 角色类沿用 `PlaceholderCharacterModel`，核对 `CharacterId`、`StartingDeck`、`StartingRelics` 和三个池属性 |
| 开发副本的 `mods/ExampleChar/` | 放入同一轮导出的 `ExampleChar.json`、`ExampleChar.dll`、`ExampleChar.pck`。测试环境还须安装并启用兼容版本的 BaseLib |

模板入口会调用 Harmony。BaseLib 的 `CustomCharacterModel` 在构造时注册角色，`PlaceholderCharacterModel` 继承这一行为。若清单已加载却看不到角色，先找模型初始化时的第一条异常，再核对 `HideFromVanillaCharacterSelect` 和角色解锁状态。通常无需另写选角列表补丁。参见[模板入口](https://github.com/Alchyr/ModTemplate-StS2/blob/master/content/CharacterModTemplate/CharModCode/MainFile.cs)和[BaseLib 3.4.10 注册实现](https://github.com/Alchyr/BaseLib-StS2/blob/v3.4.10/Abstracts/CustomCharacterModel.cs)。

## 2. 区分起始内容和奖励池

角色类中的 `StartingDeck`、`StartingRelics` 指定玩家开局持有的对象。奖励归属还要核对角色引用的池和内容类继承的基类。

| 内容 | 角色属性 | 池类型 | 新增内容继承的模板基类 |
| --- | --- | --- | --- |
| 卡牌 | `CardPool` | `ExampleCharCardPool` | `ExampleCharCard` |
| 遗物 | `RelicPool` | `ExampleCharRelicPool` | `ExampleCharRelic` |
| 药水 | `PotionPool` | `ExampleCharPotionPool` | `ExampleCharPotion` |

池类在 `ExampleCharCode/Character/` 中。三个内容基类在各自的 `Cards/`、`Relics/`、`Potions/` 目录下，已用 `[Pool]` 指向对应池。新增具体类时先沿用这些基类。能力类继承 `ExampleCharPower`，单独定义类型和叠加方式。

验收时分别检查开局清单、图鉴归属和奖励资格。若开局能拿到某张牌而奖励中没有它，先查基类、池类型、稀有度与解锁条件。单次随机奖励未出现该牌，只能说明当次没抽到。参见[角色模板](https://github.com/Alchyr/ModTemplate-StS2/tree/master/content/CharacterModTemplate/CharModCode)。

## 3. 配齐英文和简体中文

文本放在 `ExampleChar/localization/eng/` 和 `ExampleChar/localization/zhs/`。两种语言共用相同的键，翻译显示文本时保留变量占位符和对话跳转值。

1. 查看编译器的 `STS001` 诊断。使用支持分析器修复的 IDE 时，可用 `Generate localization` 生成键。命令行开发时按诊断列出的完整键补齐文件。
2. 将角色名、描述、代词和界面提示写入 `characters.json`，将古代之人的对话写入 `ancients.json`。测试组合下，基础角色诊断列出了 15 个角色键和 4 个对话键。不同版本以实际诊断为准。
3. v0.115.0 要检查 `shortTitle`。例如 `EXAMPLECHAR-EXAMPLE_CHAR.shortTitle` 是角色短名称的键。对话里的 `.next` 用来指向下一段，不能当对白翻译。
4. 按新增内容补充 `cards.json`、`relics.json`、`potions.json`、`powers.json` 等表。每次修改文本后重新导出 PCK，切换语言检查显示。

下面的 PowerShell 7 命令可在工程目录中比较两张基础表的中英文键。无输出表示两端键集一致。两端都缺失的键仍需通过分析器或游戏日志排查。

```powershell
foreach ($table in 'characters', 'ancients') {
    $root = '.\ExampleChar\localization'
    $eng = Get-Content -LiteralPath "$root\eng\$table.json" -Raw | ConvertFrom-Json -AsHashtable
    $zhs = Get-Content -LiteralPath "$root\zhs\$table.json" -Raw | ConvertFrom-Json -AsHashtable
    Compare-Object -ReferenceObject @($eng.Keys) -DifferenceObject @($zhs.Keys) -CaseSensitive |
        Select-Object @{Name='Table'; Expression={$table}}, InputObject, SideIndicator
}
```

`<=` 表示简体中文缺键，`=>` 表示英文缺键。详见[角色文本与古代之人对话](https://github.com/Alchyr/ModTemplate-StS2/wiki/Creating-a-Character#character-text)。

## 4. 分开接入选角和战斗资源

模板的 `CharacterUiPath()` 从 `res://ExampleChar/images/charui/` 拼接路径。可以先保留文件名替换图片，若重命名则同步更新角色类的属性。

| 用途 | 角色类属性 | 模板文件或资源类型 |
| --- | --- | --- |
| 选角头像 | `CustomCharacterSelectIconPath` | `char_select_char_name.png` |
| 锁定头像 | `CustomCharacterSelectLockedIconPath` | `char_select_char_name_locked.png` |
| 角色图标 | `CustomIconTexturePath` | `character_icon_char_name.png` |
| 地图标识 | `CustomMapMarkerPath` | `map_marker_char_name.png` |
| 选角背景 | `CustomCharacterSelectBg` | Godot 场景 |
| 战斗显示 | `CustomVisualPath` 或 `CreateCustomVisuals()` | 场景路径或构造得到的 `NCreatureVisuals` |

**静态图验证。** 在 `CreateCustomVisuals()` 中用 `NodeFactory<NCreatureVisuals>.CreateFromResource` 从透明图片创建节点。图片尺寸会影响默认点击区域，检查透明边距和角色脚底位置。

**自定义场景。** 用 `NodeFactory` 转换普通场景时提供 `Visuals`，建议显式设置 `Bounds`。若场景直接使用 `NCreatureVisuals` 的派生脚本，应在 `Node2D` 根下设置唯一命名的 `Visuals`、`Bounds`、`IntentPos`、`CenterPos`，分别承载画面、点击区域、意图位置和特效中心。若场景绑定了本 Mod 的 C# 脚本，按模板入口注释启用程序集脚本查找。节点结构和动画名见 [BaseLib 战斗显示文档](https://alchyr.github.io/BaseLib-Wiki/docs/scenes/creature-visuals.html)。

**卡图检查。** 模板按去掉前缀后的模型 ID 转小写查找 `images/card_portraits/` 和 `images/card_portraits/big/`。战斗手牌和检查大图要分别查看。缺图时模板可能显示默认图，日志中的 `Could not find card image path` 能帮助定位真实查找路径。

## 5. 按顺序排错和验收

| 现象 | 首先检查 |
| --- | --- |
| `MSB4143` 提示注册表不可访问 | 显式配置 `Sts2DataDir` 和 `ModsPath`，检查自动发现脚本是否仍在读取注册表。编译前确认输出指向工作目录 |
| `STS001` 阻止构建 | 按诊断补齐英文角色和对话键，检查 JSON 格式及项目中的 `AdditionalFiles` |
| 导出提示 `no solution file` | 使用同目录、同名的 `ExampleChar.sln`，确认解决方案已包含 `ExampleChar.csproj` |
| 编译成功但文本、图片沿用旧版 | 用 `dotnet publish` 重新导出并检查日志。模板可能把导出错误降为警告。核对目标 PCK 的更新时间及包内路径 |
| 能选角，进入战斗时出错 | 检查战斗场景路径、必需节点、脚本注册和资源导入日志。切回占位场景复测，缩小范围 |

**实机验收清单**

- [ ] 确认测试环境使用独立用户数据。复制游戏目录后仍需核对存档位置。
- [ ] 启用 BaseLib 和待测 Mod，重启游戏。在日志中确认清单、程序集、资源包与初始化都已加载。
- [ ] 确认新角色只出现一次，原版角色仍可选择。分别测试英文和简体中文的角色名、说明、图标和背景。
- [ ] 新开单人局，核对起始内容、地图标识、首次战斗的显示位置与点击区域，再检查图鉴和奖励池。
- [ ] 退出后重启并继续测试存档，确认角色和已有内容可恢复。记录游戏分支、版本、BaseLib 版本、复现步骤和第一条相关异常。

启用 Mod 后可用 `~` 打开控制台，`open logs` 打开本次日志目录，BaseLib 的 `showlog` 可查看实时输出。共享日志前删去本机路径、账号和无关记录。参见[测试与调试指南](https://github.com/Alchyr/ModTemplate-StS2/wiki/Testing-and-Debugging)。
