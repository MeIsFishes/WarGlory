# CrownSkillDelayedArea

## 1. Task图集概览

入口图：CrownSkillDelayedArea

配置：Assets/Resources/Crown/Task/CrownSkillDelayedArea.json。绑定TaskContextCrownSkill，表达延迟区域技能的同步提交阶段，不跨回合持有Context。

## 2. 入口图与关联图

### 入口图：CrownSkillDelayedArea

- 驱动类型：行为树。
- 节点摘要：Root→DelayedArea Commit，再次验证并创建/增强战局区域，成功设置Resolved；统一技能入口随后结算SP和行动。
- 字段来源摘要：DelayedArea.Mode为固定Commit。无其他节点字段。
- Blackboard来源摘要：施放参数来自技能CastCellBlackboard；效果规格从同一技能EffectBlackboard显式解析，不继承前一阶段参数。AreaStages声明阶段阈值/形状/半径/贴图，AreaDelay/AreaDamage/AreaHealing及其增量和上限构成捕获规格，AreaBurstTask指定按捕获等级输出独立爆开动画的同步表现图。
- 可能打开的关联图：无。另一阶段由CrownSkillRules独立调用CrownSkillDelayedAreaCells，不是RunTask子图。
