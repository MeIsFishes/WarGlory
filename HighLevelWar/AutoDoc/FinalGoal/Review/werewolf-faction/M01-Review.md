# M01 里程碑验收：狼人阵营

当前文档版本 v1.2。保留前两轮记录，文末为第 3 轮复验。

## 1. 验收对象与总体结论

- 目标和整体索引：[狼人阵营 v1.8](../../werewolf-faction.md) · [M01](../../Milestone/werewolf-faction/M01-Milestone.md)
- 对应定义 v1.1。第 1 轮，2026-12-10。
- 已编译通用战斗规则与 Task 节点，已导出配置图，已核对狼人数据暂存表。正式阵营和资源未接入，无法在游戏内选择狼人。
- 总体结论：阻塞。正式资源序列化和 GameStage 验证依赖当前失联的团结官方 Codely MCP。

### FinalGoal 文档版本快照

- 快照日期 2026-12-10（UTC+08:00），本文件 v1.0，验收第 1 轮。
- 覆盖 AutoDoc/FinalGoal 递归全部 Markdown。比对 M01 v1.0 的首次定义快照（2026-12-10 00:42:34，UTC+08:00）。

| 文档路径（相对 AutoDoc/FinalGoal） | 类型 | 当前版本 |
| --- | --- | --- |
| werewolf-faction.md | 目标正文 | v1.8 |
| Milestone/werewolf-faction/M01-Milestone.md | 里程碑 | v1.1 |
| Review/werewolf-faction/M01-Review.md | 验收 | v1.0 |

| 相对基线变化的文档 | 版本 | 正文核实结果 | 影响与处理 |
| --- | --- | --- | --- |
| M01-Milestone.md | v1.0 → v1.1 | 更新状态与验收索引 | 验收标准继续适用 |
| M01-Review.md | 新增 v1.0 | 记录本轮证据 | 目标正文无改动 |

## 2. 整体效果完成情况与实现的功能

### 2.1 整体效果完成情况

M01 v1.1 要求正式战斗里可选用狼人、招募三本十三种单位，并完成阵营能力、单位技能和画面对照。当前有供整合的 Task 图、通用代码及配套数据。尚缺正式阵营行、对应资源和部署后的运行证据。

### 2.2 主干功能点逐项确认

| 功能点 | 计划结果 | 实际完成 | 状态 | 证据 |
| --- | --- | --- | --- | --- |
| P1 阵营、招募和单位 | 可选、可招募 | 有暂存数据、唯一资格及招募价格来源代码 | 未通过 | E1、E2 |
| P2 月圆之夜与形态 | 变身、暂停产出、退出疲劳、冷却 | 有运行入口、模型投影和起止图 | 未通过（未验证） | E1、E2、E3 |
| P3 兵种技能 | 完整技能运行 | 有 27 个暂存技能行和 14 张新图。横扫外部动画、击飞的尸体飞行动画等正式表现未完成 | 未通过（未验证） | E1、E2、E3 |
| P4 原画与战斗表现 | 展示及动画符合原画 | 有既有待机原画和新增原图，正式引用未建立 | 未通过 | E4 |

### 2.3 实现明细

| 需求 | 本次实现 | 主要路径 | 标准 |
| --- | --- | --- | --- |
| W01 | 暂存阵营和三本数据，唯一限制和动态价格来源 | AutoDoc/Temp/WerewolfConfig、CrownUnitCsvData、TaskOnceCrownRecruitmentPriceSource | A1 |
| W02 | 通用阵营施放动作，模型和据点产出状态，清理及现有疲劳 | CrownFactionAbilityRules、CrownUnitModelRules、CrownEconomyRules | A2 |
| W03 | 攻击和治疗数据、拒马召唤与近战反伤 | CrownAttackCsvData、CrownSummonCsvData、CrownFixedRetaliation | A3 |
| W04 | 方向横扫、贯穿、霰弹、飞行劣势、装填数据 | CrownAttackThreeCellSweep、CrownSkillRules.Recovery、CrownAttackRollRules | A4 |
| W05 | 装拆、石弹、抛投落点、替换武装、库存、药水、死亡监听 | TaskContextCrownLocalEffects、TaskContextCrownUnitStateEffects、TaskContextCrownDeathEffects | A5 |
| W06 | 旗帜、背景、拒马和摆摊原图 | ArtSources/General/Originals 和 ArtSources/Animations/Originals | A6 |

