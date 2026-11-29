# TaskContextCrownAi

## 1. TaskContext声明
TaskContextCrownAi；HighLevelWar.TaskContextCrownAi。

## 2. 使用场景

承载一次AI规划的观察信息、候选分数及普通行动输出。评分作用域区分层级、候选和因素；日志记录是独立快照，Context回池不影响已记录内容。默认支点、指派、生产目标和规划随机记忆保存在军队AiPlan.Points，单位职责保存在单位状态；候选集合按单次规划复用并清理。默认发展和征兵共用真实库存，征召只使用发展预留以外的资源。

当前角色入口使用独立战略支点和岛间通路规划。下列旧FrontCandidates、Mobilization、Military*、Strategy*等字段仍服务兼容图与独立查询，不作为默认入口的第二套目标或预算来源；旧批次与小队在首次进入新规划时清理。

## 3. 字段列表

业务入口调用Initialize(state)，绑定当前战局后将角色 JSON 的 Blackboard通过ApplyBlackBoardInjection一次注入；重复Initialize报错。Planner.Next、战术诊断均使用此入口，独立测试子图也须显式初始化或注入。Personality.*为静态个性参数，Ai.*为图内运行评分；同步子图共用同一Context，不重新覆盖参数。Context归池由框架清理各类型黑板，每次决策从当前角色配置重建参数。
- Ai.Fact.CompletedTechnologies/CompletedCurrentTierTechnologies/RequiredCurrentTierTechnologies，double；升本候选评分前覆盖；分别为本方有效已完成科技总数、当前主城时代完成数和角色该时代目标数。
- Ai.Fact.Affordable/IncomeGold/OwnTurn/Emergency，double；升本候选评分前覆盖；分别为正式升级费用是否可支付、黄金净收入、己方回合和可见主城附近敌军威胁；无费用时仍允许选择升本并开始储备。
- Ai.Fact.NeutralCaptureShortage，double；升本候选评分前覆盖，默认零；附近已知中立据点的派遣 Capture 战力相对可见守军优势需求的最大不足比例，裁剪至零到一；不可达、未知或无可见守军不贡献，升本图按此扣分。
- TargetCandidate，CrownAiTargetCandidate；条件可空，默认无效，仅军事目标子图查询期间有效；Unit/Building互斥标识当前候选，Reference为显式选择的评分参考格，Score为本候选累计分数。StrategyUnit仍是发起者，候选退出/异常恢复原值，回池清空；不注册配置字段、不持久化。
- RecruitCandidateTask/RecruitCandidateId，string/string；条件可空，默认null；前者为当前生产叶选择的资格图，后者仅在逐候选资格查询期间有效。均为内部借用状态，不注册配置字段、不保存；嵌套调用和异常退出恢复外层值，回收清空。
- StrategyDestinations，Dictionary<int,CrownCell>；可空集合，默认空；本次军事规划已提交的单位目的格，用于医疗成员位置避让；每次军事更新和回收时清空，目标搜索失败不写入。
- StrategySquad，CrownSquadState；条件可空，仅小队军事子图内必需；默认null，每队规划期间借用，结束恢复。
- SquadAssignments，Dictionary<CrownSquadState,CrownAiFront>；默认空；本次派遣映射，借用军队目录路线，Observe、派遣开始和回收清空，不持久化。
- SquadFront，CrownAiFront；可空，默认null；当前小队选定的军队战线。
- SquadFrontScores，List<double>；可空集合，默认空；与军队战线顺序对应的临时累积分数，小队作用域结束清空。
- ScreenSquads，int；可空，默认0；本次军事规划已下达掩护命令的队数，每次遍历小队前归零。
- SquadTargetId/SquadTargetPoint，int/CrownCell；可空，默认0/零格；只读搜索的候选单位与格，应用命令时消费引用，回收清空。
- FrontCandidates，List<CrownAiFront>；可空集合，默认空；本次战线评分候选，Context回收时归还候选对象池；选定路线另存军队状态。
- StrategyIntent/PartnerIntent，CrownAiStrategyIntent；条件可空，默认无效；未提交的单位与伙伴任务候选，包含所属单位、目标、姿态、半径、优先级、伙伴和路点，回收清空。
- StrategyRoute，List<CrownCell>；可空集合，默认空；当前目标搜索准备的战线路点，随Context复用，每次搜索与回收清空。候选借用，应用复制到单位任务，不向长期状态保存此集合引用。
- FrontPolicyId，string；不可空，默认 null；当前角色战线策略的配置标识。
- OperationProposal，CrownOperationProposal；可空，默认 null；本次候选产生、尚未提交的军事提案；包含版本、规划随机快照、各批次来源/目标、ProductionBuildings/ProductionAssigned 及槽位；TargetCount 只表示新旧活动目标的去重统计。提交后或回池时清空，长期批次不保存在 Context。
- Front.Fact.*，double 黑板事实；条件可空，默认零；当前候选的产出、升级潜力、来源距离、已投入人口、数量和编制事实，或集结人口、职责及已观察守军战力；只在对应评分作用域有效。
- Front.Fact.NeutralDistanceReward，double；目标评分时不可空，默认零；中立目标按可行来源最小步兵通行距离折算格数获得的非负线性接近奖励，计算关系为 max(0,NeutralDistanceBonus-NeutralDistanceDecay×距离格数)；非中立目标为零，不依赖最近中立目标身份或开局回合。
- Front.Fact.NeutralCommittedPower/NeutralGuardPower/NeutralGuardKnown，double；目标评分时不可空，默认零；分别表示同一中立目标已出征部队的当前存活战力、最近已知守军战力及情报是否已知。筹备与订单不计已出征兵力，非中立目标三项为零；未知守军与已知无守军以知识标记区分。
- Front.NeutralRequiredPower，double；中立目标饱和因素内不可空，默认零；已知守军战力乘派遣饱和倍率得到的当前阈值；每次进入该因素重写，仅供同次有兵力条件比较，不跨候选沿用。
- Front.Fact.TemplateExisting/TemplateReadyRatio/TemplateAssemblyTurns，double；模板作用域有效，分别为最低必需槽位可匹配的现有成员数、其中已到来源集结范围的人口比例、已存在必需成员的最长静态集结时间估算；提案此前最低名额不重复计入，缺员不冒充就位。
- Front.Fact.TemplateScoreBias，double；模板评分时不可空，默认零表示不额外偏好；当前模板的有限静态评分增量，可正可负，逐候选有效，与兵种征募偏好分开。
- Front.Fact.IsNeutral/TemplateNeutralOnly，double；条件可空，模板评分时不可空，默认零；前者表示当前目标已知归属为中立，后者表示当前模板为中立占领专用编制，分别以零和一表达否与是；非中立和未知归属均不满足中立标记，非专用模板不参与中立适配因素。
- Front.Fact.SourceG/SourceAssemblyTravel，double；来源作用域覆盖，分别为预计算的来源到所选目标 G 值、可借用单位位置到来源的最小通行行程，均使用单格步兵模板，不受具体单位兵种及科技影响；没有可借用兵员时后者为零。来源在目标选定后独立比较。
- Front.Fact.SourceNearestG，double；来源作用域覆盖，为本次合法空闲来源到当前目标的最小步兵 G；新提案与筹备迁移均先完整收集候选，再逐项发布。来源图先计算 Front.SourceDistanceLimit=SourceNearestG×Front.Config.SourceFarDistanceRatio、Front.SourceMinimumDistance=Front.Config.SourceFarMinimumG×Front.Fact.InfantryPlainG，然后在 SourceG 同时严格超过两个阈值时用 Front.Config.SourceFarScore 覆盖 Front.Score。两个阈值每次评分重写，不跨候选保留。
- Front.Fact.InfantryPlainG，double；Initialize 从正式 Plain/Foot 通行成本发布，初始化后不可空。SourceFarMinimumG 配置表示平地步兵 G 的份数，图内乘本事实换算为绝对累计 G 下限。
- Front.Fact.SupportProduce/SupportDistanceG/SupportProximity/SupportIsFront/SupportAssigned，double；生产支援候选作用域覆盖，依次为是否选择产兵、生产点到本次集结点的 G 值、按当前最小/最大 G 归一化的接近度、是否为己方前线、是否已被其他筹备分配为生产或集结点；接近度范围从零至一，距离相同时为一。skip 与 produce 使用独立候选身份和同一支援评分图。
- Front.Fact.RetainedPreparationCount 及旧目标数量事实仍被保留的旧图引用，当前提案入口不再发布或使用目标数量抽选。
- Front.Fact.RaidOnlyLocked/EnemyFrontOpportunity，double；目标评分作用域覆盖，分别表示现有已出发目标是否全为旧绕袭状态、当前目标是否为已知敌方玩家前线；供目标图保留的前线恢复因素使用，不驱动总目标数量。
- Front.Fact.OwnNeutralSecured，double；目标评分作用域有效，表示已知己方拥有至少一个初始为中立的据点；据点定义提供初始归属，当前归属来自玩家情报，用于限制首次扩张的家门距离偏好。
- Front.Config.*，double 黑板参数；条件可空，默认零；当前策略的因素权重和资格参数；不持有单局抽样记忆。
- Front.Value/Front.Score/Front.PopulationWeight/Front.DepartAllowed，double；条件可空，默认零；分别为价值、决策分数、正人口基准份额及出征资格输出。
- Tactics.Fact.BStarApproachDistance/BStarApproach，double；落点评分时覆盖；分别为候选锚点到反向 B* 基准格的曼哈顿距离、配置衰减率的距离次幂。无合法基准时分别为负一、零；所有合法赶路落点参与，基准格的归一化事实为一，不再发布少数落点的名次。
- Tactics.Fact.CaptureObjectiveCell，double；位置候选逐格覆盖，默认零；中立 Capture 职责的候选完整占地与目标任一实际占地格相交时为真，供各兵种落点图增加驻留奖励。
- Tactics.Fact.TargetLeavesCaptureSite，double；攻击候选逐次覆盖，默认零；当前处于中立 Capture 目标内，且该目标没有保留据点驻留的合法攻击落点时为真。位置及赶路后阶段按实际候选格覆盖；治疗和非中立占领职责为零，通用方向子图消费。
- Tactics.Fact.TargetGoalProgress，double；目标及赶路后攻击评分前由TargetFacts逐候选覆盖；目标相对行动单位在职责导航距离场中的前进量，按行动单位有效移动力归一，裁剪至零到一。治疗、无职责或行动单位到职责目标不可达时为零；目标格不可达时取合法攻击落点的距离。由正式目标及赶路后评分图调用通用方向子图消费，方向权重来自兵种战术黑板；权重关闭时保留原有评分。
- Tactics.Fact.OperationAdvancing/AssemblyHolding/FreeAttack/AdvantageAttack，double；条件可空，默认零；当前单位未完成职责且不处于来源集结区的赶路状态、集结保持状态，或当前合法攻击的无反击与优势交换事实。已到目标、集结到位或有攻击/治疗目标时不计指数赶路奖励。Front.Config.BStarApproachBonus/BStarApproachDecay 经角色战线 JSON 注入，分别为有限正奖励和严格介于零与一之间的衰减率。
- Tactics.Fact.AssemblyDisruption，double；条件可空，默认零；未出发且非侦察的成员，其目标没有任何保持集结推进的合法攻击落点时为一；落点评分逐格检查。来源集结区内或不劣于当回合可达最佳集结目标距离的格子视为保持推进。治疗、已出发单位为零；用作配置的有限代价，不替代B*排名或路径。
- State，CrownBattleState；不可空，默认null；本次正式规则查询状态。
- Enemies，List<CrownAiUnitInfo>；可空集合，默认空；仅可见敌军数值、能力、实例标识及占地，Label可为null且不参与决策，不包含兵种配置键。
- Friendly，List<CrownUnitState>；可空集合，默认空；当前己方部队。
- WaitingDeployments，List<CrownBuildingDefinition>；可空集合，默认空；尚不能合法部署的已完成订单建筑。
- Candidate，CrownAction；条件可空，CandidatesReady为false时无效；最佳单位行动。
- Result，CrownAction；条件可空，HasResult为false时无效；树选定的正式命令。
- CandidatesReady，bool；可空，默认false；true表示已计算单位候选，false表示尚未计算。
- HasResult，bool；可空，默认false；true表示选定命令有效，false表示尚未选中。
- SelectedBranch，CrownAiBranch；条件可空，HasResult为false时无效；选中分支，默认Deploy。
- ProductionRole，CrownAiRoleData；不可空，默认null；Construction按军队身份设置的角色。
- ProductionBuilding，CrownBuildingState；不可空，默认null；生产子图当前建设位。
- ProductionCounts，Dictionary<string,int>；可空集合，默认空；活军及全部未部署招募订单按兵种计数，回收清空。
- ProductionTotal/ProductionCapturers/ProductionFrontline，int；可空，默认0；总数、占领数、近战占领前排数，含订单。
- LivingUnits/LivingFrontline/LivingRanged，int；可空，默认0；只计算活军，供升级门槛使用。

