# Crown AI 图集

## 1. Task图集概览

入口图：AiFiveLayerDecision

入口路径：`Assets/Resources/Crown/Task/AiFiveLayerDecision.json`。角色 GrandStrategyTask 启动发展与资源合并后的分层决策；评分使用 TaskContextCrownAi，单位选择使用 TaskContextCrownUnit。输出普通行动和可独立读取的因素、概率记录。军事规划通过角色战线策略生成并提交批次；原战略点和散兵生产入口只用于紧急防守。批次完成后释放现有部队；没有合法单位行动时结束回合。

共和国两角色的研发 JSON 显式覆盖为 AiRepublicTechnologyScore；帝国男爵通过 AiBaronTechnologyScore 同步复用此通用评分，并追加解锁骑士前的研究让步。下列 AiTechnology_* 图仍由共享研发默认映射保留，当前角色不通过 ResearchScores 调用这些默认图；其节点说明记录保留资产本身的语义。

当前兵种目标图及两张赶路后评分图的致命反击分支均为额外扣分：Survives 为零时，由 TaskOnceBlackboardNumber 以 Add、Scale=1 累加 Blackboard 来源 `Tactics.Fact.FatalCounterPenalty`，保留原日志。该事实由 TargetFacts 在每次目标评分前写入，按目标是否位于已知敌方或中立据点选择 Units[].Parameters.Double 中的 `Tactics.Unit.SettlementFatalCounterPenalty` 或 `Tactics.Unit.FatalCounterPenalty`；未知、自有和盟友据点采用普通值。普通反击伤害等因素继续计算；无新增图、节点类型或跨图调用。

## 2. 入口图与关联图

### 入口图：AiFiveLayerDecision

- json 路径：`Assets/Resources/Crown/Task/AiFiveLayerDecision.json`。
- 驱动类型：行为树。
- 图内职责：输出本次普通行动；维护每己方回合保底储蓄的科技资金，保护普通及应急征兵预算，研发和升本按总库存支付。
- 节点摘要：Root 连接 TaskOnceCrownAiPlan。
- 字段来源摘要：无自定义字段。
- Blackboard来源摘要：角色 Blackboard 注入及各层实时事实。
- 可能打开的关联图：以下科技、升本、作战提案、战线数量与身份、出征资格及单位评分图；驻军容量、旧战略点和散兵造兵评分仅供紧急防守使用。

### 关联图：AiTechnology_empire_serfdom

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_serfdom.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_bodkin_arrow

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_bodkin_arrow.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_heroic_epic

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_heroic_epic.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 对应候选评分调用。
- 图内职责：累计 techbase、techcoverage、techfit、techcost、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.BenefitScale`、`Ai.Fact.CostEfficiency`、`Ai.Fact.Emergency`、`Ai.Fact.ResourceFit`；由发展或募兵候选作用域发布。
- 条件语义：有效科技约 50–100 分；无受益对象或紧急态覆盖 -1000。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_horse_armor

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_horse_armor.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_court_mages

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_court_mages.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_chainmail

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_chainmail.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_iron_shield

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_iron_shield.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_horse_breeding

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_horse_breeding.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_quenching

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_quenching.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_state_church

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_state_church.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_thumb_ring

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_thumb_ring.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_barbs

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_barbs.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_conscription

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_conscription.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_forced_march

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_forced_march.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_trinity

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_trinity.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_tithe

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_tithe.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_bloodline

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_bloodline.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_longbow

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_longbow.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_supplies

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_supplies.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_alchemy

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_alchemy.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_scatter

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_scatter.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_crop_rotation

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_crop_rotation.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_smelting

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_smelting.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_aerial_combat

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_aerial_combat.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_dive

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_dive.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_empire_light_leather_armor

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_empire_light_leather_armor.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_merchant_guild

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_merchant_guild.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 merchantbase、merchantturns、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.ElapsedOwnTurns`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：商业行会按基础和已过己方回合累加，不使用数量封顶分支。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_town_garrison

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_town_garrison.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_high_spirits

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_high_spirits.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_free_city

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_free_city.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_crossbow_mechanism

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_crossbow_mechanism.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_citizen_stadium

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_citizen_stadium.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_enlistment

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_enlistment.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_smith_guild

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_smith_guild.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_justification

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_justification.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 对应候选评分调用。
- 图内职责：累计 techbase、techcoverage、techfit、techcost、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.BenefitScale`、`Ai.Fact.CostEfficiency`、`Ai.Fact.Emergency`、`Ai.Fact.ResourceFit`；由发展或募兵候选作用域发布。
- 条件语义：有效科技约 50–100 分；无受益对象或紧急态覆盖 -1000。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_missionary_zeal

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_missionary_zeal.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_horse_guild

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_horse_guild.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_civic_duty

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_civic_duty.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_academy

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_academy.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 对应候选评分调用。
- 图内职责：累计 techbase、techcoverage、techfit、techcost、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.BenefitScale`、`Ai.Fact.CostEfficiency`、`Ai.Fact.Emergency`、`Ai.Fact.ResourceFit`；由发展或募兵候选作用域发布。
- 条件语义：有效科技约 50–100 分；无受益对象或紧急态覆盖 -1000。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_pike_formation

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_pike_formation.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_armor_shred

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_armor_shred.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_bloodline

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_bloodline.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_professional_army

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_professional_army.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_wartime_law

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_wartime_law.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_industrial_guild

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_industrial_guild.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_in_fathers_name

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_in_fathers_name.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_agriculture_guild

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_agriculture_guild.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 对应候选评分调用。
- 图内职责：累计 techbase、techcoverage、techfit、techcost、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.BenefitScale`、`Ai.Fact.CostEfficiency`、`Ai.Fact.Emergency`、`Ai.Fact.ResourceFit`；由发展或募兵候选作用域发布。
- 条件语义：有效科技约 50–100 分；无受益对象或紧急态覆盖 -1000。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_tower_shield

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_tower_shield.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_select_feed

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_select_feed.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_veterinarian

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_veterinarian.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiTechnology_republic_anti_magic_training

- json 路径：`Assets/Resources/Crown/Task/AiTechnology_republic_anti_magic_training.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 科技候选评分调用。
- 图内职责：累计 benefitcount、benefitcap、incomemultiplier、incomeunavailable、nobeneficiary、emergency。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通分 Add，费用倍率用 Set/Add 构造临时值后 Multiply；硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Ai.Fact.Beneficiaries`、`Ai.Fact.Emergency`、`Ai.Fact.IncomeCoverageSpeed`、`Ai.Fact.IncomeCoverageTurns`、`Ai.TechMultiplier`；事实由候选作用域发布，Ai.TechMultiplier 由当前倍率分支写入。
- 条件语义：按受益数量累加并封顶，数量与封顶分支互斥。成本可覆盖时，倍率为一加配置系数乘覆盖速度；必要资源无净产出时保持原分。日志记录覆盖回合、倍率及实际分差；无对象与紧急状态末尾硬排除。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。

### 关联图：AiMayorUpgradeScore

- json 路径：`Assets/Resources/Crown/Task/AiMayorUpgradeScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 图内职责：按已完成科技逐项积累升本偏好，考虑当前时代研发成熟度、库存支付能力与危机。
- 节点摘要：Root（TaskBtRoot）→ Factors（TaskNodeParallel，跳过不可进入分支）→ 独立因素 Sequence → TaskOnceBlackboardNumber / TaskOnceCrownAiScoreLog。
- 字段来源摘要：ScoreKey、Operation、FactorId 和 LocKey 为 Value；因素值来自 Value 或 Blackboard；各因素使用 Add，致命反击保留其他已累计因素，所有条件独立。
- Blackboard来源摘要：Ai.Fact.CompletedTechnologies、CompletedCurrentTierTechnologies、RequiredCurrentTierTechnologies、Affordable、Emergency，由 Development 当前升本候选发布。
- 条件语义：当前时代已完成数量小于期望时扣分；危机末尾排除。角色最大主城时代由正式候选资格限制；不再依靠部队数量及回合累加。
- 后续图：无；返回原评分抽样入口。