## 3. 主干配置路径

| 模块 | 权威配置源及当前情况 | 关键条目 | 运行入口与引用 | 导出 |
| --- | --- | --- | --- | --- |
| 阵营 | Assets/Resources/Crown/Data/CrownFactionCsvData.csv。狼人行暂存在 AutoDoc/Temp/WerewolfConfig | Werewolf、AbilityDuration、AbilityCooldown、AbilityStartTask、AbilityEndTask | CrownFrontEnd、CrownActionRules | 待正式接入 |
| 单位、攻击、模型 | Assets/Resources/Crown/Data 对应表。狼人条目同目录暂存 | 十三招募、拒马召唤、28 个模型、33 个攻击条目 | CrownUnitModelRules、CrownBoardRules、CrownAttackProfile | 待正式接入 |
| 技能 | Assets/Resources/Crown/Data/CrownSkillCsvData.csv。暂存 27 个狼人条目 | ModelIds、EffectTask、PassiveTask、Blackboard | CrownSkillRules、CrownBuffRules | Task 已导出，表待接入 |
| 视觉及语言 | 正式 CrownPresentationData、CrownAnimationData、Loc 表和资源索引 | 阵营旗帜、背景、动作、头像与图标 | 既有单位控制器与阵营选择 | 新增的是原图和暂存语言数据 |

## 4. Task 使用情况

| 功能 | 图名及编辑源 | 入口 | 节点 | 运行产物 |
| --- | --- | --- | --- | --- |
| 阵营能力 | CrownFullMoonStart、CrownFullMoonEnd | CrownFactionAbilityRules | 模型条件、据点、疲劳、清理来源的通用节点 | Assets/Resources/Crown/Task 同名 JSON |
| 招募与受击被动 | CrownRecruitmentPriceSource、CrownFixedRetaliation | CrownBuffRules | 入伍离队事件、近战限定反伤 | 同名 JSON |
| 区域与重定位 | CrownSkillLocalAreaEffects、CrownSkillPullAndLand、CrownPassiveRandomPairedEffects | CrownSkillRules、CrownBuffRules | 通用重定位后区域效果、随机友军及属性来源 | 同名 JSON |
| 状态与武装 | CrownSkillUnitSource、CrownSkillWeaponLoadout、CrownSkillUnitSourceWithTimedAttributes | CrownSkillRules | 状态延时、武装模型的攻击组、限时属性 | 同名 JSON |
| 死亡被动 | CrownDeathRecovery、CrownDeathPathDamage、CrownDeathNextAttackBonus | CrownCombatRules、CrownBuffRules | 击杀和死亡距离、沿路径结算、下次攻击属性 | 同名 JSON |
| 横扫 | CrownAttackThreeCellSweep | CrownAttackProfile | 共用猛犸横扫节点及三格参数 | 同名 JSON |

以上图的编辑源均位于 Assets/Resources/Crown/Task，对应同名 .task.setting。使用现有 ConvertTaskSetting.bat 同时生成运行和编辑器 JSON。既有治疗、抛射、选格、装填、召唤和通用属性图由暂存表引用。

## 5. GameStage 变更与验收

| 系统 | GameStage | 实际入口 | 变更及偏差 |
| --- | --- | --- | --- |
| 阵营选择和战斗 | 复用正式 StageGroup | CrownStages、CrownBoardController | 增加通用阵营能力数据检查和按钮动作入口。没有进入狼人正式对局 |

| 轮次 | 标准 | 操作 | 预期 | 实际 | 状态 | 证据 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | A7 | 选择阵营，进入、退出和重开战斗 | 正式 Stage 切换且无旧局残留 | 官方连接未恢复，未进入 | 未通过（未验证） | E5 |

启动参数传递、加载卸载、监听清理、重复进入及旧阵营回归均待实机验证。

## 6. 环境、入口与复现条件

- 工作树基线 a73450339，未提交本次源码、图配置、文档、原画及暂存数据。
- Windows，团结 2022.3.62t17。离线编译使用项目 Bee 响应文件的独立副本与配套 Roslyn。
- 正式入口为现有战斗 StageGroup。战斗样例需要正式注册狼人数据、资源及地图配置后重新执行。
- 可复现离线检查包括标准 Task 转换、CSV/黑板解析、方向几何与受击优势匹配。实际战局、Console 和分辨率未采集。

