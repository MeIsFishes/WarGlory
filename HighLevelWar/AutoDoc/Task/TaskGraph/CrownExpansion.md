# 扩展单位行动

## 1. Task图集概览

入口图：AiExpansionUnitBehavior

[单位行为树](../../../Assets/Resources/Crown/Task/AiExpansionUnitBehavior.json)绑定 `TaskContextCrownUnit`。扩展赛从 [CrownAi_expansion.json](../../../Assets/Resources/Crown/AI/shared/CrownAi_expansion.json) 的 BehaviorTask 读取入口。先评估施法或施法准备，再按需规划攻击、治疗或行军。首次成功返回一个候选，全部失败时没有选择。

## 2. 入口图与关联图

### 入口图：AiExpansionUnitBehavior

- JSON 路径为 `Assets/Resources/Crown/Task/AiExpansionUnitBehavior.json`，驱动类型为行为树。
- TaskBtRoot 驱动 TaskNodeSelector 依次尝试两个独立的 TaskOnceCrownUnitAction。Skill 选择合法且有收益的技能或准备动作，Combat 复用常规战术规划。技能分支失败后，已移动单位在无据点的协同战术场景按当前占地和攻击射程筛查目标。治疗和散射保留完整判定。两分支都没有行动时跳过该单位，不输出原地等待。
- 两个 Policy 分别取 Value 的 Skill、Combat。无 Context 字段配置，未读取 Blackboard。
- 技能分支按技能配置查询施法格和目标预览。猎杀与飞扑在快照中比较起跳位置和落点风险，需要换位时仅提交移动，下一次选择时重新判断。猎杀还比较假设首次击杀后可达的普通攻击目标。刷新行动后重新评估远程目标、背面站位和追击成功率。狼人阵营的守护和岗楼按友军受威胁程度和覆盖敌军情况选点。月圆之夜由扩展赛在己方第 3 回合的单位决策前首次提交阵营指令，之后遵守持续时间与冷却。常规分支按 Profile 指向的战术配置选择下列评分树。默认扩展赛中只有扩展方使用本入口。指定阵营对战时双方均使用本入口。

- Skill 分支比较投掷友军后的追击机会、强击与常规攻击收益、祈祷能否维持、连锁技能覆盖及延迟区域收益。技能需要换位时先提交移动，下一次决策重新检查射程和目标。散射技能按单位占地和落弹数估计命中率，与同一轮次的近战配合。
- Combat 分支读取当前形态和科技，计入治疗扩散、魔法弹射、长杆兵相邻护盾和中毒收益。行动顺序由外层战术规划决定，换装、药剂和投掷考虑队友能否接续攻击，正教牧师等队友走位后再决定祈祷目标。

### 关联图：兵种目标和站位评分

- [共享配置](../../../Assets/Resources/Crown/AI/shared/CrownAi_shared_tactics.json) 的 TargetTask、PositionTask 分别选择目标与落点。路径为 `Assets/Resources/Crown/Task/<TaskKey>.json`。
- 行为树绑定 `TaskContextCrownAi`，在合法落点上计算分数供内部选择。兵种键前缀为 AiEmpireBow、AiEmpireCat、AiEmpireKnt、AiEmpireMag、AiEmpireMil、AiEmpirePri、AiEmpireSct、AiEmpireSwd、AiEmpireWyv、AiRepublicBal、AiRepublicCav、AiRepublicHal、AiRepublicHam、AiRepublicPeg、AiRepublicPmil、AiRepublicSmil、AiRepublicXmil、AiSharedCommon、AiSharedFalcon，分别接 TargetScore 与 PositionScore。刺客由[执政官配置](../../../Assets/Resources/Crown/AI/republic-consul/CrownAi_republic_consul_tactics.json)指定 AiSharedCommon 两张评分图。
- 直接攻击按可抵挡本次攻击的剩余盾和疲劳阶段调整选敌。疲劳单位的落点按邻敌数扣分。专属评分经 AiStrategicTargetDirectionScore 与 AiFrontPositionFactors 应用这些因素，刺客使用的 AiSharedCommonTargetScore 和 AiSharedCommonPositionScore 在各自图内计算。
- 战术参数采用 Profile 对应的 Parameters 副本并按 Weights 覆盖。候选事实来自 Tactics.Fact，单位参数来自 Tactics.Unit，战线参数来自 Front.Config。因子和调用键取固定值。
- 狼形及换装军士按生效被动评估攻击范围。技能分支为霰弹射击选择站位和目标，移动后再次判定。常规战斗分支把横扫或贯穿可造成的副目标伤害计入选敌和落点评分。
- AiMarchScore 参与行军意图比较。行军后出手机会按 Profile 的 AfterMarchAttackTask 评估。牧师使用 AiPriestAfterMarchScore，斥候骑兵、骑士、持弩民兵、公民骑兵、猎鹰、飞马骑士和飞龙骑士的模板复用各自的 TargetScore，其他模板使用 AiAfterMarchAttackScore。各图的字段、子图和来源见[共享战术图集](CrownAi.md)。