### 关联图：AiConsulUpgradeScore

- json 路径：`Assets/Resources/Crown/Task/AiConsulUpgradeScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 图内职责：按已完成科技逐项积累升本偏好，考虑当前时代研发成熟度、库存支付能力与危机。
- 节点摘要：Root（TaskBtRoot）→ Factors（TaskNodeParallel，跳过不可进入分支）→ 独立因素 Sequence → TaskOnceBlackboardNumber / TaskOnceCrownAiScoreLog。
- 字段来源摘要：ScoreKey、Operation、FactorId 和 LocKey 为 Value；因素值来自 Value 或 Blackboard；各因素使用 Add，致命反击保留其他已累计因素，所有条件独立。
- Blackboard来源摘要：Ai.Fact.CompletedTechnologies、CompletedCurrentTierTechnologies、RequiredCurrentTierTechnologies、Affordable、Emergency，由 Development 当前升本候选发布。
- 条件语义：当前时代已完成数量小于期望时扣分；危机末尾排除。角色最大主城时代由正式候选资格限制；不再依靠部队数量及回合累加。
- 后续图：无；返回原评分抽样入口。

### 关联图：AiStrategicPointScore

新增 nearest_contested Sequence：NearestContested == 1 且 Full == 0 时加 40，随后用 CROWN_AI_FACTOR_NEAREST_CONTESTED 记录日志。只比较可达中立/敌方目标，按最近己方据点的寻路距离判断，并列均命中。

- json 路径：`Assets/Resources/Crown/Task/AiStrategicPointScore.json`。
- 驱动类型：行为树。
- 进入条件：对应配置的候选评分；图内职责：累计 point_value、point_distance、balanced、disadvantage、advantage、guard_front、full_garrison、neutral_point、enemy_village、neutral_reinforcement。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel；各因素 Sequence 携带独立条件，TaskOnceBlackboardNumber 累计数值，TaskOnceCrownAiScoreLog 记录实际变化。
- 字段来源摘要：Key、FactorId、LocKey 为 Value；Value/Scale 为配置参数或下列 Blackboard 事实与权重；SkipUnavailableChildren 为 true。
- Blackboard来源摘要：`Ai.Fact.Advantage`、`Ai.Fact.AssignedCount`、`Ai.Fact.AssignedGuardRatio`、`Ai.Fact.Balanced`、`Ai.Fact.Disadvantage`、`Ai.Fact.Distance`、`Ai.Fact.EnemyVillage`、`Ai.Fact.FrontDistance`、`Ai.Fact.Full`、`Ai.Fact.Guard`、`Ai.Fact.Neutral`、`Ai.Fact.NeutralGuardPower`、`Ai.Fact.Value`、`Personality.NeutralReinforcementBonus`、`Personality.PointDistance`、`Personality.PointEnemy`、`Personality.PointNeutral`；Ai.Fact.* 由五层观察发布，Tactics.Fact.* 由战术候选预览发布，Tactics.Unit.* 来自单位战术 CSV 注入，Personality.* 来自角色 CSV Blackboard 注入。
- 条件语义：Neutral 仅表示已知中立；EnemyVillage 不含敌方大本营与盟友。距离与两类基础据点偏好按角色独立配置，镇长较弱；NeutralReinforcement 在已有派兵但战力不足守军配置倍数时加分，两个角色同权重。Full 排除时其他因素均不执行。
- 后续图：无；调用者收集分数并抽样。

### 关联图：AiRecruit_IMP_MIL（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_MIL.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_SPR（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_SPR.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_BOW（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_BOW.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_SCT（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_SCT.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_SWD（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_SWD.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_MAG（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_MAG.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_PRI（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_PRI.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、need_priest、priest_needs_melee、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeCount`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.PriestCount`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_KNT（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_KNT.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_CAT（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_CAT.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_PMIL（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_PMIL.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 节点摘要：Root → Parallel → 独立条件 Sequence → BlackboardNumber → ScoreLog。
- 图内职责：recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable、enemycomposition、tierpenalty、rolebase。
- 字段来源摘要：因素、日志与常量来自 Value；事实、角色系数及临时计算值来自 Blackboard；SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.BaseTier`、`Ai.Fact.CostBurden`、`Ai.Fact.EnemyCounterShare`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`、`Personality.PikeBaseBonus`、`Personality.PikeTierPenalty`。。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留反制、驻守及库存因素；按角色配置增加基础分，在二本及以上按角色参数扣分；镇长仅基础奖励，执政官仅升本扣分。 每项独立 LocKey 记录实际分差。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_SMIL（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_SMIL.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable、enemycomposition。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通因素 Add，硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.EnemyInfantryShare`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种、友军构成、驻守和库存因素；敌军构成超过门槛后按战力占比线性加分。长戟兵保留缺员补充因素，旧骑兵固定加分不再叠加。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_XMIL（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_XMIL.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 节点摘要：Root → Parallel → 独立条件 Sequence → BlackboardNumber → ScoreLog。
- 图内职责：recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable、meleesupport。
- 字段来源摘要：因素、日志与常量来自 Value；事实、角色系数及临时计算值来自 Blackboard；SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeCountShare`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`、`Ai.MeleeSupportBonus`。。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留现有因素；近战数量占比超过门槛后 Set/Add 计算超过部分，再按系数加入分数。 每项独立 LocKey 记录实际分差。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_CAV（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_CAV.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_XCAV（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_XCAV.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_HAL（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_HAL.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、need_halberd、stockfit、stockspend、stockaffordable、enemycomposition。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值为 Value 或 Blackboard；普通因素 Add，硬排除 Set；SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.EnemyCounterShare`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.HalberdCount`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种、友军构成、驻守和库存因素；敌军构成超过门槛后按战力占比线性加分。长戟兵保留缺员补充因素，旧骑兵固定加分不再叠加。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_HAM（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_HAM.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 节点摘要：Root → Parallel → 独立条件 Sequence → BlackboardNumber → ScoreLog。
- 图内职责：recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable、hammermissing。
- 字段来源摘要：因素、日志与常量来自 Value；事实、角色系数及临时计算值来自 Blackboard；SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.HammerCount`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留现有因素；目标点战锤兵缺员时加分，计入附近、在途与剩余订单。 每项独立 LocKey 记录实际分差。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_BAL（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_BAL.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 节点摘要：Root → Parallel → 独立条件 Sequence → BlackboardNumber → ScoreLog。
- 图内职责：recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable、ballistamissing。
- 字段来源摘要：因素、日志与常量来自 Value；事实、角色系数及临时计算值来自 Blackboard；SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.BallistaCount`、`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留现有因素；目标点弩车缺员时加分，计入附近、在途与剩余订单。 每项独立 LocKey 记录实际分差。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_FALCON（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_FALCON.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_REP_PEG（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_REP_PEG.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiRecruit_IMP_WYV（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiRecruit_IMP_WYV.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计 recruit_base、recruit_power、recruit_cost、need_melee、need_ranged、need_flying、militia_guard、stockfit、stockspend、stockaffordable。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Ai.Fact.CostBurden`、`Ai.Fact.FlyingShare`、`Ai.Fact.Guard`、`Ai.Fact.MeleeShare`、`Ai.Fact.Militia`、`Ai.Fact.RangedShare`、`Ai.Fact.RecruitAffordable`、`Ai.Fact.StockFit`、`Ai.Fact.StockSpend`、`Ai.Fact.UnitFlying`、`Ai.Fact.UnitMelee`、`Ai.Fact.UnitPower`、`Ai.Fact.UnitRanged`。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 条件语义：保留原兵种与目标偏好，追加可支配资源结构、消耗与可支付因素；牧师所有普通因素继续受近战人数条件保护。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。


