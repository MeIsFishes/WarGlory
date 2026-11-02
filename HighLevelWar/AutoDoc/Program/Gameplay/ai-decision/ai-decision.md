# AI 决策

## 1. 核心数据来源

### 1.1 Component

`CrownArmyState.Ai.AiCheatApplied` 保存本局开局作弊已处理标记；`VillageIncomeSources` 保存带稳定来源 ID 的普通据点持久收益修正，二者随军队快照保存。男爵的兵种减费沿原 `AttributeSources` 保存，不注册已完成科技。重开生成新军队，重新应用开局配置；恢复已有快照不重复叠加。

`CrownAiPlanState` 随军队快照序列化；`ReserveFood/ReserveGold` 表示真实库存内累计保护的科技资金，`BudgetTurn` 标记最近处理储蓄的己方回合，恢复同回合快照不会再次划入。发展目标选择与资金累计互不依赖，不另建库存或目标资金账本。

`CrownBattleComponent.State` 持有单局战场、导航缓存与派生 `FrontTopology`；其中 `MarchRoutes` 按观察者和有向据点对缓存污染后的替代路线，`MarchOwnershipRevisions` 记录对应已知归属版本。`CrownArmyState.Ai.AiPlan` 是发展目标、粮金储备及评分记录的权威来源；`AiCampaign.Operations` 保存军事批次、来源、最终目标、各路线、人口及规划随机记忆。`AiCampaign.FormationPopulation` 是不序列化的编制人口缓存，由角色对象、当前时代、永久属性投影及扩编概率判定有效；新对局或恢复后按需重建。原小队 `FormationSlots` 保存定位、可选标记及实际成员或付费订单绑定，`Members` 保存对应兵员名单，路线通过小队 ID 关联；`ExpansionClosed` 与 `FormationRandom` 保存扩编终止结果和独立抽样状态。建筑 `AiMobilizationId` 关联生产订单，槽位的 `ProducerId` 指向具体建筑；具体兵种数组由已绑定槽位派生，不能作为未填定位的名额来源。单位 `Strategy` 保存职责、批次关联、独立路点游标和替代终点。既有批次、成员和最终目标是长期权威状态。

前线使用观察者的建筑归属记忆，隐藏易主不直接改变该玩家的军事目标。`OwnershipRevision` 分别记录真实归属变化及观察者获知变化；前线派生结果不复制真实隐藏归属。长期状态不放入池化 TaskContext，也不跨对局保存。

每个筹备批次的 `ProductionBuildings` 是生产支援绑定的权威来源，`ProductionAssigned` 区分尚未初始化的旧状态与已经判定的结果，二者随军队快照保存。只有仍有训练或扩编需求的筹备批次占用来源与生产据点；生产入口只从绑定列表中枚举。编制的可生产性按兵种的大本营解锁与据点RecruitmentEnabled判定，不比较据点等级和兵种等级。编制已填齐或已付费且扩编关闭后，在原 Maintain 中释放绑定，不等待所有成员实际走到来源。出征、完成、失效及非活动批次维护也释放绑定；后继批次可复用相同来源和路线。旧快照沿同一生命周期初始化，不新建独立生产分配账本。

### 1.2 Csv和ScriptableObject配置项

| 配置 | 作用 |
| --- | --- |
| `CrownAiRoleCsvData` | 角色索引、显示文本/头像、启用与排序、入口 `JsonKey`，以及可选开局 `CheatTask/CheatBlackboard`；日常决策参数保存在关联 JSON |
| 角色入口 JSON / `CrownAiRoleData` | `Core` 保存行为覆盖、发展与紧急防守评分、每己方回合科技资金划入配置、类型化参数；关联兵种、战线、编制、战术与研发 JSON |
| 战线 JSON / `CrownAiFrontPolicyData` | 战略移动、污染、集结、防守预留、出征资格、独立抽样及评分图引用 |
| 编制 JSON / `CrownAiSquadData` | 稳定模板 ID；`Base` 与 `Optional` 以任意字符串定位为键、数量为值，后者是额外数量，上限为两者相加；模板另设用途、资格及行为图 |
| 兵种 JSON / `CrownAiRosterData` | `Units` 保存可用兵种、多个字符串定位、RecruitBias、GoldBonus、EnemyInfantryBonus/EnemyInfantryThreshold 与 RecruitScoreTask；`Positions` 将定位映射到战术职责，另设扩编继续概率、人口预警比例和温度 |
| `CrownTechnologyCsvData` | 单项科技的正式费用、资格与效果；AI 研发评分引用已迁入研发 JSON |
| 研发 JSON / `CrownAiResearchDocument` | 角色研发顺序、逐科技 Priorities、评分覆盖及共享科技评分引用 |
| 战术 JSON / `CrownAiTacticsDocument` | `Orders` 配置编队指令评分；`Units` 配置攻击/位置评分与参数；`Behaviors` 保存默认行为、赶路和赶路后攻击图，角色可覆盖共享记录 |
| `CrownUnitCsvData` | 正式兵种属性；AI 行为图和战术参数已经移入 JSON |
| `CrownRulesData/CrownMapCatalogData` | 正式经济、战斗、移动与地图占地 |

角色 CSV 的 `ReadLine` 沿 `ResourceApi` 资源 key 加载并校验完整 JSON 图，随后经 `DataApi` 发布普通 AI 数据；运行时和隔离验证使用同一入口。每次行动只读取已经加载的对象，不解析 JSON。加载拒绝缺失资源、跨角色入口、重复 ID/属性、未知字段、错误类型及非法数值，Task 图仍沿原项目转换和加载流程维护。

`CheatTask` 使用不带路径或扩展名的 Task key，空值表示无作弊；`CheatBlackboard` 沿标准 TaskBlackboardInjection 解析，不建立额外注入格式。执政官引用 AiConsulStartCheat，男爵引用 AiBaronStartCheat，镇长留空。首次初始化在完整科技预设之后、单位生成和首次回合之前执行 Complete 模式，Context 的 State/Player 指向本人，SourceId 使用 ai-cheat 角色身份；只对 RoleAi 执行，成功后设置已处理标记，失败中止加载。

