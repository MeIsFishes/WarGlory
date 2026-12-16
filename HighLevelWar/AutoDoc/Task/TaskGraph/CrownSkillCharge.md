# 冲锋技能与表现 Task 图集

## 1. Task图集概览

入口图：CrownSkillChargeCells / CrownSkillCharge / CrownAnimationCharge / CrownAnimationChargePush

配置目录：`Assets/Resources/Crown/Task/`，每图对应同名中间配置、运行JSON与编辑器JSON。范围与效果绑定TaskContextCrownSkill，共享CrownSkillChargeScan子图；动画绑定TaskContextCrownAnimationEvent，仍只采样提交事件。

停止条件在Scan子图集中配置，实际距离与命中事实写入黑板；移动、伤害、击退和反伤使用独立通用节点及底层算术/条件/Selector组合。骑士研究科技、乔治学习升级项后均获得 `empire-charge`。施放与 AI 估算按当前单位解析 `ImpactAttackId` 的 `@melee`，各自使用自己的近战普攻。费用和冷却由技能入口统一结算，死亡统一结算，预览不抽随机或改战局。AI消费查询节点输出的可见AI候选，不按技能名重新扫描。

## 2. 入口图与关联图

### 入口图：CrownSkillChargeCells

- json路径：`Assets/Resources/Crown/Task/CrownSkillChargeCells.json`。
- 驱动类型：行为树。
- 图内职责：只读四向候选、路线提示与AI候选查询。
- 节点摘要：Root（TaskBtRoot）→Directions（TaskOnceCrownScanDirections）。
- 字段来源摘要：ScanTaskKey←Value.CrownSkillChargeScan、OutputPrefix←Value.Charge、AiRequireEnemy←Value.true，MinDistance与ProblemLocKey为图常量。
- Blackboard来源摘要：CastEffectBlackboard 向两阶段提供同一 Range；ScanPreview由方向适配器借用并恢复，不与效果阶段共享。
- 可能打开的关联图：每个候选及最终选格调用CrownSkillChargeScan。

### 入口图：CrownSkillCharge

- json路径：`Assets/Resources/Crown/Task/CrownSkillCharge.json`。
- 驱动类型：行为树。
- 图内职责：从扫描事实组合距离伤害、施放者移动、敌军击退和条件反伤。
- 节点摘要：Root→Execute（Sequence）依次调用扫描、路线校验、数值计算、伤害引用预验、目标击退预扫描、两类位移、碰撞伤害和反伤分支。可选分支由Selector与独立Compare条件实现，空分支用恒真Compare，不共用条件实例。
- 字段来源摘要：Damage.Scale先Set基础倍率，再Add Charge.Distance×DamagePerCell；Push.Range=Charge.Distance×PushDistance；Reflection.Amount=Impact.Damage×Reflection，均用TaskOnceBlackboardNumber。
- 字段来源摘要：ScanPush（TaskOnceCrownScan）的UnitId←Charge.HitId、Range←Push.Range、DirectionX/Y←Charge.DirectionX/Y，RespectPassability=true；MoveCaster/MoveEnemy（TaskOnceCrownSkillMove）分别读Charge.EndX/Y与Push.EndX/Y，动画请求组由图指定。
- 字段来源摘要：MoveEnemy.PresentationValueKey←Value.Charge.Distance，将原始碰撞距离复制到命中动画事件；不使用受阻裁剪后的击退距离推导虚影比例。
- 字段来源摘要：UnitImpact/TerrainImpact/ReflectDamage（TaskOnceCrownSkillDamage）分别配置Impact、Roll、Fixed；攻击引用来自ImpactAttackId，倍率来自Damage.Scale，输出Impact.Damage，反伤来源来自Charge.HitId。Validate模式在位移前校验载荷与输入。
- 分支摘要：HitEnemy控制目标预扫描和击退；UnitHit执行单位载荷，TerrainHit抽样无单位载荷；TerrainHit或HitMatchesTags启用反伤。森林与长柄策略均由共享Scan配置和图条件表达，效果节点不包含其特例。
- Blackboard来源摘要：CastEffectBlackboard 提供 Range，EffectBlackboard 提供 PushDistance、DamagePerCell、Reflection（数值均为double）与ImpactAttackId（string）；Charge.*来自共享Scan，Push.*来自击退扫描，其余键由图内算术/伤害节点写入。扫描ID与坐标亦为精确int32数值的double族，提交节点校验整数性。
- 可能打开的关联图：TaskOnceRunImmediate调用CrownSkillChargeScan。