### 关联图：AiMarchScore

- json 路径：`Assets/Resources/Crown/Task/AiMarchScore.json`。
- 驱动类型：行为树。
- 进入条件：对应配置的候选评分；图内职责：累计 march_base、march_goal、march_retreat、march_capture。
- 节点摘要：Root 为 TaskBtRoot；Factors 为 TaskNodeParallel；各因素 Sequence 携带独立条件，TaskOnceBlackboardNumber 变更数值，TaskOnceCrownAiScoreLog 记录实际变化。
- 字段来源摘要：Key、FactorId、LocKey 为 Value；Value/Scale 为固定参数或下列 Blackboard 事实及权重；SkipUnavailableChildren 为 true。
- Blackboard来源摘要：`Tactics.Fact.Capturing`、`Tactics.Fact.Duty`、`Tactics.Fact.GoalDistance`、`Tactics.Fact.Retreat`；Ai.Fact.* 来自五层观察，Tactics.Fact.* 来自正式战术预览，Tactics.Unit.* 来自单位战术表注入。
- 后续图：无；调用者收集分数并抽样。

### 关联图：AiAfterMarchAttackScore

- json 路径：`Assets/Resources/Crown/Task/AiAfterMarchAttackScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireMilTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireMilTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireMilPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireMilPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireSprTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireSprTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireSprPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireSprPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireBowTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireBowTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireBowPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireBowPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireSctTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireSctTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireSctPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireSctPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireSwdTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireSwdTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireSwdPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireSwdPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireMagTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireMagTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireMagPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireMagPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpirePriTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpirePriTargetScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 图内职责：累计牧师基础、实际伤害、主目标期望损耗比例、对应完整战斗价值收益、有效治疗、治疗机会、补刀机会、反击及职责偏移，追加可配置的致命反击扣分。治疗的两项攻击收益为零。
- 节点摘要：Root（TaskBtRoot）→ Factors（TaskNodeParallel，跳过不可进入分支）→ 独立因素 Sequence → TaskOnceBlackboardNumber / TaskOnceCrownAiScoreLog。
- 字段来源摘要：ScoreKey、Operation、FactorId 和 LocKey 为 Value；因素值来自 Value 或 Blackboard；各因素使用 Add，致命反击保留其他已累计因素，所有条件独立。
- Blackboard来源摘要：Tactics.Unit.TargetBase、DamageFractionWeight、PowerWeight 来自共享战术 JSON；Tactics.Fact.Damage、DamageFraction、EffectivePower、Healing、IsHealing、KillProbability、KillMargin、CounterDamage、DutyDeviation、Survives 来自实际战术预览和候选位置。KillMargin 在业务发布前先以真实概率减 FinishThreshold。追加的 attack_yield_seq 顺序执行比例累加及 damage_fraction 日志、有效价值累加及 target_power 日志。
- 条件语义：有效治疗必须 IsHealing 为真且 Healing 为正；补刀奖励要求非治疗且 KillMargin 严格为正。普通机会进攻及旧击杀门槛不再叠加；仍由原 softmax 比较，无强制补刀。
- 后续图：无；返回原评分抽样入口。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpirePriPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpirePriPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireKntTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireKntTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireKntPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireKntPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireCatTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireCatTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireCatPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireCatPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicPmilTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicPmilTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicPmilPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicPmilPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicSmilTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicSmilTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicSmilPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicSmilPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicXmilTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicXmilTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、reload_finish_excluded。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.ReloadMelee`、`Tactics.Fact.Reloading`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 末尾 reload_finish_excluded 对装填中近战补刀概率不足阈值的候选直接覆盖排除分数，记录实际差值，不被其他加分抵消。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicXmilPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicXmilPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support、reload_finish_excluded。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.ReloadMelee`、`Tactics.Fact.Reloading`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。 末尾 reload_finish_excluded 对装填中近战补刀概率不足阈值的候选直接覆盖排除分数，记录实际差值，不被其他加分抵消。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicCavTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicCavTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicCavPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicCavPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicXcavTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicXcavTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged、reload_finish_excluded。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.ReloadMelee`、`Tactics.Fact.Reloading`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。 末尾 reload_finish_excluded 对装填中近战补刀概率不足阈值的候选直接覆盖排除分数，记录实际差值，不被其他加分抵消。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicXcavPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicXcavPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support、reload_finish_excluded。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.ReloadMelee`、`Tactics.Fact.Reloading`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。 末尾 reload_finish_excluded 对装填中近战补刀概率不足阈值的候选直接覆盖排除分数，记录实际差值，不被其他加分抵消。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicHalTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicHalTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、preferred_cavalry、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Cavalry`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicHalPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicHalPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicHamTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicHamTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicHamPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicHamPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicBalTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicBalTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicBalPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicBalPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiSharedFalconTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiSharedFalconTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiSharedFalconPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiSharedFalconPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiRepublicPegTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicPegTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiRepublicPegPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiRepublicPegPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiEmpireWyvTargetScore

- json 路径：`Assets/Resources/Crown/Task/AiEmpireWyvTargetScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 target_base、damage、healing、kill、counter、target_power、deviation、fatal_counter、broken_shield、kill_half、kill_likely、counter_tag、hunt_ranged。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.CounterBonus`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.Damage`、`Tactics.Fact.DutyDeviation`、`Tactics.Fact.EffectivePower`、`Tactics.Fact.Healing`、`Tactics.Fact.IsHealing`、`Tactics.Fact.KillProbability`、`Tactics.Fact.Survives`、`Tactics.Fact.TargetShieldBroken`、`Tactics.Fact.TargetTag.Ranged`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.DamageWeight`、`Tactics.Unit.DeviationWeight`、`Tactics.Unit.HealingWeight`、`Tactics.Unit.KillWeight`、`Tactics.Unit.PowerWeight`、`Tactics.Unit.TargetBase`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：kill_half 与 kill_likely 分别在补刀概率达到对应阈值时叠加；counter_tag 读取本次攻击真实克制加成；这些因素及 broken_shield 不作用于治疗。 hunt_ranged 在本兵种图中独立读取 TargetTag.Ranged，不依赖外挂加分。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。
- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiEmpireWyvPositionScore

占领村庄因素：InRange == 1 且 CaptureObjectiveCell == 1 时，加 60 分并记录 `capture_village_cell`（`CROWN_AI_FACTOR_CAPTURE_VILLAGE_CELL`）。该 Sequence 位于 Parallel 首位，不覆盖后续硬排除。

- json 路径：`Assets/Resources/Crown/Task/AiEmpireWyvPositionScore.json`。
- 驱动类型：行为树。
- 进入条件：对应候选评分；图内职责：累计 position_progress、position_armor、position_allies、position_range、position_counter、position_adjacent、out_of_range、close_engagement、adjacent_support。
- 节点摘要：TaskBtRoot 连接 TaskNodeParallel，各因素为独立条件的 Sequence，依次执行 TaskOnceBlackboardNumber 与 TaskOnceCrownAiScoreLog。
- 字段来源摘要：分数键、因素名与 LocKey 为 Value；数值与倍率为图中参数或 Blackboard；硬排除使用 Set 覆盖，普通因素使用 Add；SkipUnavailableChildren=true。
- Blackboard来源摘要：`Tactics.Fact.ActorMelee`、`Tactics.Fact.AdjacentAllies`、`Tactics.Fact.AdjacentEnemies`、`Tactics.Fact.Allies`、`Tactics.Fact.Armor`、`Tactics.Fact.CounterDamage`、`Tactics.Fact.HasTarget`、`Tactics.Fact.InRange`、`Tactics.Fact.IsHealing`、`Tactics.Fact.NearObjective`、`Tactics.Fact.PositionProximity`、`Tactics.Fact.PrimaryRanged`、`Tactics.Fact.Progress`、`Tactics.Fact.TargetDistance`、`Tactics.Unit.AdjacentEnemyWeight`、`Tactics.Unit.AlliesWeight`、`Tactics.Unit.ArmorWeight`、`Tactics.Unit.CounterWeight`、`Tactics.Unit.ProgressWeight`、`Tactics.Unit.RangeWeight`；Ai.Fact.* 由五层规划发布，Tactics.Fact.* 由单位与攻击预览、候选落点发布；Tactics.Unit.* 来自单位战术 CSV，Personality.* 来自角色 CSV。
- 条件语义：close_engagement 在最终任务据点附近且已选非治疗攻击目标时读取位置接近度；adjacent_support 对近战单位的八邻域友军支援加分。不可触及目标的落点保持排除。
- 后续图：无；调用者收集最终分数并抽样。部分兵种目标图同时由单位表配置为赶路后攻击图。

### 关联图：AiGarrisonCapacity

- json 路径：`Assets/Resources/Crown/Task/AiGarrisonCapacity.json`。
- 驱动类型：行为树。
- 进入条件：对应配置的候选评分；图内职责：累计 capacity_cells、capacity_front、capacity_value。
- 节点摘要：Root 为 TaskBtRoot；Factors 为 TaskNodeParallel；各因素 Sequence 携带独立条件，TaskOnceBlackboardNumber 变更数值，TaskOnceCrownAiScoreLog 记录实际变化。
- 字段来源摘要：Key、FactorId、LocKey 为 Value；Value/Scale 为固定参数或下列 Blackboard 事实及权重；SkipUnavailableChildren 为 true。
- Blackboard来源摘要：`Ai.Fact.Cells`、`Ai.Fact.FrontDistance`、`Ai.Fact.Value`；Ai.Fact.* 来自五层观察，Tactics.Fact.* 来自正式战术预览，Tactics.Unit.* 来自单位战术表注入。
- 后续图：无；调用者收集分数并抽样。

### 关联图：AiSharedCommonUnitBehavior

- json 路径：`Assets/Resources/Crown/Task/AiSharedCommonUnitBehavior.json`。
- 驱动类型：行为树。
- 进入条件：单位需要行动且无角色覆盖。
- 图内职责：执行单位 Plan 策略。
- 节点摘要：根与 Sequence 连接 TaskOnceCrownUnitAction。
- 字段来源摘要：Policy <- Value.Plan。
- Blackboard来源摘要：角色配置和对应单位战术配置。
- 后续图：单位 TargetTask、PositionTask、AiMarchScoreTask、AiAfterMarchAttackTask。

### 关联图：AiSkipDevelopmentScore

- json 路径：`Assets/Resources/Crown/Task/AiSkipDevelopmentScore.json`。
- 驱动类型：行为树；绑定 TaskContextCrownAi，由 CrownAiFiveLayers 对应候选评分调用。
- 图内职责：累计 skipdevelopment。
- 节点摘要：Root → Parallel → 独立 Sequence（条件、BlackboardNumber、ScoreLog）。
- 字段来源摘要：分数键、因素名和 LocKey 为 Value；数值来源为 Value 或 Blackboard；普通因素 Add，硬排除 Set，SkipUnavailableChildren=true。
- Blackboard来源摘要：；由发展或募兵候选作用域发布。
- 条件语义：跳过科研或升本的固定 100 分候选。
- 后续图：无；调用者执行累计保留概率筛选与二次归一化抽选。


### 关联图：AiFrontOperationPlanning

- json 路径：Assets/Resources/Crown/Task/AiFrontOperationPlanning.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi；由角色战线策略的 PlanningTask 引用。
- 图内职责：按目标、空闲前线来源和生产支援顺序生成临时战线；仍有人口和空闲来源时继续生成，允许同时集结。随后复核来源/生产点互斥和人口并原子提交，不直接执行游戏命令。
- 节点摘要：Root → Sequence → TaskOnceCrownOperationCandidates、TaskOnceCrownCommitOperation。
- 字段来源摘要：Candidates.PolicyId ← Context.FrontPolicyId；Commit 无配置字段。
- Blackboard来源摘要：Front.Config 由策略配置注入，Front.Fact 由当前候选发布；OperationProposal 为短期借用状态。
- 后续图：策略行引用的价值、目标、来源、生产支援、路数、模板与出征资格图。

### 关联图：AiFrontPointValue