- EmergencyProduction，bool；可空，默认false；true只处理紧急叶，false允许普通叶。
- ProductionResult，CrownAction；条件可空，HasProductionResult为true时有效；独立于外层行动输出。
- HasProductionResult，bool；可空，默认false；true表示子图候选成功。
- ProductionTrace，List<CrownAiRecruitEvaluation>；可空，默认null；调用方诊断列表记录实际候选维护及安全，旧战斗评分字段不再填写；回池只清引用，不回收调用方列表。
- StrategyUnit，CrownUnitState；条件可空，默认null；战略子图必需的当前己军，调图后清空。
- StrategyHome/StrategyTarget/StrategyEmergency，CrownBuildingDefinition；可空，默认null；本军基地、从Intel选定的共同目标、已知紧急危机基地；没有对应目标时相关分支失败。
- StrategyRole，CrownAiRoleData；不可空，默认null；角色战略引用与等待、无进展、侧翼限制。驻守名额由节点配置。
- GuardUnitIds，HashSet<int>；可空集合，默认空；既有守军子图的本军临时标识；当前进攻规划保持空，不自动保留本部驻军，不保存到独立管理器。
- EmergencyUnitIds，HashSet<int>；可空集合，默认空；本次紧急响应候选名单，扫描/军事观察/名单重选及回收时清空，不改变编成。
- ThreatenedBuildings，Dictionary<string,int>；可空集合，默认空；当前决策所有己方建筑危机标记及图选优先级，发展、征兵和军事共用；不持久化。Scan清空并重算，MilitaryObserve保留，回收清空。
- ThreatsReady，bool；可空，默认false；完整扫描成功后为true，异常保留false，未完成扫描禁止危机查询。
- ThreatBuilding，CrownBuildingDefinition；条件可空，默认null；逐建筑子图作用域，扫描finally清空。
- ThreatObserved/ThreatInvaded，bool；可空，默认false；当前建筑事实是否有效及是否被可占领敌军踏入，切建筑及finally清空。
- ThreatArrival，int；可空，默认int.MaxValue；当前建筑最早已观察敌军到达回合，默认表示查询范围内无法到达。
- ThreatHostilePower/ThreatFriendlyPower，long；可空，默认0；配置影响范围内生命加护盾总量。危机事实均为内部数据，由专用只读条件查询，不注册为图字段，回收清理。
- MilitaryObserved/MilitaryRefreshed/MilitarySquadsReady/MilitaryFrontsDispatched/MilitaryOrdersReady/MilitaryTacticsReady/MilitaryDefenseReady/MilitaryMembersReady，bool；可空，默认false；本次军事阶段完成状态，控制依赖及重复调用；Observe重新开始，回收清空，不持久化。
- MilitaryStrategyTask，string；来自角色 StrategyTask。旧 SquadSelectionTask 注册值为 null，当前图不再使用。
- SquadStrategyTask/SquadCommandTask，string；条件可空，无当前队时null；来自当前小队持久化的BehaviorTask/CommandTask，不再取角色的统一图键。成员图按StrategyUnit所属队读取，纯小队作用域读取StrategySquad。每次子图创建注册作用域字段，回池不保留队伍引用。
- MaxWaitTurns/StalledTurns，int；不可空，默认无角色时为0；注册字段，从当前StrategyRole读取会合等待与无进展阈值，刷新树通过Context来源引用。
- TaskProgressObserved/TaskDistance，bool/int；可空，默认false/int.MaxValue；当前单位刷新期间的距离事实，ObserveTaskProgress计算；切换到每个单位前、其它维护操作执行前、批次finally及Context回收时均清为默认值，避免沿用另一单位或旧目标的距离；不是持久进度记录。
- StrategyAssigned，bool；可空，默认false；true表示当前单位已有战略任务，与HasResult无关。
- DefensePositions，Dictionary<int,CrownCell>；可空集合，默认空；既有防守子图的单位标识到防守格映射，位置互不重叠。无条目时防守动作保持当前格；回收清空，不替代持久小队状态。






