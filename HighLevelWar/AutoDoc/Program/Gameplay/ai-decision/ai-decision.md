# AI 决策

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent.State 持有单局军队、据点、单位及导航。CrownPlayerAi.AiPlan.Points 是默认战略规划的权威记忆：CrownAiPointPlan 保存进攻状态、目标、独立随机状态、回合标记、支点、成员指派与生产订单；成员按单位ID关联支点/中立目标，订单按建筑关联支点。

`CrownAiObservation.ReadEnemies` 按敌军列表顺序读取情报。单位属性投影通过 `ObservedAttacks` 复用不带目标的攻击、标签加值和掷骰修正。属性重建、复制、攻击替换和清理时归还缓冲区，首次攻击状态或魔法转换变化时重新构建。每次决策按战场顺序筛选仍存活的敌军，按单位复用情报。身份、阵营、生命、护盾总量、位置、有效护甲、地形或受击轮次变化时重算对应记录和战力。无据点模拟中，导航地图和位置不变时复用地形，临时护甲变化时仍重新取值。有据点时每次检查实际驻防加成。标签文本与装填剩余回合按本次观察填写。`TaskContextCrownAi.EnemyAttacks` 复用连续缓冲区，敌军观察按区间引用各自的攻击，攻击按区间引用加值和修正。区间仅在本次决策内有效，上下文回收时清空。独立调用公开观察入口时使用独立缓冲区，已有观察不会被下一次调用覆盖。

CrownAiStrategicPoint 保存位置、前线/临时标记、目标、桥路身份、局部兵力、需求、评分及邻接。Field、岛区标签、桥路几何、NeutralClaims/NeutralActualOwners/NeutralProjectedOwners 和复用池是非序列化派生缓存；恢复时先规范化可空字符串，再重建缓存，不消费规划随机数。支点对象在本对局内复用，临时评分/候选集合和TaskContext使用现有对象池。

单位Strategy继续保存职责、目的地、目标建筑、半径和进展状态。首次迁移清除旧小队、批次和旧升本目标，保留资源、活军、占领进度及已支付订单。AiPlan.HasGoal/GoalTier 保存当前升本目标，ReserveFood/ReserveGold 按正式升级费用派生，DecisionTurn 记录本次判断回合；DecisionTurn、Points.ResearchDecisionTurn 和 Points.DevelopedTurn 分别记录升本、研究判断及当回合发展流程结束。SavedFood/SavedGold 记录库存中已划给研究和升本的粮金，BudgetTurn 记录最近划拨的己方回合，随军队规划状态保存。其他旧AiPlan字段和批次类型保留读入兼容。新局创建新规划记忆，长期状态不存放在临时Context或静态全局。

### 1.2 Csv和ScriptableObject配置项

| 配置 | 当前用途 |
| --- | --- |
| CrownAiRoleCsvData及入口JSON | 角色、开局作弊、允许科技与主城上限、GrandStrategyTask；Core.StrategicPoints是默认支点评分与分配配置 |
| CrownAiPointSettings | 局部半径、中立名额、温度、距离、目标/边界、相邻方向、驻留、承诺、路线缺口与接近集结参数；MultiRoute控制桥路需求 |
| 角色roster | 允许兵种及正式训练时代限制；旧RecruitBias/GoldBonus和编制招募图不再驱动默认生产 |
| 共享及角色tactics | 目标、位置、行为、行军与赶路后评分图；目标/位置温度及TargetGoalProgressWeight由兵种Parameters.Double注入。VariantAttacks 按单位 ID 绑定各自的主攻击。铁冠王的近战与远程召唤物分别复用剑士和弓箭手的行为与评分参数，不加入征募名单 |
| 单位/攻击/科技/地图配置 | 正式战力、训练、维护、克制、地形、桥路与研究资格 |

支点参数需有限且满足范围约束，方向权重允许非负有限值，关闭权重不改变原有因素。执政官研究清单以募兵制衔接职业军人。主城进入第二时代起，支点选兵和编制征召按角色配置对带 Militia 标签且无 Crossbow 标签的候选扣分。兼有 Militia 和 Crossbow 标签的候选从第三时代起使用独立扣分值。通过征召预算检查的候选按角色名册加上 AffordableRecruitBonus，并从二本起扣除该条目的 TierTwoRecruitPenalty，可与标签扣分叠加。执政官从二本升三本时，升本评分图的初始分包含 TierThreeUpgradeBaseBonus，以及 TierThreeUpgradeBonusPerTurn 乘以处于二本的己方回合数。二本起始回合记录在主城 TierTwoStartOwnTurn，当回合计入；男爵升三本的回合评分因子也取同一回合数。名册 RecruitBaseMultiplier 缩放支点选兵的基础战力与机动分，也缩放征召图的基础分，未配置的条目按原值评分。角色 UpgradeScoreTask、UpgradeTechnologyTargets 和 DevelopmentTemperature 参与默认升本目标判定；AiSkipDevelopmentScore 提供跳过候选。原战线/编制及其他发展资产仍是兼容配置库，默认 GrandStrategyTask 使用支点规划。每回合发展资金来自角色的 DevelopmentFundFoodPerTurn 和 DevelopmentFundGoldPerTurn。DevelopmentIncomePercent 按回合实际粮金产出分别计算额外收入，向下取整。预测与结算共用计算，只有结算将额外入库额计入预留。