- json 路径：Assets/Resources/Crown/Task/AiFrontPointValue.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：据点价值候选评分。
- 图内职责：将正式毛产出及完整建设潜力分别乘配置权重，输出 Front.Value。
- 节点摘要：Root → Parallel → 因素 Sequence（BlackboardNumber、ScoreLog）。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.FoodWeight`、`Front.Config.GoldWeight`、`Front.Config.UpgradeWeight`、`Front.Fact.FoodProduction`、`Front.Fact.GoldProduction`、`Front.Fact.UpgradePotential`。事实由对应候选或集结查询发布，参数来自策略注入。
- 后续图：结果供目标评分读取。
- 因素标识：`food`、`gold`、`upgrades`。


### 关联图：AiFrontTargetScore

- json 路径：Assets/Resources/Crown/Task/AiFrontTargetScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：对当前有可行空闲前线来源的已知敌方前线或中立边界目标，按目标 ID 去重评分。
- 图内职责：输出 Front.Score；比较价值、距离、中立、侧袭、已有投入和集结行程。中立目标按通行距离获得线性递减且最低为零的接近奖励，非中立目标保留原距离扣分；不使用最近中立目标或开局回合条件。尚未取得原始中立点且已知双方大本营时，比较本方距离优势。仅绕袭已锁定时，已知敌方非绕袭前线获得恢复因素。
- 节点摘要：Root → Parallel → 独立条件因素 Sequence。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.AssemblyTravelWeight`、`Front.Config.DistanceWeight`、`Front.Config.HomeDistanceWeight`、`Front.Config.NeutralBonus`、`Front.Config.RepeatPenalty`、`Front.Config.SideRaidPenalty`、`Front.Config.ValueWeight`、`Front.Fact.AssemblyTravel`、`Front.Fact.CommittedPopulation`、`Front.Fact.Distance`、`Front.Fact.HomeDistanceAdvantage`、`Front.Fact.HomeKnown`、`Front.Fact.IsNeutral`、`Front.Fact.NeutralDistanceReward`、`Front.Fact.SideRaid`、`Front.Fact.Value`。事实由对应候选或集结查询发布，参数来自策略注入。TargetScore 使用策略参数 `Front.Config.NeutralDistanceBonus/NeutralDistanceDecay` 与正式平原步兵成本折算距离，逐候选生成非负奖励；图中以 Add、Scale=1 累加并记录 `neutral_distance`。
- 后续图：按目标 ID 去重参与目标身份 Softmax；选定目标后运行 AiFrontSourceScore，再运行 AiFrontProductionSupportScore。当前距离输入为可行空闲前线来源的最小 G 值，集结行程输入归零，来源差异留给独立来源评分；SideRaid 为零，新目标不扩展后方绕袭点。
- 补充黑板：`Front.Fact.OwnNeutralSecured`、`Front.Fact.RaidOnlyLocked`、`Front.Config.FrontContinuationBonus`；前者由初始中立归属及当前情报产生，后两者保留对旧绕袭状态的目标恢复判断。
- 中立派遣饱和因素：读取逐候选发布的 `Front.Fact.NeutralCommittedPower/NeutralGuardPower/NeutralGuardKnown`；仅已知中立目标进入，先将守军战力乘 `Front.Config.NeutralCommittedPowerRatio` 写入 `Front.NeutralRequiredPower`，再由 SkipUnavailableChildren 的 Parallel 承接条件 Sequence。已出征存活战力为正且达到阈值时，以 Add、Scale=1 累加 `Front.Config.NeutralSufficientPenalty` 并记录 `neutral_force_sufficient`；未满足时跳过该因素，其他因素仍成功完成。战力与守军知识来自同目标活动批次，筹备/订单不计已出征战力；参数来自各角色策略注入。

### 关联图：AiFrontSourceScore

- json 路径：Assets/Resources/Crown/Task/AiFrontSourceScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi；由策略 SourceTask 引用。
- 进入条件：目标已选定后，对空闲己方前线来源评分；筹备来源迁移也复用此图。
- 图内职责：累计 Front.Score，主要比较来源到目标的预计算 G 值，并考虑可借用兵员到来源的正式行程；同时严格超过本次最近合法来源的配置倍数及绝对距离下限时，最终总分直接覆盖为强惩罚值。
- 节点摘要：共 17 节点，Root → Sequence，依次计算最近 G 乘倍率的上限、平地步兵 G 乘配置份数的绝对下限、运行原两个独立因素 Sequence 的 Parallel、运行可跳过未满足条件的惩罚分支。惩罚分支以两个独立 Compare 严格比较 SourceG 与倍率上限、绝对下限，两者均满足后执行 BlackboardNumber.Set 和 ScoreLog。
- 字段来源摘要：Key、Operation、FactorId、LocKey 使用 Value；事实与因素倍率使用 Blackboard。
- Blackboard来源摘要：Front.Fact.SourceG/SourceNearestG/SourceAssemblyTravel 来自正式单格步兵 G 缓存及距离场；SourceNearestG 为完整收集本次合法候选后得到的最小 G。Front.Config.SourceDistanceWeight/SourceAssemblyWeight/SourceFarDistanceRatio/SourceFarMinimumG/SourceFarScore 来自战线 JSON；Front.Fact.InfantryPlainG 由 Context.Initialize 读取正式 Plain/Foot 成本。Front.SourceDistanceLimit、Front.SourceMinimumDistance 由图在本次候选内重写；来源温度由策略 SourceTemperature 提供。
- 后续图：选择来源后进入 AiFrontProductionSupportScore，随后选择模板及本战线路数。
- 因素标识：source-g、source-assembly、source-far。

### 关联图：AiFrontProductionSupportScore

- json 路径：Assets/Resources/Crown/Task/AiFrontProductionSupportScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi；由策略 ProductionSupportTask 引用。
- 进入条件：集结来源已确定，对己方可训练据点分别评分 skip 与 produce；观察到归属变化或旧状态初始化时复用。
- 图内职责：不产兵候选累计独立基础分；产兵候选按 G 距离接近度累计最低距离分及范围，再叠加己方前线和已分配惩罚。
- 节点摘要：Root → Parallel → 四个独立条件 Sequence；距离分支先累计最低值再累计接近度倍率，其余分支各含 BlackboardNumber、ScoreLog。各分支的条件实例独立。
- 字段来源摘要：Key、Operation、FactorId、LocKey 使用 Value；SupportProduce 与候选事实来自 Blackboard，配置权重来自战线 JSON。
- Blackboard来源摘要：Front.Fact.SupportProduce/SupportDistanceG/SupportProximity/SupportIsFront/SupportAssigned 由当前集结点、预计算 G 行及现有/提案中的筹备占用发布；Front.Config.SupportSkipBase/SupportDistanceMinimum/SupportDistanceRange/SupportFrontPenalty/SupportAssignedPenalty 提供因素参数。独立温度由 ProductionSupportTemperature 提供。
- 后续图：候选经 Softmax 后写入提案批次 ProductionBuildings，提交校验通过才成为正式支援；随后仍需模板、人口及正式训练资格校验。
- 因素标识：support-skip、support-distance、support-front、support-assigned。
- 因素标识：`value`、`distance`、`neutral`、`raid`、`committed`、`assembly_travel`、`opening_nearest_neutral`、`neutral_home_reach`、`front_restore_target`。


### 保留旧图：AiFrontTargetCountScore