执政官图登记普通据点持久收益来源，正式 BuildingIncome 与本人 KnownBuildingIncome 在原科技和建设收益合并后应用，再按原统一取整函数求值；收益预测和实际结算复用同一入口，不向其他观察者读取隐藏来源。同名来源替换，覆盖未来取得的普通据点；大本营排除。男爵图复用永久单位属性登记，按精确兵种 ID 筛选骑士，招募资格、费用投影及实际扣款读取同一有效属性。关键入口：`CrownSetupRules.ApplyAiCheat`、`CrownEconomyRules.SetVillageIncomeSource`、`CrownEconomyRules.BuildingIncome`。

当前角色编制 JSON 的 `Templates` 只保留启用模板，已停用编队不保留为空壳条目；可用兵种仍由独立兵种 JSON 决定。

当前配置目录如下，文件名同时是去扩展名后的唯一资源 key：

```text
Assets/Resources/Crown/AI/
  republic-mayor/
    CrownAi_republic_mayor.json
    CrownAi_republic_mayor_front.json
    CrownAi_republic_mayor_formations.json
    CrownAi_republic_mayor_tactics.json
    CrownAi_republic_mayor_research.json
    CrownAi_republic_mayor_roster.json
  republic-consul/
    CrownAi_republic_consul.json
    CrownAi_republic_consul_front.json
    CrownAi_republic_consul_formations.json
    CrownAi_republic_consul_tactics.json
    CrownAi_republic_consul_research.json
    CrownAi_republic_consul_roster.json
  empire-baron/
    CrownAi_empire_baron.json
    CrownAi_empire_baron_front.json
    CrownAi_empire_baron_formations.json
    CrownAi_empire_baron_tactics.json
    CrownAi_empire_baron_research.json
    CrownAi_empire_baron_roster.json
  shared/
    CrownAi_shared_tactics.json
    CrownAi_shared_research.json
```

入口的 `RoleId` 必须匹配角色 CSV，`Core.UnitBehaviors` 按兵种 ID 指定行为覆盖。`RosterKey/FrontPolicyKey/SquadsKey/TacticsKey/ResearchKey` 关联同一入口前缀的子文件；关联采用资源 key，不使用文件路径。研发文件的 `Technologies` 保存有序科技名单，`ScoreOverrides` 按科技 ID 覆盖共享评分图，`Priorities` 按科技 ID 提供有限非负优先级。`Core.UpgradeTechnologyTargets` 按当前时代定义期望的已研科技数量，实际要求不超过该时代角色名单内的正式科技数。兵种文件的 `Units[].UnitId/Positions/RecruitBias/GoldBonus/RecruitScoreTask` 关联正式兵种、定位、角色自主基础分、黄金奖励及普通/应急共用的候选评分图。RecruitBias 要求有限，GoldBonus 要求有限非负。编制的 `Base/Optional` 不指定具体兵种，`Enabled` 控制模板是否参与规划；未知基础定位或基础定位没有候选兵种时拒绝加载。没有当前时代可用兵种的可选定位在本次扩编中跳过。

战术文件的 `SharedKey` 可以引用明确命名的共享战术文档，角色自己的 `Orders/Units/Behaviors` 记录按指令或兵种 ID 覆盖对应共享项；不支持多层继承。行为记录也保留未配置完整战术评分的单位，不因此增加它们的 AI 使用资格。不同角色加载得到独立对象，覆盖不会改写共享文件或其他角色。`Parameters` 按 `Int/Long/Float/Double/Bool/String` 分组使用 JSON 对象表达键值，经既有 Task 黑板注入解析器建立运行数据；跨类型重复键和非有限浮点数会被拒绝。修改源 JSON 后需重新加载配置，新增资源使用既有 Resources 索引导出入口更新索引。

## 2. 逻辑驱动

男爵以 `empire-baron` 注册为帝国角色，名册限定 `Empire_PeasantLevy`、`Empire_Archer`、`Empire_ScoutCavalry`、`Empire_Knight`。农兵、斥候骑兵和骑士共享前排定位，弓箭手承担后排。斥候骑兵通过名册 `MaxRecruitTier` 限制新订单的主城时代，骑士解锁时代停止新生产；不删除既有兵员、不取消已付款订单，仍可按前排定位补员。中立前排巡队沿用 `baron-neutral-patrol`，中立后排巡队为 `baron-neutral-archer`，分别使用独行定位且 Optional 为空；两者使用模板 ScoreBias 表达静态偏好，前排较高，实际概率继续合并动态因素并由模板 Softmax 决定。农兵战线、弓兵支援与骑士突击保留最低搭配与可选扩编，基础前排不要求骑士。骑士按正式时代与生产点资格解锁，未解锁或黄金不足时农兵仍可填补共享前排。名册的自主基础分与骑士黄金奖励由 `AiBaronRecruitScore` 累加，黄金资格沿既有 `Recruit.Fact.GoldAffordable`，使用扣除科技保护资金后的可支配库存。

`CrownAiRosterEntry.MaxRecruitTier` 是角色兵种新订单的主城时代上限，省略时覆盖全部正式时代，加载时校验合法时代范围。`CrownAiRecruitment.Allowed` 继续只检查角色名单，出生替换和既有成员资格不受停产影响；`CanRecruit` 补充当前主城时代上限校验。`CrownEconomyRules.RecruitProblems/Recruit` 在 RoleAi 控制下统一应用该资格，普通补员、扩编、应急生产和正式下单均不能越过停产门槛；人类玩家不受角色停产配置限制。编制最低人口、岗位人口区间和生产支援资格沿同一资格排除停产候选，现有成员匹配仍沿 `Fits`。

`CrownAiSquadData.ScoreBias` 为有限的模板静态评分增量，省略时保持中性。共享 `TemplateAvailability` 在预评估和最终抽样前覆写 `Front.Fact.TemplateScoreBias`，`AiFrontTemplateScore` 通过现有数值节点累加并记录 `template_preference`；模板偏好不参与兵种征募评分，也不修改随机算法。相同其他因素下的相对概率由分差与 `TemplateTemperature` 共同决定，现有兵员、人口、集结和候选资格仍会改变实际概率。