- ResourcePhase，ECrownResourcePhase；可空，默认Emergency；兼容旧阶段条件的内部字段，当前角色图不依赖外部阶段扫描。
- SavingResources，bool；默认 false；Save 成功写 true，终止当前全部投资扫描但不输出命令。每次 Choose 开始及回池均清 false。
- Development，CrownAiDevelopmentPlan；可空，默认空计划；保存本次目标、下一步骤、未付款总成本、情势事实、权重、维护与两项资源预留。目标身份与开始回合不由此字段跨决策保存。
- RecruitGroup，ECrownRecruitGroup；可空，默认Any；候选扫描期间的兵种类别限制，扫描结束恢复。
- RecruitScore，double；可空，默认0；当前建设位最佳经济候选分数，无有效候选时不可采用。
- Mobilization.Fact.* / Mobilization.Score / Mobilization.Scratch，double 黑板；仅动员逐候选评分作用域使用，规划结束清零，不保存。
- Mobilization.Fact.NeutralVillage，double 黑板；系统逐点评分前发布，已知中立且非大本营为真值，未知、己方、敌方和大本营为假值；模板评分延用当前点事实。
- Personality.Point* / Personality.NeutralVillageFormationBonus，double 黑板；角色 CSV 初始化注入，分别控制战略点评分系数及阈值、独立占村编队偏好；PointBase/Distance/HomeDistance/FoodIncome/GoldIncome/Friendly/Enemy/Neutral/Balanced/Disadvantage/Advantage/Busy/Secured/FriendlyPressure 是数值加减乘系数，PointBalanceLower/Upper、PointPressureEnemyPower 是条件阈值。所有键必须存在且类型匹配。
- ProductionRole 的 ResourceTask/DevelopmentTask 指定发展支付和目标规划图；固定编成评分键来自小队模板表 DecisionTask，已提交目标保存在小队状态。


