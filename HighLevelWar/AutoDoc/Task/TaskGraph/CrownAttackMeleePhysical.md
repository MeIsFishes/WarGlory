# CrownAttackMeleePhysical

## 1. Task图集概览

入口图：CrownAttackMeleePhysical

配置 `Assets/Resources/Crown/Task/CrownAttackMeleePhysical.json`；行为树，绑定 `HighLevelWar.TaskContextCrownAttackBuild`。通用物理攻击构建，近战和投石车共用；按攻击属性计算有效护甲，不声明持盾劣势。仅构建数据，不执行伤害、动画或随机抽样。

## 2. 入口图与关联图

### 入口图：CrownAttackMeleePhysical

- json路径：`Assets/Resources/Crown/Task/CrownAttackMeleePhysical.json`。
- 驱动类型：行为树。
- 图内职责：通用物理攻击构建，近战和投石车共用；按攻击属性计算有效护甲，不声明持盾劣势；攻击CSV的BuildTask选择本图。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Sequence（BbxCommon.TaskNodeSequence）；Build（HighLevelWar.TaskOnceCrownAttackBuild）；Sources（HighLevelWar.TaskOnceCrownAttackSourceFactors）。
- 结构：Root → Sequence → Build, Sources。
- 字段来源摘要：Build.Healing ← Value.False；Build.IgnoreArmor ← Value.False；Build.BonusLocKey ← Value.CROWN_COMBAT_BONUS；Build.ArmorLocKey ← Value.CROWN_COMBAT_ARMOR；Build.ReductionLocKey ← Value.CROWN_COMBAT_REDUCTION；Build.Data ← Context.AttackData；Sources.Data ← Context.AttackData；Sources.LocKey ← Value.CROWN_ATTACK_FACTOR_SOURCE。
- Blackboard来源摘要：未读取Blackboard。
- 关联图：无。