## 7. 累计功能与集成验收

| 轮次 | 标准 | 操作 | 预期 | 实际 | 状态 | 证据 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | A1 | 阵营和招募资格、价格 | 13 个可招募单位，唯一约束及价格回退正确 | 已检查引用。没有正式选择或生产验证 | 未通过（未验证） | E2 |
| 1 | A2 | 变身、进账、计时、疲劳 | 冷却从施放计时，以配置的己方回合数结束 | 暂定持续 2 己方回合，冷却 10。运行效果待验 | 未通过（未验证） | E1、E2 |
| 1 | A3 | 一本治疗、拒马与形态 | 射程、治疗、反伤、有效期正确 | 离线配置通过。行为待验 | 未通过（未验证） | E2 |
| 1 | A4 | 二本攻击方向、飞行与装填 | 格位和优势正确，单位命中去重 | 四个基准方向、五种优势输入通过独立测试。战斗待验 | 未通过（未验证） | E3 |
| 1 | A5 | 三本装拆、投射、战斗触发 | 目标、击杀、范围、叠加、清理准确 | 图与引用通过静态核对。尸体飞行特效缺失 | 未通过（未验证） | E1、E2 |
| 1 | A6 | 战斗画面对照 | 正式引用、动作状态与原画吻合 | 原图可读。正式玩家画面缺失 | 未通过 | E4 |
| 1 | A7 | 进退和重进 | Stage 集合与监听清理正常 | 未实际进战斗 | 未通过（未验证） | E5 |
| 1 | A8 | 编译、报错、框架及回归 | 正式流程正常，项目无新错误 | 离线编译、图转换和专项检查通过。实际 Console 和回归待验 | 未通过（未验证） | E1、E2、E3、E5 |

## 8. 美术完整性与发布品质验收

| 轮次 | 标准 | 路径与引用 | 完整性 | 实测结果 | 状态 | 证据 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | A6 | ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Werewolf_* | 现有 26 张待机原图，另有拒马和摆摊原图。缺正式运行帧与引用 | 未导入验证 | 未通过 | E4 |
| 1 | A6 | ArtSources/General/Originals/Crown/Art | 已补旗帜、背景、十三个可招募单位和拒马的头像原图。缺正式索引与技能图标 | 未见正式界面 | 未通过 | E4 |

风格、正式和逐帧边缘表现、动作、技能效果、UI 文字及交互反馈待实机对照。本轮未达发布品质门槛。

### 原画一致性对照与反复验证

| 轮次及标准 | 原画及版本 | 比较对象 | 显示条件 | 差异 | 整改与复验 | 状态 |
| --- | --- | --- | --- | --- | --- | --- |
| 1，A6 | v1.8 对应待机原图及新增源图 | 对应单位、状态和战斗 UI 尚无实机截图 | 原图有文件，正式显示参数未采集 | 未测 | 先完成资源接入，再对照 | 未通过（未验证） |

战斗及战斗 UI 原画对照仍适用，全量视觉标准未通过。

## 9. 报错清理与复验

| 轮次 | 范围 | 原始现象 | 根因与修复 | 重跑结果 | 状态 | 证据 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | C# 程序集 | 离线编译退出码 0 | 独立输出，不覆盖编辑器程序集 | 通过 | 通过 | E1 |
| 1 | Task | 新图与配套数据 | 标准转换、项目黑板解析器与图定义校验器 | 14 张图、52 个黑板通过 | 通过 | E2 |
| 1 | Codely、导入及运行 | get_state 返回 Transport closed | 官方工具传输中断，编辑器进程仍在 | 最后重试未恢复 | 未通过 | E5 |

正式入口当前错误与警告数未知。缺少 Console 数据，无法判定运行报错是否为零。

## 10. 框架边界审计与回归

| 轮次 | 范围 | 框架扩展点 | 整合路径 | 证据 | 状态 |
| --- | --- | --- | --- | --- | --- |
| 1 | 阵营技能、单位技能、时限、目标、来源和清理 | TaskApi、DataApi、LocApi、CrownBuffRules、CrownAttributeRules | 通用节点负责共用操作，技能图和数据负责连接、数值与筛选 | E1、E2、E3 | 未通过（累计回归未验证） |
| 1 | 编辑器写入和资源索引 | 官方资产导入和 Unity 序列化 | 待恢复官方连接。正式资产尚未生成 | E5 | 未通过 |

