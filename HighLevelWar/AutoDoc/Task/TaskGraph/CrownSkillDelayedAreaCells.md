# CrownSkillDelayedAreaCells

## 1. Task图集概览

入口图：CrownSkillDelayedAreaCells

配置：Assets/Resources/Crown/Task/CrownSkillDelayedAreaCells.json。绑定TaskContextCrownSkill，表达延迟区域技能的只读选格阶段，不跨回合持有Context。

## 2. 入口图与关联图

### 入口图：CrownSkillDelayedAreaCells

- 驱动类型：行为树。
- 节点摘要：Root→Sequence→SkillCells→DelayedArea Preview，生成施放格并覆盖区域阶段范围；CheckTargetCell区分全局可用性和目标拒绝。
- 字段来源摘要：DelayedArea.Mode为固定Preview。SkillCells的TargetType/MinRange/Range/AreaRadius/GridColor等来自本阶段黑板。
- Blackboard来源摘要：施放参数来自技能CastCellBlackboard；效果规格从同一技能EffectBlackboard显式解析，不继承前一阶段参数。AreaStages声明阶段阈值/形状/半径/贴图及可选第五项AnimationKey与第六项BurstAnimationKey（分别为常驻与独立炸裂逐帧动画资源键），AreaDelay/AreaDamage/AreaHealing及其增量和上限构成捕获规格，AreaBurstTask指定同步炸裂表现图。
- 可能打开的关联图：无。另一阶段由CrownSkillRules独立调用CrownSkillDelayedArea，不是RunTask子图。
