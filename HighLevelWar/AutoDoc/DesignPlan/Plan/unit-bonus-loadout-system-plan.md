# 单位加成装配与容量规则实施 Plan

## 1. 需求明确

### 1.1 需求对齐
本篇对应 `AutoDoc/DesignPlan/2026.11.01/unit-bonus-loadout-system.md`，验收方式为流程log验收；ART-01 由主代理检视真实资产编排。普通生产名单按玩家隔离，排除英雄及召唤物；兵种容量默认由需求 Tier 决定，配置优先且新局冻结。来源一建筑一目标，同类别最多一个，升级替换原来源，失去即释放，不建立物品库存或卸装操作。开工与确认均保障所有在建及已完工待确认来源可完成分配。

外围数值与地图改动归外围据点篇，静态页面/条目/交互表现归界面篇，三阵营完整建筑和动画归建筑篇。此篇提供它们共用的规则、状态、指令、强制操作门槛及图标。四篇在各自 a-d 后合并验收。

## 2. 数据部分

### 2.1 涉及数据概览
长期状态仍归 `CrownBattleComponent.State`，不新增平行模型；加成目标直接保存在其 Buildings 中，来源属性由既有 AttributeSources 接入生产及战斗。派生待选队列按 ActiveMap.Buildings 顺序读取，不另存队列。静态 CSV 仍归 Crown 数据组，地图菜单仍是地图实例配置。

### 2.2 原有数据类改动

| 类 | 字段与职责 |
| --- | --- |
| CrownUnitCsvData | BonusCapacity，-1 默认（Tier=3 为3，其余2），非负值逐兵种覆盖；CSV 增列并校验范围 |
| CrownArmyState | BonusCapacities：开局按本阵营普通名单冻结 UnitId/Capacity 记录；不受升本、重载配置影响 |
| CrownBuildingState | AssignedBonusUnitId：本建筑所选普通兵种，空值表示未选择；未完工无来源 |
| CrownSettlementMenuDefinition | BonusKind（None/Recruitment/Attack/Health/Armor），默认 None 兼容所有既有地图与菜单 |
| CrownActionKind/CrownAction | 追加 AssignUnitBonus 指令，以 Building/RecruitId 为建筑和兵种；保留现有枚举值 |
| ECrownAttackTag/CrownAttackCsvData | 添加 Skill 上下文标签与 EffectiveTags，限定普通攻击来源；默认旧配置不变 |

## 3. 游戏逻辑部分

### 3.1 涉及逻辑概览
规则统一由 `CrownUnitBonusRules` 读取 ECS BattleState 及 DataApi：名单/冻结容量/已用槽/待选/禁用原因/可行分配/确认一次。容量可行性使用类别到兵种的有容量流：每类需求为全部未分配来源数量，每个“类别→兵种”边容量1，兵种到汇点为剩余容量；已装同类移除相应边。确认候选时预占该兵种一格并剔除同类，再检查剩余需求；开工时新增需求。只纳入已解锁普通兵种，不锁死未来具体目标。

### 3.2 原有逻辑类改动

| 类 | 改动 |
| --- | --- |
| CrownStages.BattleLoad | 建立军队后初始化本局容量快照 |
| CrownSettlementConstructionRules | Problems 在一阶新来源付款前检查可行性；升级不新增需求；完工可形成待选，原目标升级原位更新 |
| CrownSettlementEffectRules | 保留 TaskApi CrownAttributeSourceSet 与 ReplacePermanentSources；BonusKind=None 沿用既有来源；加成菜单仅在有目标时收集来源，UnitId 限定目标，攻击排除 Healing/Skill；校验期望来源与实际一致 |
| CrownSettlementConstructionRules.Clear | 正式移除来源后清空目标及建设关系，旧来源不遗留 |
| CrownActionRules | 强制待选时只允许当前建筑合法 AssignUnitBonus；重复/越权/非法候选返回原因；走现有动作 Revision、History 与事件流程 |
| CrownActionScheduling | 待选时拒绝普通指令启动，允许确认指令在演出/移动结束后开始；保留旧演出完成能力 |
| CrownAiPlanner | 正式决策前为当前 AI 玩家返回稳定顺序的合法确认指令，不替本地玩家选择；用同一规则检验 |
| CrownAttackProfile / CrownUnitStats / CrownAttributeRules.Attacks | 属性查询使用真实攻击上下文；技能独立伤害及引用普通伤害的技能均排除本来源；治疗、次数、射程保持既有规则 |
| CrownTaskInputs（CrownTaskResponses.cs） | 扩展 ValidateAttackTags 的已知位集，HasMatchingAttack/MatchesAttack 使用 EffectiveTags；不修改 Task 节点或图；更新攻击标签现状说明并回归已有五类标签 |

