# Crown AI 图集

## 1. Task图集概览

入口图：AiFiveLayerDecision

入口路径：Assets/Resources/Crown/Task/AiFiveLayerDecision.json。默认角色由独立支点规划输出普通命令，单位行为绑定TaskContextCrownUnit，评分绑定TaskContextCrownAi。状态与随机记忆保存在军队AiPlan.Points，临时Context只承载当前候选。默认入口接入角色旧升本评分图与跳过发展图；仅在没有已承诺升本目标时比较候选，选中后建立全额费用储备。其他旧发展、资金积累和军事批次图保留为兼容库。

原目标及赶路后图保留全部因素，根下顺序执行原完整子树和通用方向子图。方向与离开占领地的事实由TargetFacts发布，权重由兵种战术参数或图内因素配置提供；各兵种位置图的 capture_village_cell 因素奖励中立占领目标全部实际占地格，保留合法落点条件；不通过候选排除门槛时保持原值。

## 2. 入口图与关联图

### 入口图：AiFiveLayerDecision

- json路径：Assets/Resources/Crown/Task/AiFiveLayerDecision.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：既有Plan节点选择独立支点、通路、发展/生产与单位行动。
- 节点摘要：TaskBtRoot、TaskOnceCrownAiPlan。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；本图没有Blackboard字段引用。
- Blackboard来源摘要：未直接读取Blackboard。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：默认经济规划按角色 Core.UpgradeScoreTask 调用 AiMayorUpgradeScore、AiConsulUpgradeScore 或 AiBaronUpgradeScore，并与 AiSkipDevelopmentScore 比较；单位行为节点依兵种配置进入战术评分。

### 关联图：AiRepublicConsulHammerFormationScore

- json路径：Assets/Resources/Crown/Task/AiRepublicConsulHammerFormationScore.json。行为树绑定 TaskContextCrownAi。
- 图内职责：战锤编队评分，供编队 DecisionTask 引用。当前执政官编队表未绑定此图。
- 节点摘要：TaskBtRoot 通过 TaskNodeSequence 依次调用 TaskOnceRunImmediate 和两组 TaskOnceBlackboardNumber。
- 字段来源摘要：操作、权重及子图键使用 Value，敌方护甲和持盾单位数量使用 Blackboard。
- Blackboard来源摘要：动员过程发布 Mobilization.Fact.EnemyArmor 和 Mobilization.Fact.EnemyTag.ShieldBearer。评分图用 Mobilization.Scratch 暂存加权结果，累加至 Mobilization.Score。
- 后续图：评分开始时同步调用 AiSharedCommonFormationBudgetScore。

### 关联图：AiStrategicTargetDirectionScore

- json路径：Assets/Resources/Crown/Task/AiStrategicTargetDirectionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：Selector先检查原评分通过排除门槛，再Add方向事实乘权重并Log，随后按 TargetLeavesCaptureSite 扣除离开中立占领地的分数并独立记录；否则Add零成功回退。
- 节点摘要：TaskBtRoot、TaskNodeSelector、TaskNodeSequence、TaskConditionCompare、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Score、Tactics.Fact.TargetGoalProgress、Tactics.Unit.TargetGoalProgressWeight、Tactics.Fact.TargetLeavesCaptureSite。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：无静态RunImmediate子图；单位行为节点依兵种配置进入评分。

### 关联图：AiAfterMarchAttackScore

- json路径：Assets/Resources/Crown/Task/AiAfterMarchAttackScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireBowTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireBowTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireCatTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireCatTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireKntTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireKntTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireMagTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireMagTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireMilTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireMilTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpirePriTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpirePriTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Fact.Healing、Tactics.Fact.IsHealing、Tactics.Fact.KillMargin、Tactics.Fact.CounterDamage、Tactics.Fact.DutyDeviation、Tactics.Fact.Survives、Tactics.Fact.FatalCounterPenalty、Tactics.Fact.DamageFraction等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiStrategicTargetDirectionScore

### 关联图：AiEmpireSctTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireSctTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireSprTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireSprTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireSwdTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireSwdTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiEmpireWyvTargetScore

- json路径：Assets/Resources/Crown/Task/AiEmpireWyvTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiPriestAfterMarchScore

- json路径：Assets/Resources/Crown/Task/AiPriestAfterMarchScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Fact.Healing、Tactics.Fact.IsHealing、Tactics.Fact.KillMargin、Tactics.Fact.CounterDamage、Tactics.Fact.DutyDeviation、Tactics.Fact.Survives、Tactics.Fact.FatalCounterPenalty。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiStrategicTargetDirectionScore

### 关联图：AiRepublicBalTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicBalTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicCavTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicCavTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicHalTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicHalTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicHamTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicHamTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicPegTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicPegTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicPmilTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicPmilTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicSmilTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicSmilTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiRepublicXmilTargetScore

- json路径：Assets/Resources/Crown/Task/AiRepublicXmilTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiSharedFalconTargetScore

- json路径：Assets/Resources/Crown/Task/AiSharedFalconTargetScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：原评分完成后按顺序追加通用方向子图。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Unit.TargetBase、Tactics.Fact.Damage、Tactics.Unit.DamageWeight、Tactics.Fact.Healing、Tactics.Unit.HealingWeight、Tactics.Fact.KillProbability、Tactics.Unit.KillWeight、Tactics.Fact.CounterDamage、Tactics.Unit.CounterWeight、Tactics.Fact.EffectivePower等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors、AiStrategicTargetDirectionScore

### 关联图：AiSharedCommonUnitBehavior