- Mobilization.Fact.AssignedPower/AssignedSquads/GuardPower：double 黑板事实，默认0；逐战略点发布实际已派军力、有效队数和可见驻村军力。前两项来自本方持久小队，驻军仅来自 Enemies 观察列表。每点和规划结束重置。
- Mobilization.RequiredPower/CaptureNeeded：double，默认0；AiSharedCommonNeutralCaptureDemand 每次同步执行覆盖写入，分别为守军乘配置倍率及0/1增援需求，不跨规划保留。Personality.CapturePowerRatio/CaptureShortageBonus/CaptureSufficientPenalty 从角色CSV注入；前者大于0时启用战略点增援评分。


- Tactics.Fact.*，double黑板；仅姿态、目标、站位评分临时Context使用。System发布当前命令、集结、中心附近可见敌我军力、目标距离与方向，或单位职责/成员角色/姿态、主攻击标记、预计伤害与反击、击杀、剩余生命、有效军力、护甲、标签和站位进展/盟友/射程事实。目标与站位切换时覆盖对应事实；不暴露隐藏单位。
- Tactics.Config.* / Tactics.Unit.*，double黑板；分别从命令表/单位战术表的TaskBlackboardInjection注入，包含评分系数和softmax温度。每次评分使用独立池化Context，回池清理。
- Tactics.Score.Engage/Avoid/PassiveAvoid，double黑板；命令树输出三项姿态分数。System按本己方回合一次抽选并保存到小队Tactics/TacticsTurn；同回合改令不重抽。
- Tactics.Score / Tactics.KeepCurrent / Tactics.Allowed / Tactics.Scratch，double黑板；每次候选运行前重置。目标Score须为正才入池；站位Allowed非正排除，其余Score参与softmax，当前格KeepCurrent为正时保持。Scratch为图中乘加临时数。候选循环和抽样由System负责，图只处理事实与评分。