## 2. 逻辑驱动

### 2.1 System

战术规划按地图格序号复用 `CrownTacticalRoutes`，同一格的行动路径、行军路径和接近距离共用一项。可达范围按首次发现顺序枚举，候选格排序和正式路径校验仍由原战术流程执行。敌军威胁范围按观察列表序号与地图格序号保存为位图，使用完毕后回收。

CrownAiSystem按已有调度窗口取得普通行动并加入Commands；规则与表现系统执行和结算。规划期间读取战场敌军和据点归属，玩家标签不参与决策。

`CrownAiSystem.PlanUnitTactics` 按攻击、目标和候选格记录合法方案，供站位、重选和行军后选敌复用。普通攻击在路径校验后读取位置、标签、当前生命、对本次攻击生效的护盾及疲劳状态。战术层通过攻击数据、射程、护甲与伤害分布估算输出、击杀和反击风险，沿弹射选敌规则累计副目标收益。候选评分不调用战斗预演，也不逐击修改单位状态。实际行动仍执行正式结算。行军专用路径单独选择，临时集合退出规划时归池。

选敌图对剩余有效盾施加有上限的扣分，对已疲劳或再受击一轮可进入疲劳的目标分别加分。位置图在行动者疲劳时按邻接敌军数扣分。技能与站位评估按物理和魔法伤害分别累计威胁，各类屏障在对应压力范围内抵扣一次，通用盾另计。群盾救援考虑疲劳驱散，疲劳药剂考虑可追击单位和命中优势变化。

#### 2.1.1 重要的System顺序依赖

StageGroup就绪、身份横幅和UI阻挡允许后才规划。队列或移动尚在结算时，仅比较可安排的单位行动，延迟经济与回合规划；既有冲突/延后单位机制保持。完成规则与表现后再读取新局面，规划不推进战斗RandomState。

### 2.2 StageListener

沿用Crown战斗Stage创建和释放对局、玩家及数据；没有新增StageListener。开局作弊仍由已配置角色初始化入口执行，快照恢复不重复应用。

### 2.3 关联Task启动入口

[扩展单位对战](../expansion-match/expansion-match.md)通过独立配置选用 `AiExpansionUnitBehavior`。它复用 `TaskContextCrownUnit` 和战术评分，以技能评估与常规行动为两个分支。共享入口保留 `Plan`。

角色Core.GrandStrategyTask继续指向AiFiveLayerDecision，绑定TaskContextCrownAi，经既有TaskOnceCrownAiPlan调用默认规划。单位行为由角色/兵种配置选取TaskContextCrownUnit图；单位目标、位置、行军及赶路后评分绑定TaskContextCrownAi。

独立争点采集通过 `CrownAiPlanner.NextPointAction` 直接进入同一单位决策链。局部场景提供战术文档、行军参数与双方共用的支点，双方的角色 ID 为空。[模拟采集器](../point-simulator/point-simulator.md)

目标及赶路后图先运行完整原评分，再通过RunImmediate调用AiStrategicTargetDirectionScore。它只在原分数通过候选排除门槛时增加方向奖励。事实Tactics.Fact.TargetGoalProgress由TargetFacts逐候选覆盖，以职责导航前进量除以有效移动力并裁剪；治疗、无职责或行动单位职责不可达时为零，目标格不可达时取合法攻击落点。原合法性、生存、治疗和反击因素保留。中立 Capture 部队的所有目标占地格由 CaptureObjectiveCell 标记，落点图给予驻留奖励；起点已在据点内且目标所有合法攻击落点都在据点外时发布 TargetLeavesCaptureSite，通用方向子图追加离开占领地惩罚。位置及赶路后攻击阶段按实际落点重新发布，治疗和非占领职责为零。Capturing 对已驻留的中立占领职责立即成立，不等待第一次占领结算。

### 2.4 调用链路梳理

