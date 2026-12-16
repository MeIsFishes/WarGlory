# CrownAttackRangedPhysical

## 1. Task图集概览

入口图：CrownAttackRangedPhysical

配置 `Assets/Resources/Crown/Task/CrownAttackRangedPhysical.json`；行为树，绑定 `HighLevelWar.TaskContextCrownAttackBuild`。物理远程攻击构建，按攻击属性计算有效护甲并对持盾目标声明劣势。仅构建数据，不执行伤害、动画或随机抽样。

## 2. 入口图与关联图

### 入口图：CrownAttackRangedPhysical

- json路径：`Assets/Resources/Crown/Task/CrownAttackRangedPhysical.json`。
- 驱动类型：行为树。
- 图内职责：物理远程攻击构建，按攻击属性计算有效护甲并对持盾目标声明劣势；攻击CSV的BuildTask选择本图。
- 节点摘要：TaskBtRoot_0（BbxCommon.TaskBtRoot）；TaskNodeSequence_1（BbxCommon.TaskNodeSequence）；TaskOnceCrownAttackBuild_2（HighLevelWar.TaskOnceCrownAttackBuild）；TaskOnceCrownAttackFactor_3（HighLevelWar.TaskOnceCrownAttackFactor）；TaskOnceCrownAttackSourceFactors_4（HighLevelWar.TaskOnceCrownAttackSourceFactors）。
- 结构：TaskBtRoot_0 → TaskNodeSequence_1 → TaskOnceCrownAttackBuild_2, TaskOnceCrownAttackFactor_3, TaskOnceCrownAttackSourceFactors_4。
- 字段来源摘要：TaskOnceCrownAttackBuild_2.Healing ← Value.False；TaskOnceCrownAttackBuild_2.IgnoreArmor ← Value.False；TaskOnceCrownAttackBuild_2.BonusLocKey ← Value.CROWN_COMBAT_BONUS；TaskOnceCrownAttackBuild_2.ArmorLocKey ← Value.CROWN_COMBAT_ARMOR；TaskOnceCrownAttackBuild_2.ReductionLocKey ← Value.CROWN_COMBAT_REDUCTION；TaskOnceCrownAttackBuild_2.Data ← Context.AttackData；TaskOnceCrownAttackFactor_3.Kind ← Value.Disadvantage；TaskOnceCrownAttackFactor_3.Amount ← Value.1；TaskOnceCrownAttackFactor_3.LocKey ← Value.CROWN_COMBAT_RANGED_SHIELD；TaskOnceCrownAttackFactor_3.TargetAllTags ← Value.ShieldBearer；TaskOnceCrownAttackFactor_3.Data ← Context.AttackData；TaskOnceCrownAttackSourceFactors_4.Data ← Context.AttackData；TaskOnceCrownAttackSourceFactors_4.LocKey ← Value.CROWN_ATTACK_FACTOR_SOURCE。
- Blackboard来源摘要：未读取Blackboard。
- 关联图：无。