本轮动员事实新增Mobilization.Fact.NeutralNearBase、EnemyVillage、FriendlyBaseProximity、EnemyHomeSeparation。接近度使用占地间最近距离，远离度使用最近已知敌方大本营距离；逐候选清理。Personality.NeutralExpansionRange、NeutralBudgetFood、NeutralBudgetGold、AssemblyNeutralRange、EnemyVillageBonus、NearNeutralBonus由角色CSV注入。

战术目标事实新增KillProbability与ReloadMelee，随目标重建，站位候选再次发布；Tactics.Unit.MeleeFinishThreshold由单位战术CSV注入。候选结束清理事实，不删除人格参数。AiCampaign保存专项额度及本回合消费，CrownSquadState保存AssemblyObjective与已分配专项额度；生命周期与现有战局一致。

战术事实PrimaryRanged根据单位主攻击射程判断，不依赖当前攻击目标；AdjacentEnemies逐站位统计与候选占地相邻的已知存活敌人数，包含当前攻击目标。Tactics.Unit.AdjacentEnemyWeight由各单位战术CSV注入；上下文回池沿现有黑板清理生命周期。

- `ScoreStage`，`string`，当前评分层级；条件可空，评分中不可空，默认 null。
- `ScoreCandidate`，`string`，当前候选标识；条件可空，评分中不可空，默认 null。
- `ScoreTask`，`string`，当前评分图标识；条件可空，因素评分中不可空，汇总记录可空，默认 null。
- `ScoreLast`，`double`，本候选上一因素记录后的累计分数；可空，默认 0，允许有限正负数。