单位行为树只提交技能、攻击、治疗或带路径的移动。CrownActionKind.Wait 仍承载纯移动，空路径等待不进入 AI 候选。行军落点为原位时，机会攻击和治疗仅在通过评分门槛后可选。没有有效行动时，TaskOnceCrownUnitAction 返回失败，BuildUnitActions 继续检查其他单位。行动都不可用时回退到 EndTurn，已有移动和演出仍由行动调度器处理。

普通战术与扩展模拟共用技能候选过滤。独立远射和连锁技能先按配置运行，其余主动技能在各自决策流程中选择。扩展模拟读取 CrownSkillCsvData.AiPolicy 选择评分方法，CrownAi_expansion 的 Coordination 指定距离、模型、移动前优先级和追猎、伏击、绕后策略。武器装配使用技能的 Models 映射，投掷使用完整模型标识。敌方观察保存魔法减伤，按攻击标签与科技减伤共同结算。

战术和前线事实使用完整的黑板键。兵种标签对应的键预先生成。落点威胁评估在遍历敌军前读取本方射程和移动力。扩展模拟中，已移动的协同单位在技能检查后，若地图无据点且当前攻击均无法命中任何目标，就跳过后续行军和站位计算。治疗和散射保留完整检查。

TaskApi.RunImmediate 按注册的图定义缓存同步节点类型检查。仅由内置根、顺序、选择、并行、比较、黑板数值和固定键同步子图调用组成，且没有上下文字段和动态连接的兼容树，每个注册项最多保留一棵闲置实例。下次调用复用常量与连接，按当前上下文绑定黑板。执行或退出出现异常时回收该实例，重新注册清理旧实例。自定义节点和普通异步任务继续逐节点装配与回收。

普通直接攻击先按攻击者落点占地、目标占地和有效射程排除无效组合。据点保护、散射和治疗继续走各自的校验。位置候选在评分前检查可用性，失效位置保留原顺序和排除分数，合法位置执行评分图。分数只供决策内部选择。关键入口为 `CrownAiSystem.PlanUnitTactics` 和 `CrownAiScoring.Evaluate`。

CrownNavigationCache.FootDistances 按单个目标格、射程模式和距离上下限复用步行地形距离场。调用方只读共享数组。地图重建或从持久缓存恢复前清空索引，容量同时受条目数和总格数限制。多目标路径和动态占位校验沿用各自的查询。

CrownAiPlanner.Next → AiFiveLayerDecision → CrownAiFiveLayers.Plan：每己方回合用据点的步行距离分水岭生成支点，目标沿正式路径拉伸；群岛按去桥后的陆地区域与桥连通分量生成岛间需求。局部敌我战力按占地距离衰减，承诺按同点或同路线汇总。守军、专门中立占领及独立指派共用原职责和原生导航。附近中立据点和已承诺的中立目标生成 N: 标识的复用支点对象，仅在 NeutralNeedsReinforcement 存在真实缺口时优先分配自由单位和生产订单；EnsureNeutralPoint/RefreshNeutralPoint 通过 FrontNeutral 设置中立点 Front 标记：先汇总所有 RoleAi 的存活占领部队及有效中立任务记忆，把各自目标加入对应玩家的预测归属；实际据点归属作为已占领源。未派兵中立点仅按当前实际据点的步行距离预估归属，同距保留多方声明，不以新预估中立点递归向外扩张。然后复用 CrownFrontTopology 已合并的据点路线，在同队预测区域相接的节点保持后方，不同队区域的边界以及敌方预测区内的目标判为前线；第三方 AI 同样参与，不局限当前对手。该全局战略预测按用户要求使用所有 AI 派遣，个体战术观察、目标可见性及候选合法性仍沿原规则。不可步行到达的目标不参与己方扩张；中立守军不作为一个预测领地队伍。前线需求取固定最低占领战力与守军优势需求较大者，后方不设战力下限，NeutralNeedsReinforcement 仅检查是否尚无派遣单位；RearNeutralCovered 同时约束普通支点候选、现有路线、生产候选和出生指派，后方已有占领单位时不再新增。已承诺的远处目标也复用该入口；已分配存活单位持续承担 Capture 职责直到目标失效。最低值仅用于 AI 兵力承诺，不改变正式占领资格或单位数量要求。普通支点候选跳过此类专用对象，已足额的中立目标也退出生产候选。中立占领职责优先级高于普通支点；PlanPoints 在选择守备前从仍有效的 Capture 职责恢复 Neutral 记忆，守备候选排除这些单位。Assign 为新兵及路线上的中立目标同步 Neutral，普通支点重选不再接管占领军。前后方改变时只更新新需求，已有占领军保持目标；观察到目标不再中立或单位死亡后释放。全局预测声明和实际归属改变时重算派生数组，数组在本对局复用，声明临时列表走 SimplePool；不消耗战斗或规划随机数。

