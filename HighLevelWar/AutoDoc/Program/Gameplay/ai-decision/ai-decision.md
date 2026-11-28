# AI 决策

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent.State 持有单局军队、情报、据点、单位及导航。CrownPlayerAi.AiPlan.Points 是默认战略规划的权威记忆：CrownAiPointPlan 保存进攻状态、目标、独立随机状态、回合标记、支点、成员指派与生产订单；成员按单位ID关联支点/中立目标，订单按建筑关联支点。

CrownAiStrategicPoint 保存位置、前线/临时标记、目标、桥路身份、局部兵力、需求、评分及邻接。Field、岛区标签、桥路几何、NeutralClaims/NeutralActualOwners/NeutralProjectedOwners 和复用池是非序列化派生缓存；恢复时先规范化可空字符串，再重建缓存，不消费规划随机数。支点对象在本对局内复用，临时评分/候选集合和TaskContext使用现有对象池。

单位Strategy继续保存职责、目的地、目标建筑、半径和进展状态。首次迁移清除旧小队/批次和旧资金保护，保留资源、活军、占领进度及已支付订单。AiPlan.HasGoal/GoalTier 保存当前升本目标，ReserveFood/ReserveGold 按正式升级费用派生，DecisionTurn 记录本次判断回合；Points.DevelopedTurn 限制每己方回合仅判断一次。SavedFood/SavedGold 不积累独立资金，真实库存仍是资源权威。其他旧AiPlan字段和批次类型保留读入兼容。新局创建新规划记忆，长期状态不存放在临时Context或静态全局。

### 1.2 Csv和ScriptableObject配置项

| 配置 | 当前用途 |
| --- | --- |
| CrownAiRoleCsvData及入口JSON | 角色、开局作弊、允许科技与主城上限、GrandStrategyTask；Core.StrategicPoints是默认支点评分与分配配置 |
| CrownAiPointSettings | 局部半径、中立名额、温度、距离、目标/边界、相邻方向、驻留、承诺、路线缺口与接近集结参数；MultiRoute控制桥路需求 |
| 角色roster | 允许兵种及正式训练时代限制；旧RecruitBias/GoldBonus和编制招募图不再驱动默认生产 |
| 共享及角色tactics | 目标、位置、行为、行军与赶路后评分图；目标/位置温度及TargetGoalProgressWeight由兵种Parameters.Double注入 |
| 单位/攻击/科技/地图配置 | 正式战力、训练、维护、克制、地形、桥路与研究资格 |

支点参数需有限且满足范围约束，方向权重允许非负有限值，关闭权重不改变原有因素。角色 UpgradeScoreTask、UpgradeTechnologyTargets 和 DevelopmentTemperature 参与默认升本目标判定；AiSkipDevelopmentScore 提供跳过候选。原战线/编制及其他发展资产仍是兼容配置库，默认GrandStrategyTask不再调用旧批次规划和科技资金积累。

## 2. 逻辑驱动

### 2.1 System

CrownAiSystem按已有调度窗口取得普通行动并加入Commands；规则与表现系统执行和结算。规划期间读取可见敌军和最后已知据点归属；玩家标签不参与决策，敌方隐藏状态不作为新情报。

`CrownAiSystem.PlanUnitTactics` 在评估一个单位时，按攻击、目标和出发格保存合法预演。目标评估已遍历的格子可直接供位置评分、重选及行军后攻击使用。预演使用当次已验证的普通行动路径，行军专用路径仍单独选择。评分 Task 和抽样按各阶段执行，临时集合在本次规划退出时归还对象池。

#### 2.1.1 重要的System顺序依赖

StageGroup就绪、身份横幅和UI阻挡允许后才规划。队列或移动尚在结算时，仅比较可安排的单位行动，延迟经济与回合规划；既有冲突/延后单位机制保持。完成规则与表现后再读取新局面，规划不推进战斗RandomState。

### 2.2 StageListener

沿用Crown战斗Stage创建和释放对局、玩家及数据；没有新增StageListener。开局作弊仍由已配置角色初始化入口执行，快照恢复不重复应用。

### 2.3 关联Task启动入口

角色Core.GrandStrategyTask继续指向AiFiveLayerDecision，绑定TaskContextCrownAi，经既有TaskOnceCrownAiPlan调用默认规划。单位行为由角色/兵种配置选取TaskContextCrownUnit图；单位目标、位置、行军及赶路后评分绑定TaskContextCrownAi。

独立争点采集通过 `CrownAiPlanner.NextPointAction` 直接进入同一单位决策链。局部场景提供战术文档、行军参数与双方共用的支点，双方的角色 ID 为空。[模拟采集器](../point-simulator/point-simulator.md)

目标及赶路后图先运行完整原评分，再通过RunImmediate调用AiStrategicTargetDirectionScore。它只在原分数通过候选排除门槛时增加方向奖励并记录因素。事实Tactics.Fact.TargetGoalProgress由TargetFacts逐候选覆盖，以职责导航前进量除以有效移动力并裁剪；治疗、无职责或行动单位职责不可达时为零，目标格不可达时取合法攻击落点。原合法性、生存、治疗和反击因素保留。中立 Capture 部队的所有目标占地格由 CaptureObjectiveCell 标记，落点图给予驻留奖励；起点已在据点内且目标所有合法攻击落点都在据点外时发布 TargetLeavesCaptureSite，通用方向子图追加离开占领地惩罚。位置及赶路后攻击阶段按实际落点重新发布，治疗和非占领职责为零。Capturing 对已驻留的中立占领职责立即成立，不等待第一次占领结算。