男爵研发名单包含适用的帝国粮金收入、近战/远程武器、步兵/骑兵护甲，以及农兵和骑士强化，不包含法师、飞行单位、牧师和攻城器械专属科技。`AiBaronTechnologyScore` 复用 `AiRepublicTechnologyScore` 的通用优先级、实际受益、费用覆盖与危机排除；该被复用图没有共和国阵营判断。骑士时代以前，净黄金收入达到角色舒适门槛时降低研究分，让既有先研究后升本的流程能够进入升本抽样；骑士时代恢复正常研究。

`AiBaronUpgradeScore` 保留科技积累、支付能力与危机排除，并按净黄金产出的舒适、丰裕门槛递增升本分；无净黄金产出时降低偏好。`upgrade_turns` 因素按 `Ai.Fact.OwnTurn × Personality.UpgradeTurnScale` 追加回合推进加分，沿现有数值与日志节点记录分差；每次候选评分清零后重新计算，不跨决策累积，危机排除仍最后覆盖分数。角色门槛、加分、扣分与倍率统一由入口 `Core.Parameters.Double` 的 `Personality.Gold* / Upgrade* / ResearchBeforeKnightsPenalty` 提供；`UpgradeTechnologyTargets` 表达当前时代的积累期望。发展事实使用正式下回合预测，扣除维护及修复，库存不冒充黄金生产。男爵仍使用原分层入口、战线图、共享预算图与单位战术，没有角色专属业务代码。

### 2.1 System

`CrownAiSystem` 请求行动，`CrownBattleSystem` 调用正式规则结算。战线模块为无状态业务入口，权威数据均由战局托管。

`CrownAiSystem.TickPlanning` 在现有行动播放期间通过 `CrownAiPlanner.Next(CrownBattleComponent)` 提前计算并保存单个待发起结果，按发起间隔提交原命令队列。准备结果由战局 Revision、调度版本、当前玩家与己方回合共同约束；状态变化后重算。`BuildUnitActions` 按单位 ID 顺序扫描未行动者，运行原单位行为树；已排队或播放中的单位直接跳过，结果与共用 `CrownActionScheduling.CanStart` 冲突时舍弃并继续后面的单位。诊断模式仍可遍历记录全部候选。战斗随机数和行动消费只由正式提交推进，不因被舍弃的战术结果改变。

被冲突暂缓的单位 ID 进入 `CrownBattleComponent.AiDeferredUnits`，不保存旧目标、路径或整份动作，也不设置单位的 Acted/Moved。后续无关动作造成 Revision 或调度版本变化时，这些单位在行为树运行前跳过，避免提前重新抽成移动或待机。当前存在已排命令、移动、表现轨道或 Presenting 状态时，原地结束行动的 Wait 也登记暂缓；有实际路径的独立移动仍可安排。

空闲状态下的原地 Wait 也不会立即成为最终候选：`BuildUnitActions` 将首个无路径 Wait 保存在当前查询的 `idleFallback`，继续扫描其他单位。发现可安排的攻击、治疗、技能或有实际路径的移动时优先返回；只有全军扫描后仍无非待机候选，才采用该 fallback。它不进入命令队列、不消耗行动、不新增长期状态。后续友军行动改变战局后，沿下一次正常规划重新计算；没有实际行动可执行时仍能通过待机正常结束回合。该选择顺序同时用于带表现调度的运行时入口和纯规则入口，该候选顺序不改写单位战术评分。

`TargetFacts` 每次目标或赶路后攻击评分前，根据目标占地与行动方已知据点归属发布 `Tactics.Fact.AssaultingSettlement` 和 `FatalCounterPenalty`。后者选择共享兵种参数中的普通或攻坚额外扣分；当前各兵种目标图及赶路后图在预估无法存活时使用 Add 累加，牧师也保留其他已累计因素。未知、自有及盟友据点使用普通扣分；不改变真实反击和行动资格。

`CrownAiPlanner.Next` 在场上所有已安排行动结算完毕后清除暂缓集合，再调用原决策入口重新选择。目标存活时可再次攻击，目标死亡或局面改变时按新状态选择其他目标或行动，不复用被舍弃的结果。`AiDeferredPlayer/AiDeferredTurn` 限定所属玩家和己方回合，切换后旧集合失效；组件回收时同时清理。该集合只表达 AI 调度延期，不是已排队标记，不改变真人与 AI 共用的正式攻击资格。

共用 `CrownMovementRules.TryStart` 在发起时提交规则移动，AI 下一次 Context 观察的是终点位置、更新后的移动消耗和沿途路点；动画保留原点与路径独立播放。目标占用查询直接使用权威单位最终占地，不另建 AI 终点预约表；动画结束不再产生第二次移动提交。既有冲突暂缓仍按共用活动参与者规则处理。

`CrownBattleComponent` 保存 `AiActionDelay`、单调时钟截止值 `AiActionNotBefore`、`AiPreparedAction` 及其版本标记，随组件回收清理。运行时以提交后的真实时间作为间隔起点，较慢的预计算不会提前消耗新指令的等待时间。移动和行动播放登记变化会更新 `SchedulingVersion`；无可发起结果时等待这个版本或战局版本变化，不逐帧重复全军计算。活动行动期间只计算单位战术，战略维护与发展支付沿空闲时的原入口处理。无可用单位且仍有移动或攻击播放时，不提前结束回合。真人和 AI 共用冲突检查、命令提交与战斗结算，调度状态不写入科技、军队预算或长期任务。

#### 2.1.1 重要的System顺序依赖

`CrownProjectileSystem` 推进各行动播放记录，`CrownBattleSystem` 推进独立移动并提交可开始的命令，`CrownAiSystem` 随后准备后续结果。真实行动结算、归属和可见性仍逐命令在主线程完成，播放可以重叠；空闲时再沿原生命周期维护前线与批次。StageGroupReady 前等待加载完成；生产、部署、移动、攻击和占领继续使用原正式入口。