新增加成名、类别说明、强制选择提示及禁用原因统一以 `CROWN_BONUS_*` 稳定键写入 `Assets/Resources/Crown/Localization/Loc_zh_CN.csv`，规则通过 LocApi 返回文字；界面篇复用这些键。若已有其他语言配置则同步相应键。Skill 是属性计算上下文，不作为新玩家可见攻击标签；现有标签说明继续显示原 Tags。

## 4. 美术部分

### 4.1 资产完整性检查

| 资产组 | 真实候选 | 结论及处理 |
| --- | --- | --- |
| 面板、槽位底板 | Assets/Resources/Crown/Art/UI/Crown_UI_Panel.png、Crown_UI_Parchment.png、Crown_UI_PrimaryButton.png | 已有，沿 UI-STYLE-001 直接复用；布局在界面篇静态 Prefab 实现 |
| 空槽 | Assets/Resources/Crown/Art/UI/Crown_Icon_Plus.png | 已有，采用中性灰乘色，与绿色生命十字区分 |
| 四类简约图标 | Assets/Resources/Crown/Art/Technology/ 中科技图标及原型 bonus-icons-and-capacity.png | 科技图语义多为复合对象，不直接挪用；新增单主体号角、单剑、绿十字、胸甲，保留原型轮廓与绘画质感 |

### 4.2 新增美术资产

| 资产 | 规格、用途、路径 |
| --- | --- |
| 四类共用图标 | 透明 PNG，256×256 以上母版、主体安全区一致；无数字、等级、锁、勾、底框。Assets/Resources/Crown/Art/UnitBonus/Crown_Bonus_{Recruitment,Attack,Health,Armor}.png；同一主体跨等级复用，等级数值外置。遵循 imagegen，实际导入及资源索引由 Unity/既有工具处理 |

## 5. GameStage 部分

### 5.1 修改已有加载项
BattleLoad 初始化容量，归属已有 Crown Battle Stage。不新增 System、UiScene、LoadItem 或生命周期。界面篇将页面纳入既有 Crown UiScene 配置源及导出。

## 6. 通用函数与枚举
`CrownUnitBonusRules` 是业务规则入口，不访问框架内部管理器。`ECrownUnitBonusKind` 放在已有菜单配置文件。实际链路：建筑完工/确认 → 来源限定目标 → 既有属性来源 Task 与征召/攻击管线。

## 7. 实现顺序
1. 修改 BattleState/动作数据，加入唯一目标与本局容量快照。
2. 增加 CSV 单兵种容量与菜单类别，保持旧配置默认行为。
3. 实现 CrownUnitBonusRules 名单、可行流、原因、确认与共用查询；复用现有属性来源 Task。
4. 接入建设、清理、普通动作门槛、AI 及攻击上下文，核验编译。
5. 制作导入四类图标并检查小尺寸主体与透明边缘。
6. 接入 BattleLoad 初始化，核验已有场景/科技/征召边界。
7. 同步两语言表 Assets/Resources/Crown/Localization/Loc_{zh_CN,en_US}.csv 的 CROWN_BONUS_* 键；同步 AutoDoc/Program/Gameplay/unit-bonus.md、AutoDoc/Design/unit-bonus.md、AutoDoc/Art/UI/unit-bonus/unit-bonus.md 与 AutoDoc/Art/UI/ui-art-overview.md，只记录已实现现状。

## 8. Todo
- [x] 1. 修改 BattleState/动作数据，加入唯一目标与本局容量快照。
- [x] 2. 增加 CSV 单兵种容量与菜单类别，保持旧配置默认行为。
- [x] 3. 实现 CrownUnitBonusRules 名单、可行流、原因、确认与共用查询；复用现有属性来源 Task。
- [x] 4. 接入建设、清理、普通动作门槛、AI 及攻击上下文，核验编译。
- [x] 5. 制作导入四类图标并检查小尺寸主体与透明边缘。
- [x] 6. 接入 BattleLoad 初始化，核验已有场景/科技/征召边界。
- [x] 7. 同步两语言表 Assets/Resources/Crown/Localization/Loc_{zh_CN,en_US}.csv 的 CROWN_BONUS_* 键；同步 AutoDoc/Program/Gameplay/unit-bonus.md、AutoDoc/Design/unit-bonus.md、AutoDoc/Art/UI/unit-bonus/unit-bonus.md 与 AutoDoc/Art/UI/ui-art-overview.md，只记录已实现现状。