### 2.4 调用链路梳理

CrownAiPlanner.Next → AiFiveLayerDecision → CrownAiFiveLayers.Plan：每己方回合用已知据点的步行距离分水岭生成支点，目标沿正式路径拉伸；群岛按去桥后的陆地区域与桥连通分量生成岛间需求。局部敌我战力按占地距离衰减，承诺按同点或同路线汇总。守军、专门中立占领及独立指派共用原职责和原生导航。附近已知中立据点和已承诺的中立目标生成 N: 标识的复用支点对象，仅在 NeutralNeedsReinforcement 存在真实缺口时优先分配自由单位和生产订单；EnsureNeutralPoint/RefreshNeutralPoint 通过 FrontNeutral 设置中立点 Front 标记：先汇总所有 RoleAi 的存活占领部队及有效中立任务记忆，把各自目标加入对应玩家的预测归属；实际据点归属作为已占领源。未派兵中立点仅按当前实际据点的步行距离预估归属，同距保留多方声明，不以新预估中立点递归向外扩张。然后复用 CrownFrontTopology 已合并的据点路线，在同队预测区域相接的节点保持后方，不同队区域的边界以及敌方预测区内的目标判为前线；第三方 AI 同样参与，不局限当前对手。该全局战略预测按用户要求使用所有 AI 派遣，个体战术观察、目标可见性及候选合法性仍沿原规则。不可步行到达的目标不参与己方扩张；中立守军不作为一个预测领地队伍。前线需求取固定最低占领战力与可见守军优势需求较大者，后方不设战力下限，NeutralNeedsReinforcement 仅检查是否尚无派遣单位；RearNeutralCovered 同时约束普通支点候选、现有路线、生产候选和出生指派，后方已有占领单位时不再新增。已承诺的远处目标也复用该入口；已分配存活单位持续承担 Capture 职责直到目标失效。最低值仅用于 AI 兵力承诺，不改变正式占领资格或单位数量要求。普通支点候选跳过此类专用对象，已足额的中立目标也退出生产候选。中立占领职责优先级高于普通支点；PlanPoints 在选择守备前从仍有效的 Capture 职责恢复 Neutral 记忆，守备候选排除这些单位。Assign 为新兵及路线上的中立目标同步 Neutral，普通支点重选不再接管占领军。前后方改变时只更新新需求，已有占领军保持目标；观察到目标不再中立或单位死亡后释放。全局预测声明和实际归属改变时重算派生数组，数组在本对局复用，声明临时列表走 SimplePool；不消耗战斗或规划随机数。

部署优先，随后每己方回合判断一次升本：主城低于角色上限、没有升级订单且没有已承诺目标时，ChooseUpgrade 发布科技完成数、当前时代完成数与角色目标数、费用可支付性、黄金收入、己方回合、可见主城威胁和中立兵力缺口；通过 CrownAiScoring.Evaluate 执行角色 UpgradeScoreTask 与 AiSkipDevelopmentScore，再经 Choose 和角色发展温度选择。只有选中升本才保存目标，并按 CrownRulesData 的正式费用全额保留资源；库存不足不阻止目标判定。已有目标不重跑评分，不重复抽选。粮金不足、主城订单或敌军阻挡不清除有效目标，下一己方回合继续通过 UpgradeProblem 尝试；同回合后续指令不重复判断。升级在提交时完成并释放储备，后续回合可决定下一等级；主城丢失、目标完成或超过角色上限时清理。CrownAiFiveLayers.ReserveDevelopment 在回合结算与经济规划时刷新目标储备，RecruitResources 对 AI 返回真实库存扣除储备后的非负余额，对本地玩家返回全部库存。研究候选也按该余额检查，支付研究不释放有效升本目标；PaidDevelopment 在等级提升后清理已付款目标。储备不产生或转移资源，不免除正常维修结算。

NeutralCaptureShortage 以己方已知中立目标到最近己方据点的真实步行距离和 StrategicPoints.LocalRadius 判断附近范围，仅汇总目标及贴邻可见中立守军，并仅将该目标存活己方 Capture 职责计为派遣兵力。战力共用 CrownCombatPowerRules。缺口是派遣战力相对守军优势需求的不足比例，裁剪后取所有附近目标最大值；无守军、隐藏守军、未知或不可达目标不产生扣分。三张旧升本图在紧急排除前按缺口扣分并记录因素，具体倍率和分值由图配置维护。

科技保留原研究节奏，再按支点缺口与距离选择生产点；兵种比较战力/人口、行程、资源压力、克制、远程比例与治疗需求。训练支付/出生继续经过原经济入口；出生时按生产目标接入独立职责，目标失效则在后续回合重分配。关键入口为 CrownAiFiveLayers.Economy、RecruitResources、ReserveDevelopment；角色主城上限与名册资格继续生效。

单位行动继续复用CrownAiSystem.BuildUnitActions及原射程、移动、站位和技能规则。相邻支点迁移、远目标接近集结与战斗机会均为软决策，不能保证每次行动净前进或所有桥路持续交战。

## 3. 所属GameStage

Crown战斗Stage及其AI/规则/表现系统；没有新增GameStage或独立生产策略入口。




