# CrownAttackArmorPiercing

## 1. Task图集概览

入口图：CrownAttackArmorPiercing

配置 `Assets/Resources/Crown/Task/CrownAttackArmorPiercing.json`；行为树，绑定 `HighLevelWar.TaskContextCrownAttackBuild`。按配置比例忽略护甲的攻击构建，重锤兵使用，不额外追加装甲伤害。仅构建数据，不执行伤害、动画或随机抽样。

## 2. 入口图与关联图

### 入口图：CrownAttackArmorPiercing

- json路径：`Assets/Resources/Crown/Task/CrownAttackArmorPiercing.json`。
- 驱动类型：行为树。
- 图内职责：按配置比例忽略护甲的攻击构建，重锤兵使用，不额外追加装甲伤害；攻击CSV的BuildTask选择本图。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Sequence（BbxCommon.TaskNodeSequence）；Build（HighLevelWar.TaskOnceCrownAttackBuild）；Sources（HighLevelWar.TaskOnceCrownAttackSourceFactors）；Explanation（HighLevelWar.TaskOnceCrownAttackExplanation）。
- 结构：Root → Sequence → Build, Explanation, Sources。
- 字段来源摘要：Build.Healing ← Value.False；Build.IgnoreArmor ← Value.False；Build.BonusLocKey ← Value.CROWN_COMBAT_BONUS；Build.ArmorLocKey ← Value.CROWN_COMBAT_ARMOR；Build.ReductionLocKey ← Value.CROWN_COMBAT_REDUCTION；Build.Data ← Context.AttackData；Build.IgnoreArmorPercent ← Value.50；Sources.Data ← Context.AttackData；Sources.LocKey ← Value.CROWN_ATTACK_FACTOR_SOURCE；Explanation.Data ← Context.AttackData；Explanation.LocKey ← Value.CROWN_ATTACK_IGNORE_HALF_ARMOR；Explanation.Tone ← Value.Bonus。
- Blackboard来源摘要：未读取Blackboard。
- 关联图：无。
