# CrownSkillSummonUnit

## 1. Task图集概览

入口图：CrownSkillSummonUnit

运行配置：Assets/Resources/Crown/Task/CrownSkillSummonUnit.json；绑定TaskContextCrownSkill。Root→TaskOnceCrownSummonUnit；即时校验并生成零工期受控或自动召唤部队，完成后Resolved。不持有跨回合Task，不重复扣费。

## 2. 入口图与关联图

### 入口图：CrownSkillSummonUnit

- json路径：Assets/Resources/Crown/Task/CrownSkillSummonUnit.json。
- 驱动类型：行为树。
- 图内职责及节点摘要：Root→TaskOnceCrownSummonUnit；即时校验并生成零工期受控或自动召唤部队，完成后Resolved。
- 字段来源摘要：新节点无注册字段，借用TaskContextCrownSkill及DataApi配置。
- Blackboard来源摘要：未读取Blackboard；SummonId来自当前正式技能定义，落点和单位由本次Context提供。
- 可能打开的关联图：无。