研发与升本沿 `CrownAiFiveLayers.Development` 输出单一待支付目标。已支付研究从 CrownArmyState.Progression.Research 识别，避免重复预留与支付；研发候选和正式提交不受主城生产/升本订单或本回合征召额度限制，升本仍保留这些限制。每位玩家的研究队列独立，已有研究时不提交新研究。共和国两角色当前研发名单覆盖新科技树中适用的共和国武器、护甲、经济与本角色专属强化；`AiRepublicTechnologyScore` 以角色 Priorities、实际受益比例和净收入覆盖能力评分，无受益或危机时排除。村庄受益预览同时检查倍率与固定收益增量，每座村庄重置预览输出。

升本发布 CompletedTechnologies、CompletedCurrentTierTechnologies、RequiredCurrentTierTechnologies，仅统计角色允许且同阵营、非占位、已开放时代的科技。角色升级图分别累加总科技和当前时代科技，再按本时代积累不足扣分，并保留支付能力和危机资格。取消单凭部队规模与回合推高升本的旧因素；MaxBaseTier 仍硬性限制镇长的升级范围。科技资金及直接使用总库存的支付规则保持同一入口。

科技资金在己方回合结算与研发、升本完成后统一处理，决策阶段复用同一带回合标记的入口。角色仍有允许的主城升级或研发名单内、非占位、同阵营且在角色最高时代内的未完成科技时，按 `Core.TechnologyFundFoodPerTurn/TechnologyFundGoldPerTurn` 从未预留的真实库存中划入；不足时只存实际可用部分，不产生欠款补存。目标变化、尚未选目标或紧急状态均不释放资金。角色科技范围完成或失去主城时释放余额；实际库存因正式结算下降时，余额不能超过真实库存。

发展动作按总库存判断支付能力，不要求科技资金覆盖费用。正式研发和升本扣除真实库存后，再扣减已使用的保护余额，超出余额的部分直接使用普通库存；清空订单沿用现有不退款行为。同回合支付后不会重新储蓄。普通编队与应急征兵共用可支配资源入口，正式 AI 征兵查询和付款也强制扣除科技资金；非 AI 玩家继续使用完整库存。

关键入口：`CrownEconomyRules.BeginTurn`、`CrownAiFiveLayers.ReserveDevelopment/RecruitResources`、`CrownAiFiveLayers.PaidDevelopment`。

### 2.2 StageListener

当前无专用 StageListener。

### 2.3 关联Task启动入口

开局作弊由角色 CSV 的 CheatTask 选择独立即时图，绑定既有 TaskContextCrownTechnology，使用 CheatBlackboard 注入参数。它们从战局初始化调用，不是日常 AiFiveLayerDecision 的子图；Context 在同步运行结束后归还原对象池。

`CrownAiPlanner.Next` 从已加载的角色 JSON 核心数据读取 `GrandStrategyTask`，当前入口为 `AiFiveLayerDecision`，绑定 `TaskContextCrownAi`。军事位置调用战线 JSON 的 `PlanningTask`；其 Candidates、Commit 两节点分别产生与原子提交提案。价值、目标、来源、生产支援、路数、模板和出征资格图由战线 JSON 引用。`SourceTask/ProductionSupportTask` 分别引用来源与生产支援评分图，独立温度由类型化策略字段保存；因素参数继续经 Parameters.Double 注入。

`TaskContextCrownUnit` 负责单单位选择；逐兵种 TargetTask/PositionTask 及赶路后攻击评分复用共享机会攻击和战线位置因素。评分产生解释记录，概率日志是实际裁剪、归一化后的抽选概率。

攻击收益事实在 `CrownAiSystem.PlanUnitTactics` 的目标与位置评分前发布：`DamageFraction = clamp(主目标期望损耗 / (当前生命 + 护盾 + 临时护盾), 0, 1)`，`TargetValue` 复用 `CrownCombatPowerRules.Evaluate` 的完整单位战斗价值，`EffectivePower = TargetValue × DamageFraction`。正式攻击预览提供普通攻击损耗，散射单独记录主目标期望损耗，原 `Damage` 继续记录群体总期望损耗。治疗的损耗比例与有效价值均为零；`TargetPower` 保留当前状态战力语义。比例和有效价值的权重来自共享战术 JSON。`AiAttackOpportunityFactors` 追加比例因素，既有目标价值因素使用新收益事实；牧师独立目标图分别累计这两项，保留原治疗及补刀策略。目标阶段以现有 Softmax 保留全部合格候选的概率质量，其他阶段沿用各自裁剪方式。合法性及原有硬排除仍有效。

### 2.4 调用链路梳理

加载期以正式导航数据构建有向据点连接图，军事规划按已知归属维护前线、集结及进攻批次，单位行动最终提交经过正式校验的 B* 路径。

关键入口：`CrownStages.PrepareFrontTopology`、`CrownFrontOperations`、`CrownAiSystem.PlanUnitTactics`。

静态图固定按单格步行规则记录所有有向据点对，保留不可达结果。不枚举角色可用兵种或阵营起始单位，不按移动方式、地形豁免和体型重复构图。配置中的 `StrategicUnits` 及其名册校验已经移除；图连接、相邻关系与行军缓存键不再携带模板标识。A* 支持多端点和查询期进入费用；污染只影响本次 G，不修改基础通行缓存。经过其他据点附近时验证连接通路，再派生相邻关系。仅归属变化不重跑静态构图。完整建设菜单的升级潜力同时受互斥组、路线槽位和建设额度约束。

军团战略路线启用九格平均成本：`CrownNavigationCache.ArmyCosts9`仅按步行规则及阻挡倍率预烘焙3×3通行费用分子，分母固定为9。不可通行的中心仍不可通行；阻挡或地图外邻格以步行最大通行费乘策略倍率计入阻力。A*的G与启发式下界统一使用整数九倍单位，避免逐格舍入；普通单位移动和B*继续按实际通行费。静态前线策略共享此模式与倍率，地图地形/据点占地变更使成本层失效，归属变化不重烘焙。