## 11. 游戏截图与验证证据

| 证据编号 | 标准 | 操作 | 画面与条件 | 证据 | 覆盖边界 |
| --- | --- | --- | --- | --- | --- |
| E1 | A8 | 按 Bee 编译参数运行 Roslyn 至独立目录 | 不适用 | [任务报告](../../../Temp/2026-12-10-Werewolf-Implementation-Report.md) | 仅证明程序集编译 |
| E2 | A1～A5、A8 | 转换 Task、检查 CSV 表间引用 | 不适用 | [Task 图核对](../../../Temp/2026-12-10-Werewolf-Task-Graphs.md) | 静态配置和黑板格式 |
| E3 | A4、A8 | 托管条件与方向用例 | 不适用 | [任务报告](../../../Temp/2026-12-10-Werewolf-Implementation-Report.md) | 4 个方向和 5 种来袭标签组合 |
| E4 | A6 | 查验原始图像 | 源图 | [原画引用](../../werewolf-faction.md) | 原画检查无法替代实际游戏展示 |
| E5 | A1、A6～A8 | Codely 官方工具 get_state | 无截图 | [任务报告](../../../Temp/2026-12-10-Werewolf-Implementation-Report.md) | 工具传输关闭 |

### 实机截图预览与完成情况说明

本轮无法执行实机验证或取得截图，相关标准保持未通过。离线证据范围如上。

## 12. 整改记录、文档同步与最终门槛

| 编号 | 失败标准 | 整改动作 | 复验 | 结果 |
| --- | --- | --- | --- | --- |
| 1 | A1、A6～A8 | 区分官方连接故障与游戏缺陷，继续核对独立交付 | 工具多个检查点重试 | Codely 仍不可用 |
| 2 | A3～A5、A8 | 多子节点图归入 Sequence，再运行标准转换 | 检查各产物与引用 | 通过静态检查，尚无施法实测 |

| 文档 | 同步 | 证据 |
| --- | --- | --- |
| Task | 更新 TaskContext、TaskNode、TaskGraph 索引及相应说明 | AutoDoc/Task |
| 玩家视角设计、美术、程序 | 未写狼人已上线的事实 | 目标正文 v1.8 及原画保留，正式游戏不能确认 |

- 累计功能、GameStage、美术、原画对照、Console、框架回归和截图门槛均未通过。
- 临时配置使用月圆之夜 2 个己方回合，期间结算的据点收入归零。多名唯一单位存活时，对共同目标的加价累加。
- 总体阻塞。正式配置、资源与战局尚不可验证。

## 13. 里程碑总结与推进结论

本轮完成通用规则、Task 图、暂存阵营和全兵种数据，以及部分原图。正式资产接入、阵营选择、战斗测试及缺失的美术需要继续完成。恢复官方团结连接后可按现有流程进行正式导入、运行验证和整改复验。M01 保持阻塞。

## 第 2 轮整改复验

2026-12-11（UTC+08:00）。对应 [M01 v1.2](../../Milestone/werewolf-faction/M01-Milestone.md)。总体未通过。正式资源和 GameStage 复验受团结工具传输中断阻塞。已有原画、编辑器候选资产和专项结果可独立复核。

### 文档版本快照

递归核对 `AutoDoc/FinalGoal/`，以里程碑定义 2026-12-10 的 v1.2 快照及第一轮验收为基线。

| 文档路径 | 类型 | 现行版本 | 需求与证据变化 |
| --- | --- | --- | --- |
| werewolf-faction.md | 目标正文 | v1.9 | 已包含三回合月圆及统一长旗 |
| Milestone/werewolf-faction/M01-Milestone.md | 里程碑 | v1.2 | 延续本轮新增的全量动画覆盖标准 |
| Review/werewolf-faction/M01-Review.md | 验收 | v1.1 | 附加第二轮复验证据 |

### 功能、框架与运行验证