- json 路径：Assets/Resources/Crown/Task/AiFrontTargetCountScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：当前角色策略已不引用该图，当前提案循环不运行总目标数量抽选；配置资产保留其既有结构。
- 图内职责：输出 Front.Score；累计数量偏好、分散代价与保留既有未出发目标的有限加分；没有已锁定进攻目标时，新增方案只累计正的最佳目标机会。仅绕袭锁定且存在已知敌方前线机会时，为保留或新增一个额外目标提供恢复因素。
- 节点摘要：Root → Parallel → 数量偏好、分散、既有筹备保留、有条件的正机会及前线恢复因素。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：保留配置仍引用 `Front.Config.NewTargetValueWeight/TargetCountWeight/RetainedPreparationWeight` 及旧目标数量事实；当前角色不再注入旧专用数量权重，当前提案入口不发布这些数量候选事实。
- 后续图：数量候选以专用温度 Softmax；已出发目标构成不可撤销下限。
- 补充黑板：`Front.Fact.RaidOnlyLocked`、`Front.Fact.EnemyFrontOpportunity`、`Front.Config.FrontContinuationBonus`；敌方机会明确排除中立守军，恢复分支要求 AdditionalTargetCount=1。
- 因素标识：`preference`、`dispersion`、`initial_opportunity`、`retained_preparation`、`front_continuation`。


### 关联图：AiFrontRouteCountScore

- json 路径：Assets/Resources/Crown/Task/AiFrontRouteCountScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：目标已有真实差异路线及可兑现模板后，逐路数评分。
- 图内职责：输出 Front.Score；累计路数偏好、扩路代价，以及中立目标的额外路线代价。
- 节点摘要：Root → Parallel → 独立因素 Sequence。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.NeutralRoutePenalty`、`Front.Config.RouteCountWeight`、`Front.Fact.CountPreference`、`Front.Fact.ExtraRouteCount`、`Front.Fact.IsNeutral`、`Front.Fact.RouteCount`。事实由对应候选或集结查询发布，参数来自策略注入。
- 后续图：结果参与路数专用 Softmax；不可兑现的路数不入池。
- 因素标识：`preference`、`routes`、`neutral_extra_routes`。


### 关联图：AiFrontTemplateScore

- json 路径：Assets/Resources/Crown/Task/AiFrontTemplateScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：逐合法进攻模板评分。
- 图内职责：输出 Front.Score；比较可匹配基础槽位的现有兵员、解锁时代的基础价值、就位人口比例、现有必需成员的最长集结时间，以及预计人口负担和基础最高人口超支风险；中立占领专用模板按当前目标归属叠加适配奖励或扣分，其他模板不受此因素影响。各模板的静态 ScoreBias 作为独立因素累加，默认零不改变原偏好。
- 节点摘要：Root → Parallel → 因素 Sequence；TemplateBiasFactor 中 TaskOnceBlackboardNumber 将当前模板偏好加入总分，TaskOnceCrownAiScoreLog 紧随其后记录 template_preference 因素。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.ExistingUnitWeight`、`Front.Config.TemplateReadyWeight`、`Front.Config.TemplateAssemblyWeight`、`Front.Fact.TemplateExisting`、`Front.Fact.TemplateMinimum`、`Front.Fact.TemplateReadyRatio`、`Front.Fact.TemplateAssemblyTurns`；`Front.Fact.TemplateExpectedBurden/TemplateEra/TemplateBaseRisk` 与对应 `Front.Config.*Weight`。人口区间由当前时代与永久人口属性的缓存提供，预算扣除应急预留、已有缺口及最终抽样前的其他目标基础承诺；现有成员匹配排除仍承担应急职责者。参数来自策略注入。
- 后续图：结果参与模板专用 Softmax。
- 模板偏好来源：`Front.Fact.TemplateScoreBias` 由 `TemplateAvailability` 在候选预评估及最终抽选前读取当前 `CrownAiSquadData.ScoreBias` 并覆写；加分节点 Value 使用该 Blackboard，Key/Operation 分别为固定的 Front.Score/Add。日志使用 CROWN_AI_FACTOR_TEMPLATE_PREFERENCE，未新增节点类型或子图。
- 因素标识：`existing`、`template_ready`、`template_assembly`、`TemplateExpectedBurden`、`TemplateEra`、`TemplateBaseRisk`、`neutral_capture_template`、`non_neutral_capture_template`、`template_preference`。中立占领因素由独立条件实例控制，数值节点使用 Add 累加到既有总分，随后记录目标与模板标记；两个中立分支读取 `Front.Fact.IsNeutral/TemplateNeutralOnly`，由共享模板候选查询在预评估与最终抽选前覆写。时代事实为编制解锁时代相对初始时代的增量；不再对基础最低规模和可选最高人口重复扣分。


### 关联图：AiFrontDepartureEligibility

- json 路径：Assets/Resources/Crown/Task/AiFrontDepartureEligibility.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：维护集结批次并核对到场成员时。
- 图内职责：输出 Front.DepartAllowed。普通目标检查到场人口比例、职责、各路成员及路线资格；中立目标检查已观察守军、到场战力、作战成员、各路成员及路线资格。
- 节点摘要：Root → Sequence → 清零输出、计算中立需求、普通与中立互斥资格分支；各分支 Set 允许值。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.DepartureRatio`、`Front.Config.NeutralAttackPowerRatio`、`Front.Fact.ActualCombatPower`、`Front.Fact.AllRoutesHaveMembers`、`Front.Fact.AssemblyPopulationRatio`、`Front.Fact.GuardKnown`、`Front.Fact.HasCombatUnit`、`Front.Fact.IsNeutral`、`Front.Fact.NeutralRequiredPower`、`Front.Fact.ObservedGuardPower`、`Front.Fact.RequiredRolesReady`、`Front.Fact.RouteValid`。事实由对应候选或集结查询发布，参数来自策略注入。
- 后续图：调用者读取输出资格，根节点运行成功不代表允许出发。


### 关联图：AiFrontPositionFactors

- json 路径：Assets/Resources/Crown/Task/AiFrontPositionFactors.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：单位合法落点评分，通过各兵种 PositionTask 同步调用。
- 图内职责：累计 Tactics.Score；集结当前位置奖励与赶路时全部合法落点的指数接近奖励分别生效。基准由当前引导目标反向 B* 至单位原点的路径上首个合法可移动格确定，目标自身先参与检查；新奖励仅在职责尚未完成、未处于来源集结区且无攻击/治疗目标时生效。有攻击目标时继续同步调用机会攻击因素，使当前实际攻击落点的无反击与有利交换参与评分。
- 节点摘要：Root → Parallel → 各条件因素 Sequence；HasTarget 条件分支通过 RunImmediate 调用 AiAttackOpportunityFactors。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.AssemblyHoldBonus`、`Front.Config.BStarApproachBonus/BStarApproachDecay`、`Tactics.Fact.AssemblyHolding`、`Tactics.Fact.BStarApproachDistance/BStarApproach`、`Tactics.Fact.OperationAdvancing`、`Tactics.Fact.HasTarget`。单位规划对每个候选发布到基准的曼哈顿距离及衰减率的距离次幂，图中乘最高奖励后累加；无基准时距离为负一、衰减事实为零。参数来自战线 JSON 注入；机会攻击子图输入见其摘要。
- 后续图：AiAttackOpportunityFactors（有攻击目标时）；随后返回兵种位置评分图，后续硬排除继续有效。
- 因素标识：`assembly`、`bstar-approach`。


