# 希腊火攻击构建

## 1. Task图集概览

入口图：CrownAttackGreekFire

配置为`Assets/Resources/Crown/Task/CrownAttackGreekFire.json`，行为树，绑定HighLevelWar.TaskContextCrownAttackBuild。由攻击CSV的BuildTask选择，构建无视护甲、树林优势及来源因素，供正式攻击、预览和观察快照共用，不执行随机或伤害。

## 2. 入口图与关联图

### 入口图：CrownAttackGreekFire

- json路径：`Assets/Resources/Crown/Task/CrownAttackGreekFire.json`。
- 驱动类型：行为树。
- 图内职责：保留魔法构建的护甲策略，附加目标树林优势。
- 节点摘要：TaskBtRoot_0（BbxCommon.TaskBtRoot）→ TaskNodeSequence_1（BbxCommon.TaskNodeSequence）→ TaskOnceCrownAttackBuild_2（HighLevelWar.TaskOnceCrownAttackBuild）、Explanation（HighLevelWar.TaskOnceCrownAttackExplanation）、ForestAdvantage（HighLevelWar.TaskOnceCrownAttackFactor）、TaskOnceCrownAttackSourceFactors_4（HighLevelWar.TaskOnceCrownAttackSourceFactors）。
- 字段来源摘要：各节点Data ← Context.AttackData；Build.Healing ← Value.false，IgnoreArmor ← Value.true，BonusLocKey/ArmorLocKey/ReductionLocKey沿用CROWN_COMBAT_BONUS/CROWN_COMBAT_ARMOR/CROWN_COMBAT_REDUCTION；Explanation.LocKey ← Value.CROWN_ATTACK_IGNORE_ARMOR、Tone ← Value.Bonus；ForestAdvantage.Kind ← Value.Advantage、Amount ← Value.1、TargetTerrains ← Value.[Forest]、LocKey ← Value.CROWN_ATTACK_FOREST_ADVANTAGE；来源节点LocKey ← Value.CROWN_ATTACK_FACTOR_SOURCE。
- Blackboard来源摘要：未读取Blackboard。目标地形随AttackData输入；无目标时保留条件，多格占格任一树林仅匹配一次。
- 关联图：无。