- `ScoreEvaluation`，`int`，本次候选评分的序号；可空，默认 0，未评分的固定候选使用 0，其余使用递增正数。

- `Ai.Fact.HalberdCount/PriestCount/MeleeCount`，double 黑板事实，不可空；当前焦点附近、在途及剩余生产订单中的友方戟兵、牧师和近战数量，空集合为零，不重复计数。近战不含飞行、远程或治疗者。
- `Ai.Fact.Neutral/EnemyVillage`，double 黑板事实，不可空；已知中立或敌方非大本营归属标记，假为零、真为一，未知与盟友不满足。
- `Ai.Fact.AssignedCount/AssignedPower/NeutralGuardPower/AssignedGuardRatio`，double 黑板事实，不可空；分别为已明确派往焦点的存活部队与剩余订单人数、合计战力、占据该点的可见中立守军战力及两者比值。订单战力按生产中口径折算，无守军时比值不用于增援奖励。
- `Personality.PointDistance/PointNeutral/PointEnemy/NeutralReinforcementBonus`，double 黑板参数，不可空；分别为寻路距离系数、中立据点和敌方普通据点基础偏好，以及已派中立攻占部队战力不足时的增援偏好，零表示该项无偏好。
- `Tactics.Fact.TargetShieldBroken`，double 黑板事实，条件可空；目标评分时不可空，真为一、假为零；仅有效护盾上限为正且当前盾耗尽时成立，默认无盾单位不满足。
- `Tactics.Fact.TargetValue`，double 黑板事实，条件可空；目标或攻击位置评分时不可空，完整单位战斗价值，非负；无目标时清零。
- `Tactics.Fact.DamageFraction`，double 黑板事实，条件可空；目标或攻击位置评分时不可空，主目标期望损耗除以当前生命、护盾与临时护盾之和，截断至零到一；治疗或无目标时为零，散射只计主目标。
- `Tactics.Fact.EffectivePower`，double 黑板事实，条件可空；目标或攻击位置评分时不可空，完整目标价值乘损耗比例，表示本次攻击的价值收益；治疗或无目标时为零。
- `Tactics.Unit.DamageFractionWeight`，double 黑板参数，条件可空；当前单位攻击收益评分时不可空，来自单位战术参数的比例权重；零表示不奖励此因素。

- `Tactics.Fact.Reloading`，double 黑板事实，不可空；本回合当前是否处于正式装填限制，假为零、真为一。
- `Tactics.Fact.NearObjective`，double 黑板事实，不可空；当前位置到最终任务据点占地是否在接战警戒范围内，无任务时为零。
- `Tactics.Fact.ActorMelee`，double 黑板事实，不可空；当前单位是否携带 Melee 标签，假为零、真为一；包括携带该标签的飞行近战单位。
- `Tactics.Fact.PositionMoveDistance/PositionProximity`，double 黑板事实，条件可空；落点评分时不可空，分别为当前位置到候选格的曼哈顿距离、距离加一后的倒数；当前位置距离为零且接近度最大。
- `Tactics.Fact.AdjacentAllies`，double 黑板事实，条件可空；落点评分时不可空，统计候选占地八邻域的存活友军数，排除自身及重叠，无支援为零。