| 标准 | 操作与实际结果 | 状态 | 证据 |
| --- | --- | --- | --- |
| A1 | 复核暂存阵营、兵种、总部与语言的引用。正式阵营表仍无狼人 | 未通过 | E6 |
| A2 | 读取暂存行中的 3 个己方回合、10 回合冷却，确认施法入口。战局内计时、据点结算、切换与疲劳待测 | 未通过（未验证） | E6 |
| A3 | 拒马的双待机和两种受击归档。技能及入场表现待正式验证 | 未通过（未验证） | E6、E7 |
| A4 | 编辑器以实用 Task 选择持剑军士向上、向下和水平三个攻击帧。伤害覆盖及其他攻击模式仍需实机核验 | 未通过（未验证） | E6 |
| A5 | 暂存配置新增已有动作组的技能表现入口，两个投石机外观各有双待机原图。装拆、投射、三本被动及击飞表现尚无对局证据 | 未通过（未验证） | E6、E7 |
| A6 | 28 种外观已归档基础清单的 254 张新增原画。编辑器按地图尺寸导出部分运行帧及单位预览。酒馆老板人形攻击 A 已修正。其余运行帧、技能特效及实机对照待完成 | 未通过 | E6、E7、E8 |
| A7 | 正式 GameStage 的选择、进退与重进均未执行。无实机截图和运行日志 | 未通过（未验证） | E6 |
| A8 | 方向选帧沿用通用 Task 比较及选帧节点。离线 C# 编译、图转换和定向用例成功。导入器自动刷新断言、官方工具断开及旧阵营回归仍需复验 | 未通过 | E6 |

### 资源、证据与整改

| 证据 | 路径与可核对内容 | 覆盖范围 |
| --- | --- | --- |
| E6 | [本轮任务报告](../../../Temp/2026-12-10-Werewolf-Completion-Report.md) | 团结 2022.3.62t17 编辑态、离线编译、暂存配置、专项方向用例及失败边界 |
| E7 | [逐帧覆盖表](../../../Temp/2026-12-10-Werewolf-Frame-Coverage.csv) | 候选原画和归档状态。游戏场景与战斗 UI 未采集 |
| E8 | [酒馆老板重绘提示词及对照原图](../../../Temp/2026-12-10-Werewolf-Innkeeper-Primary-A-Prompt.md) | 根据待机 A 纠正承桶侧握持及动作侧肩、肘、腕和左掌方向。原图与运行帧清册校验通过 |

正式运行入口仍为现有战斗 StageGroup。编辑器部分恢复期间加载了候选动作、预览、头像和两张技能图集，批量继续入库时再次出现 `Transport closed`。累计 Console 与回归状态未知。Task 说明已同步，正式玩家视角及美术文档的生效状态保持待验。里程碑保留整改状态。
## 第 3 轮整改复验

2026-12-12（UTC+08:00）。对应 [M01 v1.3](../../Milestone/werewolf-faction/M01-Milestone.md)。核心玩法和编辑器对战入口已接入。整体验收仍有未通过项，逐项状态见下表。

### 文档版本快照

快照时间 2026-12-12 10:55:18（UTC+08:00）。覆盖全部三篇 Markdown，基线为 M01 v1.3 定义及第 2 轮验收 v1.1。

| 路径 | 类型 | 版本 | 对照基线 |
| --- | --- | --- | --- |
| werewolf-faction.md | 目标正文 | v1.9 | 无需求变更 |
| Milestone/werewolf-faction/M01-Milestone.md | 里程碑 | v1.3 | 范围与验收标准保持 |
| Review/werewolf-faction/M01-Review.md | 验收 | v1.2 | 新增第 3 轮记录 |

### 累计功能、资源及流程