查询期使用池化`CrownMarchRouteCosts`叠加污染。每个路径采样向曼哈顿半径内添加`PollutionCost×(radius+1-distance)`的线性梯度，相邻采样与历史尝试累积；关闭梯度的对照模式沿用平圈。动态污染通过前缀和取得同一3×3平均值，端点共享区保持无污染，缓存基础层不被修改。路线的`OriginalCost`与绕路比仍以未污染首路为基准记录实际通行费，`ArmyCost9/PollutedArmyCost9`另记军团成本分子；可选控制开关不改变正式通行资格。

`PlanningTurn` 避免在局面未出现新生产机会时重复抽样；观察到归属变化、编制生产完成释放绑定或批次出征时使该标记失效。`CrownAiFiveLayers.Plan` 在原 Ready 决策中循环执行正式规划图，直到本轮规划稳定；`Commit` 后的维护可再次释放来源，允许同一己方回合继续创建后继批次。没有按来源、目标或行军线路限制累计编队数量；仍有未完成训练需求的批次继续保持生产绑定。已有筹备不会全局跳过规划，原批次的目标、模板与基础槽位继续保留。新提案先按已知敌方前线或中立边界的目标 ID 去重评分，使用当前可行来源的最小 G 距离，避免同一目标因来源较多重复参加抽选；选定目标后，再对空闲己方前线运行独立来源图，主要比较来源到目标的 G 值及可借用兵员行程。

`SourceScore` 为新提案与筹备来源迁移共用的来源评分入口，发布 SourceG、SourceNearestG 和 SourceAssemblyTravel。最近 G 仅从本次满足通路、编制及占用资格的来源中取最小值，完整收集后再评分，不随遍历顺序改变。AiFrontSourceScore 先将最近 G 乘 SourceFarDistanceRatio 写入本次倍率上限，并将 SourceFarMinimumG 乘 InfantryPlainG 写入绝对下限，再累计原 G 与集结行程因素；来源 G 同时严格超过两者时，末尾将 Front.Score 覆盖为 SourceFarScore。SourceFarMinimumG 表示平地步兵 G 的份数，InfantryPlainG 来自正式 Plain/Foot 通行成本。等于任一阈值均保留原分数；零最近 G 仍须满足绝对下限。生产支援评分不使用此远距覆盖。

`CrownAiPlanner.Distances` 直接请求固定的单格 Foot 地形规则；原先从阵营 StartingUnitId 选取并验证兵种的辅助入口已经删除。`Distances`、据点 G、旧战略点及生产/侦察比较、模板与来源集结、职责进度和防线/医疗/支援候选的 G 评价均使用固定步行规则。源点反向场用于正向候选行程时，InfantryTravelG 以目的格成本减起点格成本校正方向；复用已有静态导航，不建第二套距离缓存。射程半径、实际可行动集合、物理通路资格与预算仍按正式单位属性检查，几何格距不改称 G。

来源确定后，逐己方可训练据点比较生产支援与不产兵。距离接近度以本次集结点到各生产据点的正式 G 值按最小/最大范围归一化，距离相同时取最高接近度；图中累计配置的最低距离分与接近度范围，再对前线、已分配据点分别计算惩罚。不产兵使用独立配置基础分。评分及实际抽选概率记录在 operation-support；原分配仍有最终互斥校验，不能因调整评分权重而转移其他筹备战线的生产点。

模板必须满足已分配生产点的时代/定位能力及现有人口匹配资格；具体兵种、当前库存与订单出口仍在正式下单时校验。随后选择本战线路数，并继续检查剩余可兑现人口与未占用己方前线；按有限来源/目标组合循环增加批次，不再抽选总目标数量或使用旧 MaxTargets 上限。每个来源最多承担一个筹备战线，可以由不同来源重复进攻同一敌方目标。TargetCount 只保存当前持续进攻与新旧筹备目标的去重统计，用于原子提交核对；旧目标数量评分图保留为配置资产，当前角色入口不再引用。目标评分仍保留收益、已有投入、中立扩张及家门距离偏好，代码不识别验收地图的据点 ID。

全部角色的中立目标距离奖励使用 `max(0,NeutralDistanceBonus-NeutralDistanceDecay×距离格数)`，距离格数为当前可行来源的最小步兵 G 除以正式 Plain/Foot 单格成本。`CrownFrontOperations.TargetScore` 逐候选发布 `Front.Fact.NeutralDistanceReward`，`AiFrontTargetScore` 在中立条件下累加并记录 `neutral_distance`；不再计算最近中立目标，也不再使用开局回合门槛。非中立目标保留 `Distance×DistanceWeight`，中立目标不叠加该旧距离扣分。奖励参数来自各角色 front JSON，经现有黑板注入并在策略加载时检查有限且非负；超过奖励范围后距离项归零，其他收益、归属、投入和战略因素仍参与原 Softmax。

`TargetScore` 对同目标的 Attacking 批次合计己方存活成员的正式战力估算，使用当前生命、护盾和实际护甲，筹备、订单与未提交提案不计入已出征战力。已知守军战力复用同目标活动批次中 GuardObservedRevision 最新的已观察记录，不读取隐藏单位。图中在中立目标、守军已知、存在已出征战力且 `NeutralCommittedPower>=NeutralGuardPower×NeutralCommittedPowerRatio` 时，额外累加配置 `NeutralSufficientPenalty` 并记录 `neutral_force_sufficient`。先设置本候选阈值，再由可跳过不可用分支的 Parallel 承接条件因素，未达标仍正常完成其他评分。守军未知不判饱和；已知空点要有已出征兵力才扣分。两项参数来自全部角色 front JSON，分别验证有限正数与有限负数。

地图载入的 `CrownFrontTopology.Build` 直接准备全部据点目标的 `BuildingDistance` 行，每个目标只有一份步行 G 场和距离行；多格单位的实际移动仅按覆盖格最大成本即时查询三种基础层，不保留体型派生层。每行包括所有来源和自身的 G 值，AI 规划的 `GDistance` 只读取单格步兵行，前线识别与战略路线也固定使用此规则。归属刷新仅生成步行评价路线；实际成员资格仍须通过对应单位的通路校验。查询直接复用 `CrownNavigationCache` 的既有静态最短通行成本缓存，不复制第二套距离矩阵。步行距离、军团成本和静态连接沿现有地图内容目录分别保存到 `navigation.bin` 与 `front-topology.bin`；有效热读的 G 与 A* 搜索均为零。归属改变只影响前线、支援分配和绕行路线；地形/导航配置失效仍由既有导航生命周期处理。