- json路径：Assets/Resources/Crown/Task/AiSharedCommonUnitBehavior.json；驱动类型：行为树；绑定TaskContextCrownUnit。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeSequence、TaskOnceCrownUnitAction。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；本图没有Blackboard字段引用。
- Blackboard来源摘要：未直接读取Blackboard。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：无静态RunImmediate子图；单位行为节点依兵种配置进入评分。

### 关联图：AiEmpireMilPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireMilPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireSprPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireSprPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireBowPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireBowPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireSctPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireSctPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireSwdPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireSwdPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireMagPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireMagPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpirePriPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpirePriPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireKntPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireKntPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireCatPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireCatPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicPmilPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicPmilPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicSmilPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicSmilPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicXmilPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicXmilPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicCavPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicCavPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicHalPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicHalPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicHamPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicHamPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicBalPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicBalPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiSharedFalconPositionScore

- json路径：Assets/Resources/Crown/Task/AiSharedFalconPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiRepublicPegPositionScore

- json路径：Assets/Resources/Crown/Task/AiRepublicPegPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiEmpireWyvPositionScore

- json路径：Assets/Resources/Crown/Task/AiEmpireWyvPositionScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Progress、Tactics.Unit.ProgressWeight、Tactics.Fact.Armor、Tactics.Unit.ArmorWeight、Tactics.Fact.Allies、Tactics.Unit.AlliesWeight、Tactics.Fact.HasTarget、Tactics.Fact.TargetDistance、Tactics.Unit.RangeWeight、Tactics.Fact.CounterDamage等，完整键见同名.setting。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiFrontPositionFactors

### 关联图：AiMarchScore

- json路径：Assets/Resources/Crown/Task/AiMarchScore.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskConditionCompare。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.Duty、Tactics.Fact.GoalDistance、Tactics.Fact.Retreat、Tactics.Fact.Capturing。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：无静态RunImmediate子图；单位行为节点依兵种配置进入评分。

### 关联图：AiFrontPositionFactors

- json路径：Assets/Resources/Crown/Task/AiFrontPositionFactors.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskConditionCompare、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog、TaskOnceRunImmediate。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.AssemblyHolding、Front.Config.AssemblyHoldBonus、Tactics.Fact.HasTarget、Tactics.Fact.OperationAdvancing、Tactics.Fact.BStarApproachDistance、Tactics.Fact.BStarApproach、Front.Config.BStarApproachBonus。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：AiAttackOpportunityFactors

### 关联图：AiAttackOpportunityFactors

- json路径：Assets/Resources/Crown/Task/AiAttackOpportunityFactors.json；驱动类型：行为树；绑定TaskContextCrownAi。
- 图内职责：沿兵种配置执行原有行为、站位、行军或机会评分。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskConditionCompare、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog。
- 字段来源摘要：节点参数、数值操作、因素标识及调用键采用Value；因素值/倍率或条件数值采用Blackboard。
- Blackboard来源摘要：Tactics.Fact.FreeAttack、Front.Config.FreeAttackBonus、Tactics.Fact.AdvantageAttack、Front.Config.AdvantageAttackBonus、Tactics.Fact.AssemblyDisruption、Front.Config.AssemblyDisruptionPenalty、Tactics.Fact.DamageFraction、Tactics.Unit.DamageFractionWeight。 Tactics.Fact由候选发布，Tactics.Unit由兵种Parameters，Front.Config由角色战线参数注入；单位Policy由既有行为节点解释。
- 后续图：无静态RunImmediate子图；单位行为节点依兵种配置进入评分。


### 关联图：AiMayorUpgradeScore / AiConsulUpgradeScore / AiBaronUpgradeScore

- json路径：Assets/Resources/Crown/Task/ 下各同名 json；驱动类型：行为树；绑定 TaskContextCrownAi。
- 进入条件：默认经济规划每己方回合一次，主城可继续升级且尚无已承诺目标；入口 key 读取角色 Core.UpgradeScoreTask。
- 图内职责：执政官的基础升本加分高于镇长。三张图分别执行角色升本因素，在紧急排除前按附近中立占领的派遣战力缺口扣分并记录；紧急排除仍覆盖最终分数。
- 节点摘要：沿用 TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskConditionCompare、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog。新增因素只复用既有类型。
- 字段来源摘要：缺口值取 Blackboard 的 Ai.Fact.NeutralCaptureShortage；分数键、数值操作、扣分倍率、因素标识和本地化键取 Value；既有角色参数来源保留。
- Blackboard来源摘要：UpgradeScore 每候选覆盖 Ai.Fact.CompletedTechnologies、CompletedCurrentTierTechnologies、RequiredCurrentTierTechnologies、Affordable、IncomeGold、OwnTurn、Emergency 和 NeutralCaptureShortage。角色参数由 Initialize 注入。
- 后续图：无；输出 Ai.Score，与研究、建设及跳过候选共同参与发展抽选。只有选中升本才保存目标与全额费用储备；后续攒钱阶段不再抽选。

### 关联图：AiSkipDevelopmentScore

- json路径：Assets/Resources/Crown/Task/AiSkipDevelopmentScore.json；驱动类型：行为树；绑定 TaskContextCrownAi。
- 进入条件：与角色升本图在同次未承诺目标判定中运行。
- 图内职责：保留原跳过发展候选评分，供升本决策比较。
- 节点摘要：TaskBtRoot、TaskNodeParallel、TaskNodeSequence、TaskOnceBlackboardNumber、TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、操作、候选分数、因素标识、本地化键均为 Value。
- Blackboard来源摘要：CrownAiScoring 为独立候选清零 Ai.Score，图内写入并记录结果。
- 后续图：无。