- `Tactics.Fact.CaptureObjectiveCell`：double 黑板事实，落点评分时不可空；占领任务的候选占地与目标村庄相交时为一，否则为零；大本营不适用。

- `Tactics.Fact.AssaultingSettlement`：double 黑板事实，每次目标及赶路后攻击评分前由 TargetFacts 写入；非治疗目标占地与已知敌方或中立据点（含大本营）相交时为一，否则为零。归属仅取行动方 Intel；未知、自有及盟友据点不适用。
- `Tactics.Fact.FatalCounterPenalty`：double 黑板事实，同一入口按 AssaultingSettlement 选择当前兵种注入的 `Tactics.Unit.SettlementFatalCounterPenalty` 或 `Tactics.Unit.FatalCounterPenalty`；来源为共享战术 JSON 的 Units[].Parameters.Double。当前目标与赶路后评分图在 Survives 为零时通过 Add 累加该值，保留普通伤害、反击及其他因素。


- `Ai.Fact.Emergency`：double，发展评分时非空；己方据点本地劣势产生压力时为一，否则零。
- `Ai.Fact.Beneficiaries/BenefitScale/CostEfficiency`：double，科技评分时非空；受益对象数、覆盖饱和比例和费用效率，来源于当前匹配单位、村庄、军队收入效果与净收入。
- `Ai.Fact.NextTier/CompletedTechnologies/NearNeutral`：double，升本评分时非空；目标本级、已研发科技数、任意己方据点六格内存在已知中立村庄的标记。
- `Recruit.Fact.BaseScore/GoldBonus/GoldAffordable`：double，兵种候选作用域覆盖，普通补员、可选扩编及应急征兵共用。前两者来自当前角色名册条目 RecruitBias、GoldBonus；GoldAffordable 为候选金币费用为正且扣除预留后黄金足额的标记。共用 ScoreCandidate 写入后运行条目的 RecruitScoreTask，不给候选自身战斗力、每人口战力或成本效率评分。资格与真实支付继续在正式生产入口校验。
- `Recruit.Fact.EnemyPower/EnemyInfantryPower/EnemyInfantryShare`：double，同一候选作用域覆盖；来源为当前 Enemies 观察快照中敌方玩家存活且具有有限正 CombatPower 的记录，前两者分别为总战力、Infantry 标签部分，第三项为二者之比，无有效敌军时为零。排除中立、友军、死亡和无效战力记录，不直接读取不可见战场单位。
- `Recruit.Fact.EnemyInfantryBonus/EnemyInfantryThreshold`：double，同一候选作用域覆盖，来自角色名册条目；执政官图在奖励为正、敌军战力为正、步兵战力占比达到阈值时叠加。当前仅执政官持剑民兵配置奖励，镇长图不读取此偏好。
- `Ai.Fact.CostBurden`：double，科技候选作用域覆盖，使用预计净产出衡量费用；当前征兵不发布此因素。旧 Ai.Fact.AvailableFood/AvailableGold/StockFit/StockSpend/RecruitAffordable 和 Formation.Fact.* 不再由当前征兵入口发布。

- `Ai.Fact.NearestContested`：double，战略点评分时不可空；候选为已知中立或敌方且到己方据点的最小寻路距离在可达争夺候选中并列最短时为一，否则零。

- `Ai.Fact.OwnTurn`：double，升本评分时不可空；当前角色军队的己方回合数，从首回合一开始，在升本候选作用域覆盖。
- `Personality.UpgradeTurnScale`：double，男爵升本评分时不可空；由角色入口 Core.Parameters.Double 注入，作为 OwnTurn 的升本加分系数。每次评分独立计算，其他角色未引用该参数。