`RefreshFronts` 在首次需要路线、恢复后的缓存为空或观察者获知据点归属变化时调用 `RefreshMarchRoutes`，为该观察者的己方来源、已知非友方目标和步兵移动配置生成并缓存替代路线，包括不可达的空结果。`BuildMarchRoutes` 执行带军团成本和梯度污染的 A*。模板检查每个基础定位是否存在合法通行兵种，提案复制路线几何后独立保存身份、人口和游标，不能修改缓存。`OrderRoutes` 对副本复用池化 `CrownMarchRouteCosts`：叠加现有筹备路线、存活进攻成员尚在使用的剩余路线，以及同次提案先前已确认的路线，再按污染后军团成本、原始通行费和稳定格序排列。结束、全灭或已完成路点的路线不继续施加流量污染；已消耗路段不保留污染。提案在模板资格与路数选择前重排，筹备重选来源时排除自身旧路线，出击后不因新流量替换既有路径。静态拓扑与基础成本层仍按原生命周期复用；隐藏易主不绕过观察者情报。

筹备提案只确认基础定位槽位，按当前时代和路线合法兵种的最小人口预留未填缺口，不预选具体兵种或预分可选人口。空闲单位通过增广匹配独占填槽；一个多定位单位只能对应一个槽位，必要时重新匹配以腾出唯一可填的定位。匹配使用正式通行资格及静态可达集结区信息。模板评分仍统计基础可匹配人数、实际到场比例和最长集结行程。候选预评估与最终模板抽选共用 `TemplateAvailability`，逐次覆盖 `Front.Fact.IsNeutral` 和 `Front.Fact.TemplateNeutralOnly`，分别表示玩家已知目标归属及当前模板的中立占领专用标记；`AiFrontTemplateScore` 在原有因素上叠加目标适配分，并记录独立因素，不继承其他候选的归属事实。提案提交前复核版本、归属、路线、成员与人口并原子提交规划随机快照，不消耗战斗随机。中立占领专用模板沿用 `NeutralOnly` 标记表达目标适配偏好：镇长的前排/后排模板为 `mayor-neutral-village`、`mayor-neutral-archer`，执政官对应为 `consul-neutral-village`、`consul-neutral-archer`；它们沿用男爵的独行岗位编制，`Optional` 为空，出发策略为 `ImmediateWhenFull`，前排与后排的 `ScoreBias` 分别与男爵对应配置一致。各角色保留自己的行为、指令与编制评分 Task；`CrownFrontOperations.Expand` 在基础岗位补齐后因无可选项而关闭扩编。专用模板在中立目标上获得额外分数，在其他归属目标上扣分；不再按目标归属直接排除该模板。纯治疗或支援不能独立承担进攻。

每个角色的多个已启用模板共同参加模板评分与专用 Softmax，并由 `UnlockTier` 限制时代。执政官配置额外的医疗进攻模板，基础包括前排、后排与治疗定位。`EstimatePopulation` 按当前时代可用兵种预计算基础最低、基础最高和含可选成员的最高人口；预计规模使用各定位人口区间中值与逐次继续概率的有限几何和估算，不承诺实际招募兵种等概率或最终规模必然达到该值。永久属性缓存失效、角色配置重载、时代或扩编概率变化时重建；普通行动直接复用同一结果。

候选基础最低人口必须可兑现。模板先按自身解锁时代获得递增的基础价值，再比较预计规模与当前可用人口的比例，以及基础最高人口超过预算时的风险；可用人口先扣除应急预留与已确认缺口，最终抽样前再扣除其他已选目标的基础承诺。高时代编制的基础价值独立于人口成本；基础最低人口用于资格，不再重复按最低规模扣分。可选成员能够停止追加，完整可选上限不作为已承诺人口再次扣分；预计规模与基础人口风险用于偏好，不预先占满可选人口，也不代替正式训练人口资格。

`CrownFrontOperations.DefenseReserve` 按真实最大人口乘战线配置 `ReserveRatio`，取整后限制在以整个人口为单位的 `MinimumReserveSupply/MaximumReserveSupply` 内，最终不超过真实最大人口。筹备预算、普通生产与人口预警共用该预留入口；应急生产仍受正式总人口上限约束。存活占用、订单预占和已确认缺口均使用整数 Supply，目标评分的重复投入惩罚也按整个人口配置权重；比例及预计规模仍仅用于评分，不产生小数占用。

实际基础成员补齐后，按兵种 JSON 的继续概率决定追加一个可选定位或永久停止扩编；每个追加成员实际补齐后再决定下一次，不因等待生产或再次规划而重抽。抽样记录在小队独立随机状态；没有可扩定位、达到编制上限或人口预警时关闭扩编。预警线取角色人口比例与防守预留后的较低值，统计活军、订单与全军已确认但未支付的缺口；触线立即放弃未支付的可选槽位，已支付订单和基础义务继续保留。集结伤亡补齐已经确认的槽位，不因此重新打开扩编。

预备侦察在未知归属和陈旧中立记忆的边界中，全局匹配预计到达更快的空闲成员，随后按通行费用和稳定 ID 消除并列。已指派同一目标的成员继续承担观察，直接使用 B* 和推进因素，不创建旧距离场贪心路点；已知敌方目标由批次进攻处理。

编制维护和候选匹配之前，逐己方据点按已观察敌军战力、DefenseVictoryRatio 和已有局部兵力计算缺口。只借用 DefenseResponseG 范围内实际需要的闲兵，不夺取已经编入小队的成员；响应 ID 进入本次 AssemblyProtectedUnits 与 EmergencyUnitIds。旧的闲兵 Guard、Reinforce 及不再需要的 Defend 任务在匹配前清理，其他成员保持可编队资格。当前入口不自动保留本部 Guard，相关临时集合沿原 Context 生命周期清空。

