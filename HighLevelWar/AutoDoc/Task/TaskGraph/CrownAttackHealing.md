# CrownAttackHealing

## 1. Task图集概览

入口图：CrownAttackHealing

配置 `Assets/Resources/Crown/Task/CrownAttackHealing.json`；行为树，绑定 `HighLevelWar.TaskContextCrownAttackBuild`。治疗构建，不执行伤害。仅构建数据，不执行伤害、动画或随机抽样。

## 2. 入口图与关联图

### 入口图：CrownAttackHealing

- json路径：`Assets/Resources/Crown/Task/CrownAttackHealing.json`。
- 驱动类型：行为树。
- 图内职责：治疗构建，不执行伤害；攻击CSV的BuildTask选择本图。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Sequence（BbxCommon.TaskNodeSequence）；Build（HighLevelWar.TaskOnceCrownAttackBuild）。
- 结构：Root → Sequence → Build。
- 字段来源摘要：Build.Healing ← Value.True；Build.IgnoreArmor ← Value.True；Build.BonusLocKey ← Value.CROWN_COMBAT_BONUS；Build.ArmorLocKey ← Value.CROWN_COMBAT_ARMOR；Build.ReductionLocKey ← Value.CROWN_COMBAT_REDUCTION；Build.Data ← Context.AttackData。
- Blackboard来源摘要：未读取Blackboard。
- 关联图：无。