- `Ai.Fact.IncomeCoverageTurns/IncomeCoverageSpeed`：double 黑板事实，发展候选评分时不可空；成本分别除以对应净产出并向上取整后取最大回合数，零成本项为零，必要资源无净产出时回合值为负一、速度为零；可覆盖时速度为一除以至少一回合。净产出扣除维护与修复，不含库存。
- `Ai.Fact.ElapsedOwnTurns`：double 黑板事实，发展评分时不可空；max(0, OwnTurn-1)，商业行会时间因素读取。
- `Ai.TechMultiplier`：double 图内临时值，费用可覆盖分支先 Set 为一，再 Add 配置系数乘 IncomeCoverageSpeed，随后 Multiply Ai.Score；每次分支重新写入，不跨候选沿用。
- `Ai.Fact.EnemyInfantryShare/EnemyCounterShare`：double 黑板事实，兵种评分时不可空；目标观察范围内步兵战力、受候选兵种实际攻击克制的敌军战力占敌军总战力的比例；默认零，无敌军时为零，同一敌人不因多标签或多攻击重复计入。

- `Ai.Fact.HammerCount/BallistaCount`：double 点位事实，当前附近、已派往及剩余订单中的友方战锤兵/弩车人数；空集合为零，实际单位不重复计数，订单按剩余人数计。
- `Ai.Fact.MeleeCountShare`：double 点位事实，MeleeCount 除以至少为一的 Count；按人数而非战力，近战排除飞行及治疗。
- `Ai.Fact.BaseTier`：double 招募事实，当前军队正式大本营本级；无大本营时回退首级，在招募入口重新发布。
- `Ai.MeleeSupportBonus`：double 持弩民兵图临时值；超过近战人数门槛后先 Set 占比，再减门槛，分数节点读取该值并乘配置系数；每次分支重写。
- `Personality.PikeBaseBonus/PikeTierPenalty`：double 角色 CSV 注入；前者是持矛民兵基础奖励，后者在大本营二本及以上触发。当前镇长只有基础奖励，执政官只有升本扣分。


- AssemblyProtectedUnits，HashSet<int>；可空集合，默认空；当前据点观察仍有应急防守需要的空闲成员ID，编制匹配及可借用人口统计排除该集合。由PrepareAssemblyMembers在军事维护之前写入，防守结束时先释放旧职责；Context回池清空，不注册配置字段、不持久化。
- Front.Fact.TemplateBaseMaximum/TemplateExpected/TemplateMaximum，double；模板作用域内有效，来自当前角色、时代、永久属性及扩编概率的人口缓存。Expected使用定位人口区间中值估计。
- Front.Fact.TemplatePopulationBudget/EmergencyPopulationReserve，double；当前编制可用预算与真实应急预留，最终抽样预算再扣其他目标基础承诺。
- Front.Fact.TemplateExpectedBurden/TemplateEra/TemplateBaseRisk，double；分别为预计人口占预算比、编制解锁时代相对初始时代的增量、基础最高人口超过当前预算的比例；对应配置权重由角色front JSON注入。

- `Ai.Fact.TechnologyPriority`，double；条件可空，科技评分时不可空，默认零；本角色对当前科技的独立优先级。
- `Ai.Fact.CompletedTechnologies`，double；条件可空，升本评分时不可空，默认零；允许且已开放时代内的已完成科技数量。
- `Ai.Fact.CompletedCurrentTierTechnologies`，double；条件可空，升本评分时不可空，默认零；当前主城时代的已完成允许科技数量。
- `Ai.Fact.RequiredCurrentTierTechnologies`，double；条件可空，升本评分时不可空，默认零；本时代期望积累数量，不超过本时代允许的正式科技数量。
- `Tactics.Fact.KillMargin`，double；条件可空，有合法攻击或治疗候选时不可空，默认零；实际补刀概率减当前兵种 FinishThreshold 的差值，严格正值表示超过阈值，空目标时清零。
- `Tactics.Unit.FinishThreshold`，double；条件可空，牧师补刀评分时不可空，默认零；牧师允许追加补刀偏好的概率阈值，不作为正式攻击资格。

当前默认AiFiveLayerDecision使用AiPlan.Points保存长期支点/指派/生产目标；旧批次、预算和编制事实继续供兼容配置库使用，不由默认支点规划发布。

- Tactics.Unit.TargetGoalProgressWeight，double；兵种Parameters.Double注入的有限非负权重，零关闭方向奖励；该键不是Context枚举字段。