当前入口为已出发小队保留其批次目标和路线引导，空闲预备成员保留未知边界侦察资格。CrownAiDefenseLine.Prepare 仅服务既有防守子图，不在当前进攻规划后追加野战岗位。

所有活动批次在新提案和训练前维护编制空缺，集结与已出征小队共用未编队活军的定位匹配。基础与已确认可选槽位仅在没有成员及 ProducerId 时吸收候选；匹配复用名册定位、路线通行、实际兵种到补入目的地的可达性和应急保护集合，同一成员只绑定一次。集结匹配以来源为目的地，出征匹配以原目标为目的地，后者通过原 SetDuty 与独立路点追赶，不重开集结或扩编。失效、完成及全灭批次沿原生命周期结束，不通过补员复活。

关键入口：`CrownFrontOperations.Maintain`、`AssignUnclaimed`、`FitMembers`。后者只更新传入小队的匹配与派生编制，不从部分待补槽位覆盖路线人口；提案提交前按完整小队计算计划人口，维护时按完整小队刷新实际存活人口，集结计划人口仍含已确认缺口。补入不新增生产订单、不重复占用补给或支付费用，已付款位置继续由正式部署入口绑定。

部署沿用仍然有效的原前线来源，只有来源退出己方前线时才按目标 G 值选择前推基点；复用 CrownFrontOperations.IsFront 的观察目录判定，不把不同来源统一改为最近来源。接敌门槛同时考虑展开中心与成员实际位置；以最近已观察玩家敌军为共同接触中心，在相同 G 范围统计双方军力，避免后方友军被计入而敌军远侧遗漏。

行军 Guide、DistanceField 与 Arrived 使用原有职责、独立路点和替代终点。实际战术候选仍通过共享战术图竞争，前线站位没有独立保持奖励。

普通招募使用真实活军和订单人口，并扣除全军防守预留及其他筹备缺口；发展粮金储备保持原权威入口。实际下单后计划缺口转为真实订单占用，不重复扣除；待生产人口按所属玩家与编队共同统计，敌方同号订单不计入本方。训练按确认的批次和路线顺序检查各筹备小队，仅枚举本批次 ProductionBuildings 内的合法生产点，并优先选择到集结点 G 值较小者。当前小队没有尚未下单的槽位，或首个未填定位没有合法候选时，以 continue 检查后续路线与批次，不结束整个生产函数。后续小队的基础和已确认可选槽位使用同一生产入口，原订单的 ProducerId 绑定继续保留；恢复生产资格后，较早小队仍优先。每次决策只返回一个正式训练行动，下次决策重读真实订单和据点使用状态，同回合可使用多个据点。全部已规划候选均不可生产时才返回空结果；生产函数本身不创建新批次。独立守军征召与进攻筹备并存，在已有完成订单部署后、发展支付和进攻招募之前检查本人的受威胁据点。防御候选的活军、订单、所有未支付筹备缺口与本次招募人口合计不得超过真实容量；此处不再扣防御预留，因而可以实际使用预留空间。

每次训练从满足第一个未填定位的角色兵种中枚举，检查时代、路线、正式生产资格、资源和人口；同时为其他已确认槽位保留空间。`CrownAiRecruitment.ScoreCandidate` 向 TaskContextCrownAi 发布名册候选事实，再运行条目的 RecruitScoreTask。镇长引用 AiMayorRecruitScore，执政官引用 AiConsulRecruitScore；两角色图和兵种分值相互独立。基础分和黄金奖励由 RecruitBias、GoldBonus 与 GoldAffordable 决定，不使用候选自身战斗力、每人口战力、粮金支付负担或库存消耗效率。候选有金币费用且可支配黄金足额时 GoldAffordable 为一，否则为零；GoldBonus 是否非零由角色条目决定。执政官仅戟兵、战锤兵、弩车有此奖励，其他兵种为零；镇长的持弩民兵和公民骑兵配置此奖励，具体分值由各自 GoldBonus 决定。可支配资源扣除发展与科技预留，支付不足仍在评分前排除。普通抽样温度来自名册，因素与概率记录在 formation-recruit；正式支付后才提交订单绑定和随机快照。旧名册通用 ScoreTask、Parameters 及 Formation.Config 权重已移除。

执政官的持剑民兵另配 EnemyInfantryBonus 和 EnemyInfantryThreshold，其他条目默认无此奖励。ScoreCandidate 汇总当前 Context.Enemies 中敌方玩家、存活且具有有限正 CombatPower 的观察记录；EnemyPower 为总战力，EnemyInfantryPower 为含 Infantry 标签的部分，EnemyInfantryShare 为二者之比，无有效敌军时为零。中立、友军和死亡记录不计入。执政官图在奖励为正、敌军总战力为正且占比达到条目阈值时叠加奖励；这使用敌方战力结构判断应对，不是给候选自身战力打分。奖励要求有限非负，阈值为有效比例；普通、可选和应急均使用同一规则，不建立额外敌情账本。

执政官 roster 不含 Shared_Falcon，正式载入时派生的 Roster、AllowedUnits 与 RecruitScoreTasks 同步排除它，因此普通定位补员、可选扩编和应急征兵均没有猎鹰候选；原 `consul-raid` 仍已移除。后排候选为弩民兵和弩车，保留各自时代与费用资格。共享猎鹰战术、正式单位与阵营兵种配置保留，可用于已有单位和玩家操作，不为猎鹰另造 AI 定位。

`RecruitDefense` 不受进攻筹备是否存在限制，同样调用 ScoreCandidate 和条目 RecruitScoreTask，使用相同角色兵种分值及黄金奖励，独立温度与候选作用域仍来自角色设置；评分前排除资源、生产、人口与时代不合法的候选，合法候选按完整评分范围抽选。选择后明确以 `PendingSquadId=0`的身份提交防守任务，正式出生沿原 AttachProduced/Assign 获得 Defend 职责，不占编队槽位。旧 AiRecruit_* 与 AiFormationRecruitScore 保留配置资产，当前角色名册均不引用；征兵入口不再发布其战力、费用负担、库存比例及资源支出事实。防御选择只保留即将提交的合法支付信息，不复用进攻的待付款编队身份；每次决策重新核对当前威胁与可用兵种。