### 关联图：AiAttackOpportunityFactors

- json 路径：Assets/Resources/Crown/Task/AiAttackOpportunityFactors.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：非治疗合法攻击的目标、实际攻击落点与赶路后攻击评分。
- 图内职责：累计 Tactics.Score；有效无反击攻击及自身存活的有利交换获得额外偏好，主目标期望损耗比例按共享单位权重奖励。未出发成员的攻击若不能保持集结推进，则计入有限代价；区内自卫、顺路推进的攻击、治疗、侦察和已出发成员不计该代价。
- 节点摘要：Root → Parallel → 独立条件因素 Sequence。
- 字段来源摘要：Key、Operation、FactorId 与 LocKey 使用 Value；数值与比较项按配置使用 Value 或 Blackboard。条件节点实例独立。
- Blackboard来源摘要：`Front.Config.AdvantageAttackBonus`、`Front.Config.FreeAttackBonus`、`Front.Config.AssemblyDisruptionPenalty`、`Tactics.Fact.AdvantageAttack`、`Tactics.Fact.FreeAttack`、`Tactics.Fact.AssemblyDisruption`，以及 `Tactics.Fact.DamageFraction × Tactics.Unit.DamageFractionWeight`。目标阶段检查是否存在来源集结区内或保持最佳集结目标距离的合法攻击格，位置和赶路后阶段按具体格发布；机会参数来自策略注入，比例权重来自共享单位战术配置。
- 后续图：返回兵种目标或赶路后评分图，后续硬排除继续有效。
- 因素标识：`free_attack`、`advantage_attack`、`assembly_disruption`、`damage_fraction`。比例分支使用既有 Sequence、TaskOnceBlackboardNumber（Add）与 TaskOnceCrownAiScoreLog，无新增节点类型。

### 关联图：AiFormationRecruitScore（保留旧图）

- json 路径：`Assets/Resources/Crown/Task/AiFormationRecruitScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi；保留旧配置资产，当前角色名册均未引用，普通、扩编和应急征兵不运行此图。
- 图内职责：累计招募偏好、黄金足够支付需要金币的候选兵种时的奖励、支付负担和每人口战力，输出 `Ai.Score` 与独立因素记录。
- 节点摘要：root（TaskBtRoot）→score（TaskNodeSequence）→各因素的独立 BlackboardNumber 与 ScoreLog；无多入口节点和额外关联图。
- 字段来源摘要：算术 Key/Operation、日志 ScoreKey/FactorId/LocKey/ArgumentKeys 为 Value；算术 Value 读取 `Formation.Fact.*`，Scale 读取 `Formation.Config.*Weight`。
- Blackboard来源摘要：无当前征兵调用来源；保留图的输入契约为`Bias/ResourceFit/ResourceBurden/Power` 由当前合法兵种候选写入。其中募兵战力、费用、库存结构与 Formation.Fact/Config 专用事实已不再由当前入口发布。
- 后续图：无当前调用；角色名册改为引用 AiMayorRecruitScore 或 AiConsulRecruitScore。

### 关联图：AiMayorRecruitScore

- json 路径：Assets/Resources/Crown/Task/AiMayorRecruitScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi；由镇长名册的条目 RecruitScoreTask 引用。
- 进入条件：普通定位补员、已确认可选扩编或应急征兵候选通过时代、路线、生产、人口和真实费用资格后。
- 图内职责：累计 Ai.Score，使用该角色当前兵种的基础分及黄金奖励；不读取通用战斗力、每人口战力、支付负担或资源消耗效率。
- 节点摘要：六节点，Root → Sequence → BaseScore、BaseLog、GoldBonus、GoldLog；两个独立 BlackboardNumber.Add 与因素日志，无共享节点或条件。
- 字段来源摘要：Key、Operation、FactorId、LocKey 和基础分 Scale 使用 Value；评分值及黄金支付标记使用 Blackboard。
- Blackboard来源摘要：Recruit.Fact.BaseScore/GoldBonus/GoldAffordable 由共用 ScoreCandidate 覆盖，前两者来自本角色条目 RecruitBias、GoldBonus，后者为候选需要金币且可支配黄金足额的标记；调用者每次清零 Ai.Score 并记录独立候选身份。
- 后续图：无；返回原抽选入口，普通阶段记录 formation-recruit，应急记录 recruit，各自保留原温度和随机提交生命周期。
- 因素标识：recruit-base、recruit-gold。执政官仅戟兵、战锤兵、弩车的 GoldBonus 非零；镇长读取其独立名册配置。

### 关联图：AiConsulRecruitScore

- json 路径：Assets/Resources/Crown/Task/AiConsulRecruitScore.json。
- 驱动类型：行为树，绑定 TaskContextCrownAi；由执政官名册的条目 RecruitScoreTask 引用。
- 进入条件：普通定位补员、已确认可选扩编或应急征兵候选通过时代、路线、生产、人口和真实费用资格后。
- 图内职责：累计 Ai.Score，使用本角色候选基础分、黄金奖励，以及针对已观察敌方步兵战力占比的应对奖励；不评价候选自身战斗力、每人口战力、支付负担或资源消耗效率。
- 节点摘要：十三节点，保留 Root → Sequence 的基础/黄金 Add 与日志，末尾追加可跳过未满足条件的 Parallel；唯一奖励 Sequence 的三个独立 Compare 分别检查奖励为正、敌军战力为正、步兵战力占比达到阈值，然后 Add 奖励并记录日志。所有条件与节点唯一入线。
- 字段来源摘要：Key、Operation、FactorId、LocKey、固定倍率与比较方式使用 Value；候选分数、敌军战力结构和条目阈值使用 Blackboard。
- Blackboard来源摘要：Recruit.Fact.BaseScore/GoldBonus/GoldAffordable 以及 EnemyPower/EnemyInfantryPower/EnemyInfantryShare/EnemyInfantryBonus/EnemyInfantryThreshold 均由 ScoreCandidate 覆盖；基础、奖励和阈值来自条目，敌军结构来自当前观察快照中的有效敌方玩家活军 CombatPower。中立、友军、死亡及无效战力不计，无有效敌军时占比为零。调用者每次清零 Ai.Score 并记录独立候选身份。
- 后续图：无；返回原抽选入口，普通阶段记录 formation-recruit，应急记录 recruit，各自保留原温度和随机提交生命周期。
- 因素标识：recruit-base、recruit-gold、recruit-enemy-infantry。执政官仅戟兵、战锤兵、弩车的 GoldBonus 非零，仅持剑民兵的 EnemyInfantryBonus 非零。


### 关联图：AiPriestAfterMarchScore

- json 路径：`Assets/Resources/Crown/Task/AiPriestAfterMarchScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 图内职责：累计牧师基础、实际伤害、有效治疗、治疗机会、补刀机会、反击及职责偏移，追加可配置的致命反击扣分。
- 节点摘要：Root（TaskBtRoot）→ Factors（TaskNodeParallel，跳过不可进入分支）→ 独立因素 Sequence → TaskOnceBlackboardNumber / TaskOnceCrownAiScoreLog。
- 字段来源摘要：ScoreKey、Operation、FactorId 和 LocKey 为 Value；因素值来自 Value 或 Blackboard；各因素使用 Add，致命反击保留其他已累计因素，所有条件独立。
- Blackboard来源摘要：Tactics.Unit.TargetBase 来自共享战术 JSON；Tactics.Fact.Damage、Healing、IsHealing、KillProbability、KillMargin、CounterDamage、DutyDeviation、Survives 来自实际战术预览和候选位置。KillMargin 在业务发布前先以真实概率减 FinishThreshold。
- 条件语义：有效治疗必须 IsHealing 为真且 Healing 为正；补刀奖励要求非治疗且 KillMargin 严格为正。普通机会进攻及旧击杀门槛不再叠加；仍由原 softmax 比较，无强制补刀。
- 后续图：无；返回原评分抽样入口。

