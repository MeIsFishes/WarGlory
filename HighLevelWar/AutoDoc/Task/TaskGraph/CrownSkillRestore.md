# CrownSkillRestore

## 1. Task图集概览

入口图：CrownSkillRestore

配置`Assets/Resources/Crown/Task/CrownSkillRestore.json`，绑定TaskContextCrownSkill；自身生命或行动恢复，由karl-second-wind / karl-action-surge的EffectTask调用。

## 2. 入口图与关联图

### 入口图：CrownSkillRestore

- 驱动类型：行为树，Root.Tasks→Effect（HighLevelWar.TaskOnceCrownSkillRestore）。
- 字段来源摘要：固定环形模式由图常量；监听Event/EffectTask和暴击Probability/Multiplier由技能黑板；其余读取类型化参数。
- Blackboard来源摘要：技能CastCell/Target/Effect/Passive各自的独立CSV黑板，未复用前阶段隐含参数。