筹备成员向来源据点集结。已知前线前移或旧集结点退为后方时，未出发批次可以从空闲前线重选来源：仍是前线的来源仅考虑 G 值更低的替代，已退为后方的来源允许移往可用前线。从缓存整体替换合法路线、递增版本，保留目标、路数、模板、成员和人口；来源或已知归属变化后重新判断生产支援。出发前检查扩编已关闭、每个定位槽位均有实际成员、实际到场且没有未部署训练订单，再执行职责与守军资格图。守军未知时显式派成员侦察并保留观察结果。出发保留已确认槽位和目标、释放来源及生产占用，并使本回合规划尝试记忆失效以检查后继批次；战损后的空位可由未编队活军补齐，来源失守和受阻不改变在途最终目标。实际已知友方占领或参战成员全灭后释放批次，未出发来源失守则结束筹备；筹备人口按当前正式属性成本复核，基础数量与已确认可选槽位不随人口价格变化重抽。

单位独立消费有序路点。实际移动逐格记录触及节点，跳过移动表现也遵守同一规则。范围无合法空位时，先区分静态不可达与已知占用，再使用完整 B* 查询选择替代终点；实际抵达后才能切点。行军查询以分配路线的走廊、端点汇合区及合法归队连接段为约束。`MarchPositions` 先保留通过正式移动力、占用、体型、路径和走廊校验的全部赶路落点，再从当前 `Guide` 向单位原点执行反向 `PathBStarQuery`，沿路径从目标侧取首个合法赶路落点作为基准。B* 返回路径不含起点，故查询目标自身先参与基准判断。目标不可作为通行起点或反向不连通时，先由正式最近可达查询得到替代起点，再执行同一反向选择；仍无结果时不产生接近奖励。

所有合法赶路落点都发布到基准格的曼哈顿距离，并以战线参数 `Front.Config.BStarApproachDecay` 的距离次幂形成归一化事实；位置图再乘 `Front.Config.BStarApproachBonus` 叠加软奖励。参数分别校验为严格介于零与一之间的衰减率和有限正奖励。该算法替代原先只奖励少数名次的累计剩余路线排序，不建立逐格后续路线费用缓存；真实游标仍只在正式移动时更新。临时距离与路径字典沿用池化生命周期，静态导航及 B* 搜索继续复用原入口。

战斗和治疗可离开行军走廊，随后从剩余路线归队。末路点完成后仍推进实际占领。集结原地奖励是软偏好；合法攻击、治疗和自卫仍可竞争。无预期反击及有利交换的因素同时用于攻击目标和实际攻击落点评分，行军落点不借用过期攻击事实；后续排除条件保持有效。

牧师目标图 `AiEmpirePriTargetScore` 和赶路后行动图 `AiPriestAfterMarchScore` 对有效治疗添加独立机会奖励。Tactics.Fact.KillMargin 为真实补刀概率减去 Tactics.Unit.FinishThreshold，图检查正差值，避免先转 float 导致阈值附近概率被舍入相等；攻击时才添加补刀奖励。取消牧师旧的叠加补刀门槛、破盾和通用机会进攻子图，其他兵种继续原规则。两种意图仍参与原 softmax，无必定补刀分支。

Edit Mode 验证复用 `CrownRulesVerification.RunAiMatchSteps` 与同步包装，使用同一正式初始化、规划和结算；`CrownFrontBatchJob` 将其按行动调度，观察器只读取实际轨迹、批次与正式战斗/占领事件，不向 AI 提供验收区域或目标。

批跑提供 `rule-inputs.json` 时，调度器保存清单本身的 SHA256，周期性及局末检查全部文件。`Resume` 只恢复规则输入一致的基础设施中断：正常完成结果与原矩阵输入须一致，未完成格的原始文件及旧状态归档后用原输入重跑；已有结果、AI 异常和规则变化不重试。纯显示快照与离线规则指纹分别记录，正式行动回调、模型移动覆盖和游戏数据仍属于规则依赖。`matchLimit` 用于验证器控制场景，完整矩阵运行使用默认值零。

攻击目标选择同时比较集结进度：尚未出发且不是侦察成员时，如果所有合法攻击格既不在来源集结区，也不能保持当回合可达格中的最佳集结目标距离，则产生集结代价；攻击落点也逐格计算该事实。区内自卫、顺路保持集结推进的攻击和治疗不计该代价，已出发成员继续使用完整机会进攻加分。代价由配置评分表达，不改变正式攻击资格；目标距离事实不替代正式B*行军排名和行动路径。

尚未到达来源集结区的筹备成员、进攻、侦察及其他未完成职责的赶路单位共用反向 B* 基准与指数接近奖励。当前已到目标或处于来源集结区的成员不追加该奖励，仍保留原地保持偏好。新奖励只参与无攻击目标的赶路落点评分；有攻击或治疗目标时继续使用原战术位置与机会因素。事实按单单位规划及候选作用域覆盖，评分数值来自战线 JSON 参数。

人口属性变化后，筹备批次按定位候选和实际已绑定兵种刷新基础、计划和最大人口事实，不因属性价格变化直接删除成员。已有集结任务不会因数量评分变化被撤销或替换。

新战线总数由空闲前线、生产支援和人口兑现能力共同决定；现有战线不因新提案改换进攻目标。仍有训练需求的其他筹备所占生产或来源据点不会被新战线抢占；满员且关闭扩编的旧批次不再排他占用，所有绑定在提交时再次验证。

当前入口从已知前线目标集合选目标，再允许空闲己方前线跨相邻配对选择来源，不再扩展后方敌方据点的绕袭候选。家门距离偏好只用于尚未拿下首个原始中立点时的扩张；兼容的旧绕袭状态仍可作为目标图的前线恢复事实。

## 3. 所属GameStage

`CrownBattleStage`。静态构图位于战局初始化之后、表现准备之前；卸载清除单局派生图和导航引用，并沿原生命周期回收单位与 Context。