### 关联图：CrownSkillChargeScan

- json路径：`Assets/Resources/Crown/Task/CrownSkillChargeScan.json`。
- 驱动类型：行为树。
- 进入条件：范围方向查询或正式效果的扫描请求。
- 图内职责：集中配置路线停止/通行策略，供预览与执行复用。
- 节点摘要：Root→Scan（TaskOnceCrownScan）。
- 字段来源摘要：Range←Blackboard.Range、OutputPrefix←Value.Charge；AllowedTerrains=[Plain,Road]、StopTerrains=[Forest]，起点地形与单格主体检查启用；StopOnUnits=true，StopUnitTags=None，TestUnitTags=Polearm。
- Blackboard来源摘要：Range由当前阶段独立注入；写出Charge.Distance、TravelDistance、OriginX/Y、EndX/Y、DirectionX/Y、HitCellX/Y、HitId、HitEnemy、HitMatchesTags、HitTags、UnitHit、TerrainHit、Terrain、StopReason和Valid。每次全量覆盖，无命中写默认值。
- 后续图：无；不移动、不伤害、不抽随机、不设置Resolved。

### 入口图：CrownAnimationCharge

恐蝠与飞龙骑士的 Pounce 技能动画也通过 PresentationTaskKey 选择此图。Lift.Seconds 和 Lift.Height 来自各自的 PresentationTaskParameters。未提供升空参数时保留普通冲锋轨迹。

- json路径：`Assets/Resources/Crown/Task/CrownAnimationCharge.json`。
- 驱动类型：行为树。
- 图内职责：立即切换平枪帧，贴地加速移动主体，同时放大起步虚影。
- 节点摘要：Root→Execute（TaskNodeSequence）→Motion（TaskOnceCrownAnimationDisplacement）、Echo（TaskOnceCrownAnimationEcho）。
- 字段来源摘要：Motion.Delay←Value.0、Duration←Blackboard.Charge.Duration，Ease←Value.InCubic；Echo.ToScale←Blackboard.Echo.Scale，Duration←Blackboard.Charge.Delay（仅起步虚影时长），其余启用、初末比例/透明度和缓动为Value常量。
- Blackboard来源摘要：Empire_Knight_Charge作者资产PresentationTaskParameters注入。
- 后续图：无。

### 入口图：CrownAnimationChargePush

- json路径：`Assets/Resources/Crown/Task/CrownAnimationChargePush.json`。
- 驱动类型：行为树。
- 图内职责：目标贴地后退，命中时施放者平枪虚影放大并沿同轨迹渐隐；表现入口将紧邻且参与者匹配的区域伤害共享时钟，在开始即显示伤害及目标受击。
- 节点摘要：Root→Sequence→Motion（TaskOnceCrownAnimationDisplacement）、ScaleSelect（Selector与BlackboardNumber/Compare）、Echo（TaskOnceCrownAnimationFollowEcho）。
- 字段来源摘要：双方Duration←Blackboard.Push.Duration，Echo.Opacity←Blackboard.Echo.Opacity，Echo.ToScale←Blackboard.Echo.Scale；Motion.Ease←Value.OutCubic，Delay与ArcHeight为Value零。虚影比例按OutCubic、透明度按Linear采样。
- 距离映射：有事件数值时，以Echo.DistanceMin/Max夹紧Crown.Presentation.Value，通过Set/Add/Multiply计算Echo.Scale=Echo.ScaleMin+(夹紧距离-Echo.DistanceMin)×Echo.ScalePerCell。当前作者参数为距离1至5、起始比例1.2、斜率0.1，对应末端比例1.2至1.6。没有数值的旧事件保持原Echo.Scale，不借用伤害或位移字段传值。
- Blackboard来源摘要：Empire_Knight_ChargePush作者资产PresentationTaskParameters注入距离边界、比例/斜率、回退Echo.Scale、Push.Duration与Echo.Opacity；Crown.Presentation.HasValue/Value由事件快照统一发布。
- 后续图：无；受阻时轨迹长度为零，仍保留放大与渐隐。