部署后，ChooseDevelopment 依次判断升本、研究和建设。每次只返回一个动作，下一次调用按最新库存和预留继续处理尚未判断的类别。升本评分和研究优先级各自与暂缓分比较；已承诺升本且具备支付条件时直接提交。建设按合法阶段和资源收益选择订单。CrownAiFiveLayers.ReserveDevelopment 在回合结算与经济规划时刷新目标储备，每个己方回合只划拨一次，粮金各自以库存为限。RecruitResources 按各资源分别扣除累计专项余额与升本目标费用中的较大值，本地玩家可用全部库存。研究保留已承诺的升本费用，每个己方回合按角色顺序检查候选；专项余额足以支付该项研究或可用库存满足富余条件时可选。NextConstruction 汇总己方据点的合法资源建设阶段，按下一回合粮金预计毛产出计算占比缺口。角色 TargetFoodParts 与 TargetGoldParts 定义目标；两项产出均为零时按均分处理。用候选阶段替换同路线当前阶段，通过 BuildingIncomeWithStages 计算据点净增产，再按短缺资源的线性权重评分。候选用角色 DevelopmentTemperature 和规划随机状态做 Softmax 抽选，抽中后才检查发展预算；付不起时本次不建造。没有资源候选时沿用普通建筑选择与兵种绑定。PaidDevelopment 在研究、建设或升本成功付款后按实际费用冲减发展余额。主城与角色名单内可研究科技全部完成，且己方据点没有剩余合法建设或在途订单时，清零预留；比例加成继续入库。

NeutralCaptureShortage 以己方已知中立目标到最近己方据点的真实步行距离和 StrategicPoints.LocalRadius 判断附近范围，仅汇总目标及贴邻可见中立守军，并仅将该目标存活己方 Capture 职责计为派遣兵力。战力共用 CrownCombatPowerRules。缺口是派遣战力相对守军优势需求的不足比例，裁剪后取所有附近目标最大值；无守军、隐藏守军、未知或不可达目标不产生扣分。三张旧升本图在紧急排除前按缺口扣分，具体倍率和分值由图配置维护。

哥布林队长通过角色研究顺序和兵种名册共用五层决策。名册的 RecruitBaseMultiplier 调整基础征召评分，使萨满的基础倾向低于小子和臼炮；野猪骑士和重装哥布林均使用前排位置。支点选兵先由 RecruitProblems 按发展预留后的预算筛选，再给需要黄金的合法候选加上角色 StrategicPoints.AffordableGoldUnitBonus。需要粮食的合法候选按名册条目的 AffordableFoodBonus 加分，队长仅为重装哥布林和野猪骑士配置此项。

科技保留原研究节奏，再按支点缺口与距离选择生产点；兵种比较战力/人口、行程、资源压力、克制、远程比例与治疗需求。训练支付/出生继续经过原经济入口；出生时按生产目标接入独立职责，目标失效则在后续回合重分配。关键入口为 CrownAiFiveLayers.Economy、RecruitResources、ReserveDevelopment；角色主城上限与名册资格继续生效。

共享兵种战术中的 StandoffSkill 指定需要比较射击位置和散射区域的技能，ChainSkillWeights 为弹射技能的预览收益配置权重。CrownSkillRules.AiAction 使用可达格和技能预览选择目标，移动后重新判断。普通与扩展行为树的臼炮都由 `CrownSkillRules.PlanBombardment` 规划。轰击中心按实际散布格、目标占格、预期伤害和击杀概率计算收益，友伤扣分。技能策略 GuardedVolley 对炮位进行风险折价，ThreatVolley 计算击杀后的威胁消除收益。MobileChain 让协同规划比较连锁技能、普通攻击和移动施法位置。阵营的 RecheckSkillsAfterMove 控制具备主动技能的单位在协同移动后是否重新决策，法师与连锁技能单位也会重评。战略点使用 PointKind 区分中立、前线和支援等用途，旧记录仍识别 N: 前缀。炮位评估由 `EstimateExposure` 复用 `CrownThreatRules.FillUnit` 预测下回合普通攻击范围，累加威胁范围与单位占地相交的敌方基础伤害估计，略过冻结和眩晕单位。按自身生命与护盾对风险折价设置上限，结合最近敌人距离和附近近战支援选位。单位行动继续复用CrownAiSystem.BuildUnitActions及原射程、移动、站位和技能规则。相邻支点迁移、远目标接近集结与战斗机会均为软决策，不能保证每次行动净前进或所有桥路持续交战。

## 3. 所属GameStage

Crown战斗Stage及其AI/规则/表现系统；没有新增GameStage或独立生产策略入口。




