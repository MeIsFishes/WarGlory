# CrownHeroSummonSkills

## 1. Task图集概览

入口图：CrownHeroSummonSkills

运行配置：Assets/Resources/Crown/Task/CrownHeroSummonSkills.json；绑定TaskContextCrownTechnology。Root→Sequence→TaskOnceCrownTechnology→TaskOnceCrownHeroSummonSkills；先保留来源声明，再按已学组件同步召唤技能。不持有跨回合Task，不重复扣费。

## 2. 入口图与关联图

### 入口图：CrownHeroSummonSkills

- json路径：Assets/Resources/Crown/Task/CrownHeroSummonSkills.json。
- 驱动类型：行为树。
- 图内职责及节点摘要：Root→Sequence→TaskOnceCrownTechnology→TaskOnceCrownHeroSummonSkills；先保留来源声明，再按已学组件同步召唤技能。
- 字段来源摘要：新节点无注册字段，借用TaskContextCrownTechnology及DataApi配置。
- Blackboard来源摘要：UnitId由升级CSV的TaskBlackboard注入；组与组件来自升级和组合CSV。
- 可能打开的关联图：无。