| 标准 | 状态 | 实际结果与证据 |
| --- | --- | --- |
| A1 | 部分通过 | 狼人三本共十三个可招募兵种，另有木匠建造的拒马。实际入场十三种，唯一单位的三个在场来源可叠加黄金生产成本。未逐一跑完招募与死亡撤销。 |
| A2 | 通过 | 通过第二位玩家的实际按钮施放。十二个可变形单位变身三己方回合。期间结算零据点产出，到期原形与收入恢复，施加的新疲劳到再下一己方回合清除。冷却从发动计十回合。 |
| A3 | 部分通过 | 木匠经正常技能队列建造拒马，带召唤对象与期限，实际到期离场。反伤、追猎者各种目标和修女技能未逐项实测。 |
| A4 | 未通过（未逐项实测） | 正式攻击、装填、技能与模型行可加载。方向横扫、贯穿、霰弹和飞行劣势的组合战斗用例未全部执行。 |
| A5 | 部分通过 | 军士攻击组替换及费用、摆摊加甲和限制移动、疲劳药水、投射友军与落地伤害、空地石弹散射以及投石机下一己方回合装拆均已实测。换武器后的专属人形造型、击飞尸体飞行、巨型投枪插地表现未齐。 |
| A6 | 未通过 | 281 张精度导出运行帧、178 个正式动画配置与 28 个当前全身预览通过资源核对。实际战斗图可见常态、狼形、恐蝠、阵营色和投石机状态。尚未逐帧确认全部外观、动作配准和专属表现。 |
| A7 | 通过 | Windows 团结 2022.3.62t17，通过游戏阶段框架启动。林岭争途出现沙漠游牧 12 种与狼人 13 种。实测切回菜单后战斗状态释放，再进战斗恢复完整阵容与初始能力状态。 |
| A8 | 通过 | 刷新无编译错误。正式指令、提示面板取池重用、菜单切换与战斗重进路径无运行错误。已有编辑器弃用警告和资源同名提示单独记录。 |

### 主干配置与框架

- 正式配置位于 Assets/Resources/Crown/Data。沿用既有狼人阵营、总部与地形 ID，登记十三个兵种及农夫开局，接入十四个单位、三十三个攻击、二十七个技能和二十八个模型。Task 继续采用 CrownFullMoonStart、CrownFullMoonEnd 及各技能的现有编辑源与运行图。运行时通过 DataApi、TaskApi 和模型选择器读取，未增加并行规则及资源加载流程。
- 入口使用 [DesertVsWerewolf.asset](../../../../Assets/Resources/Editor/DesertVsWerewolf.asset)，由 GameStageWindow 序列化。使用现有 CrownBattleStageEntryAsset 和正式 EnterBattleStageGroup；CrownBaseStage 与 CrownBattleStage 的组合不增设新 Stage。两方为本地轮流控制，关闭地图预置单位，配置三级据点和全科技选项。
- 中立回合没有玩家阵营。玩家旧疲劳清理后才结束月圆并施加新疲劳，据点收入按当前己方回合与结束回合决定。战场工具在第二位狼人玩家回合走现有按钮及指令队列。
- 属性主提示和地图卡片共用 View。框架改按实际 Controller 类型缓存 ID。实测类型键独立，卡片回池后原实例由卡片类型再次取出，主提示查询与战斗重进保持正常。

### 实机画面

同一场对战的同一观察位置，画面为团结 Game View 的实际输出。左侧阵容验证由开局状态断言独立完成。下图用于比较已接入的狼人主体、队色与总部周围的实际排布。

![狼人常态与拆卸投石机](../../media/werewolf-faction/M01/battle-normal.png)

![月圆之夜的狼人形态](../../media/werewolf-faction/M01/battle-full-moon.png)

![狼形解除后恢复常态](../../media/werewolf-faction/M01/battle-after-full-moon.png)

### 报错、复验及最终门槛

- Test Framework 注册表依赖包含在本机缓存中的重复 tgz。将该归档移到系统临时路径后刷新，原不可变目录报错不再出现，包版本及项目依赖保持原值。
- 第一轮运行发现月圆到期的新疲劳被清除，第二轮发现中立回合访问负索引。修订结算后用正常指令队列复验。之后结合实际 UI 回调验证第二位玩家可发动月圆之夜。
- 发现公共提示窗与地图卡片注册键碰撞，定位为按泛型 View 共享静态类型 ID。修正后实测查询、回池、重开，战斗与菜单切换无误。
- 配置导出阶段短暂报四条 AI JSON 未初始化。通过正式资源初始化重跑模型和预览验证后消失。资源索引构建仍提示已有的同名资源，C# 编译亦保留既有废弃 API 警告。
- 玩家视角、单位美术、战斗程序和公共悬浮窗文档已同步。兵种分档详见 [狼人兵种](../../../Project/Units/werewolf/)。
- M01 保持整改状态。剩余判定以逐项战斗回归和发布级画面对照为准。[任务报告](../../../Temp/WerewolfDesertStage-Report.md)
