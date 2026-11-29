# CrownAttackMagical

## 1. Task图集概览

入口图：CrownAttackMagical

配置 `Assets/Resources/Crown/Task/CrownAttackMagical.json`；行为树，绑定 `HighLevelWar.TaskContextCrownAttackBuild`。魔法攻击构建，忽略护甲，不声明持盾劣势。仅构建数据，不执行伤害、动画或随机抽样。

## 2. 入口图与关联图

### 入口图：CrownAttackMagical

- json路径：`Assets/Resources/Crown/Task/CrownAttackMagical.json`。
- 驱动类型：行为树。
- 图内职责：魔法攻击构建，忽略护甲，不声明持盾劣势；攻击CSV的BuildTask选择本图。
- 节点摘要：TaskBtRoot_0（BbxCommon.TaskBtRoot）；TaskNodeSequence_1（BbxCommon.TaskNodeSequence）；TaskOnceCrownAttackBuild_2（HighLevelWar.TaskOnceCrownAttackBuild）；TaskOnceCrownAttackSourceFactors_4（HighLevelWar.TaskOnceCrownAttackSourceFactors）；Explanation（HighLevelWar.TaskOnceCrownAttackExplanation）。
- 结构：TaskBtRoot_0 → TaskNodeSequence_1 → TaskOnceCrownAttackBuild_2, Explanation, TaskOnceCrownAttackSourceFactors_4。
- 字段来源摘要：TaskOnceCrownAttackBuild_2.Healing ← Value.False；TaskOnceCrownAttackBuild_2.IgnoreArmor ← Value.True；TaskOnceCrownAttackBuild_2.BonusLocKey ← Value.CROWN_COMBAT_BONUS；TaskOnceCrownAttackBuild_2.ArmorLocKey ← Value.CROWN_COMBAT_ARMOR；TaskOnceCrownAttackBuild_2.ReductionLocKey ← Value.CROWN_COMBAT_REDUCTION；TaskOnceCrownAttackBuild_2.Data ← Context.AttackData；TaskOnceCrownAttackSourceFactors_4.Data ← Context.AttackData；TaskOnceCrownAttackSourceFactors_4.LocKey ← Value.CROWN_ATTACK_FACTOR_SOURCE；Explanation.Data ← Context.AttackData；Explanation.LocKey ← Value.CROWN_ATTACK_IGNORE_ARMOR；Explanation.Tone ← Value.Bonus。
- Blackboard来源摘要：构建节点读取可选的 MuteDefaultHitSound，初始值由攻击行 BuildBlackboard 注入。
- 关联图：无。