## 9. 验收覆盖

### 9.1 美术资产验收覆盖
| 原编号 | 主干 | case、落点与通过条件 | 方法 |
| --- | --- | --- | --- |
| ART-01 | 是 | A-BONUS-ICONS：四类 UnitBonus PNG、UI 共享槽底/灰加号与界面篇 Prefab 槽位/外置等级文字；单主体、绿十字与空槽区别，实际容量非固定三格 | 主代理检查真实图标、引用、布局与跨等级状态，不以文件存在判通过；与 FUNC-01/09 关联 |

### 9.2 程序功能验收覆盖
全部编号属于本篇路径下的主干，均为主代理流程log验收。

| 原编号 | case | 功能落点与验证 |
| --- | --- | --- |
| FUNC-01 | F-CAPACITY | 冻结容量：查看一本/二本2格、三本3格；升总部不改变旧兵种；在另一对局改容量并核对显示与判定，后恢复配置 |
| FUNC-02、03 | F-ASSIGN | 同类双来源：重复目标拒绝、合法第二兵种成功；重复确认不增加来源，双属性只占1格 |
| FUNC-04、10 | F-OWNERSHIP | 同名/共享兵种、两玩家及 AI、在场/新征召/全灭再征召；只影响拥有者目标，英雄召唤排除，AI 合法确认无敌方 UI |
| FUNC-05 | F-ATTACK | 单独查看各普通伤害攻击及实际攻击输出，一二阶分别下限+1上限+2/+4；治疗和技能专属伤害不变、次数不变；包含引用普通攻击的技能回归 |
| FUNC-06 | F-PRICE | 既有折扣叠加后预览、资源不足、付款、已付款订单一致，补给/科技/建设费用不变、零费用不负 |
| FUNC-07、08 | F-TRANSITION | 受伤单位装配、升级、易主，HP不治疗、仅上限下降钳制；护甲升级替换并保留其他来源；失去释放槽、重占重新建设 |
| FUNC-09 | F-RESERVATION | 小容量候选及同异类同时在建：总空格足够但同类无法分配拒绝，破坏后续方案候选拒绝，升级不需新槽；取消施工解除需求 |

### 9.3 正式入口与合并安排
复用 `Assets/Resources/Editor/CrownBattleStageEntry.asset`（HighLevelWar.Editor.CrownBattleStageEntryAsset）的 Startup 参数，使用 `GameStageEntryLauncher.Start`；四篇各自 a-d 后，在安塞列岛一个主局共享建设/确认/征召/升级/易主/AI操作链与日志，容量配置变更需第二局。正式趟次、输入、回归、原编号与证据路径在清单 e 门槛确定。资产编排检视不额外进入游戏截图；用户要求的原画对照结合已运行 UI 与布局检视完成。临时轻量操作脚本调用正式动作入口，不复制规则，不建立测试框架，结束删除临时源码与测试附属文件（.meta交 Unity 管理）。

既有关键回归：普通经济建筑与总部无待选；非加成地图菜单来源保持原全体过滤语义；科技其他属性来源不被撤销；治疗及技能来源不变化；征召预览/支付/补给和已经支付订单保持同一规则。框架必要补充仅为既有攻击上下文标签，不引入平行攻击结算。

## 10. 审查与交付记录
一次独立Plan审查成立项已关闭，初始代码round-1通过；A0/G1/G2主代理正式验收通过，已形成同名Review并更新Completed。Git仓库缺失，用户已明确本次仅交付工作区、无需Git提交，Git收尾不适用；全批交付见任务报告。

### 独立 Plan 审查处理（一次）
独立结论“不通过”，主代理已修正全部成立项后复核通过：补入 CrownTaskInputs 标签白名单/匹配和技能引用普通攻击的上下文；两语言表 CROWN_BONUS_* 键；精确 StageGroup 入口及三类现状文档路径。追加排队普通指令/SequentialIntent 不得卡住确认的调度回归。原始意见见 AutoDoc/Temp/unit-bonus-loadout-system-plan-review.md。无未解决实施硬阻塞，不重复调用 Plan reviewer。

### c 实施证据
已按数据/配置/规则/接入/图标/加载/文档落地。CrownBattleLog 为确认指令提供本地化动作名；CrownRuleDiagnostics 的既有建筑快照增加 assignedBonusUnitId，复用原日志开关与生命周期，不增加测试系统。两语言表已补齐键。开发探针15项通过并删除；既有攻击说明、59项反击和77项攻击数据检查通过。正式流程log及ART编排仍待其他三篇a-d后合并，不将这些开发检查当作验收。