- 致命反击字段来源：Survives 条件保持原值；数值节点 Value 使用 Blackboard `Tactics.Fact.FatalCounterPenalty`，Operation=Add、Scale=1；事实及参数来源见图集概览。

### 关联图：AiBaronRecruitScore

- json 路径：`Assets/Resources/Crown/Task/AiBaronRecruitScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：男爵名册的普通补员、扩编或应急候选通过正式生产资格。
- 图内职责：按名册自主偏好计分，可支配黄金足够支付骑士时叠加名册黄金奖励。
- 节点摘要：Root（TaskBtRoot）→ Factors（TaskNodeParallel）→ Base / Gold（TaskNodeSequence）→ 对应 Value（TaskOnceBlackboardNumber）及 Log（TaskOnceCrownAiScoreLog）。
- 字段来源摘要：Key=Ai.Score、Operation=Add、日志因素与本地化键来自 Value；BaseValue 读取 Recruit.Fact.BaseScore；GoldValue 读取 GoldBonus，并以 GoldAffordable 为 Scale。
- Blackboard来源摘要：Recruit.Fact.BaseScore / GoldBonus / GoldAffordable 由 CrownAiRecruitment.ScoreCandidate 按候选名册和扣除保护资金后的可支配黄金覆盖发布；不使用未发布的旧招募库存事实。
- 后续图：无；返回既有定位候选抽样，农兵、斥候骑兵与骑士共享前排，弓箭手承担后排。斥候骑兵的新生产先由名册 MaxRecruitTier 与正式招募入口筛选，停产不以评分扣分代替。

### 关联图：AiBaronUpgradeScore

- json 路径：`Assets/Resources/Crown/Task/AiBaronUpgradeScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：男爵主城仍可升级，Development 发布候选事实。
- 图内职责：累加己方回合推进、科技积累、支付能力与净黄金产出因素，末尾保留危机硬排除。
- 节点摘要：TaskBtRoot_0（TaskBtRoot）→ TaskNodeParallel_1（TaskNodeParallel，SkipUnavailableChildren=true）→ 基础、回合、科技、支付、成熟度、黄金及危机的独立 Sequence；新增 upgrade_turns 按顺序运行 upgrade_turnsValue（TaskOnceBlackboardNumber）与 upgrade_turnsLog（TaskOnceCrownAiScoreLog）。比较条件继续使用独立 TaskConditionCompare。
- 字段来源摘要：数字操作与日志标识来自 Value；静态门槛、奖励、扣分和倍率读取入口 Personality.Gold* / Upgrade*；upgrade_turnsValue 对 Ai.Score 执行 Add，Value=Blackboard.Ai.Fact.OwnTurn，Scale=Blackboard.Personality.UpgradeTurnScale；日志 FactorId=upgrade_turns、LocKey=CROWN_AI_FACTOR_UPGRADE_TURNS、ArgumentKeys=Ai.Fact.OwnTurn。危机分支最后 Set 排除值。
- Blackboard来源摘要：Personality.* 来自 Core.Parameters.Double；OwnTurn、IncomeGold、Affordable、Emergency 和本时代科技积累由正式 Development 候选入口发布。OwnTurn 取当前军队己方回合数，回合加分在当前评分重新计算；IncomeGold 使用扣除维护、修复的预计净产出。
- 后续图：无；返回既有升本与跳过候选抽样，升级费用继续由正式经济命令支付。

### 关联图：AiBaronTechnologyScore

- json 路径：`Assets/Resources/Crown/Task/AiBaronTechnologyScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 进入条件：男爵研发名单中的已开放、未完成正式科技成为候选。
- 图内职责：复用通用科技评分，在解锁骑士以前的富金状态为升本让步。
- 节点摘要：Root→Entry（Sequence）→CommonScore（TaskOnceRunImmediate）与 Era（Selector）；KnightEra 为 Add 零的有效数字叶，其 KnightTier（TaskConditionCrownDevelopment）检查已完成主城时代；未达到时 BeforeKnightEra（Parallel）尝试 SaveForKnights（Sequence），由两个独立比较条件保护数字扣分和日志。
- 字段来源摘要：CommonScore.TaskKey=AiRepublicTechnologyScore；KnightTier.Condition=HeadquartersTierAtLeast，Threshold 为骑士正式解锁时代；SaveValue 对 Ai.Score 累加 Personality.ResearchBeforeKnightsPenalty；SaveForKnights 仅在净黄金达到舒适门槛且原分未被排除时进入。
- Blackboard来源摘要：Ai.Fact.TechnologyPriority / Beneficiaries / BenefitScale / CostEfficiency / IncomeGold / Emergency 来自当前发展候选；舒适门槛和研究让步来自男爵入口；Ai.Score 由外层评分作用域清零，经 CommonScore 后进入让步分支。
- 后续图：CommonScore 同步调用下列 AiRepublicTechnologyScore；解锁骑士后不再降低研究分，无受益和危机排除保持有效。

### 关联图：AiRepublicTechnologyScore

- json 路径：`Assets/Resources/Crown/Task/AiRepublicTechnologyScore.json`。
- 驱动类型：行为树，绑定 TaskContextCrownAi。
- 图内职责：以角色逐科技优先级、实际受益比例与净收入覆盖度累计科技投资分。
- 节点摘要：Root（TaskBtRoot）→ Factors（TaskNodeParallel，跳过不可进入分支）→ 独立因素 Sequence → TaskOnceBlackboardNumber / TaskOnceCrownAiScoreLog。
- 字段来源摘要：ScoreKey、Operation、FactorId 和 LocKey 为 Value；因素值来自 Value 或 Blackboard；各因素使用 Add，致命反击保留其他已累计因素，所有条件独立。
- Blackboard来源摘要：Ai.Fact.TechnologyPriority、Beneficiaries、BenefitScale、CostEfficiency、Emergency，由 Development 每个科技候选发布；优先级来自角色研发 JSON。
- 条件语义：无实际受益或处于危机时末尾排除；不添加虚构的科技前置。角色研发列表及正式科技资格决定候选范围。
- 后续图：无；返回原评分抽样入口。

