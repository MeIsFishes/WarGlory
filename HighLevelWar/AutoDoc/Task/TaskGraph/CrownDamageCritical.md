# CrownDamageCritical

## 1. Task图集概览

入口图：CrownDamageCritical

配置`Assets/Resources/Crown/Task/CrownDamageCritical.json`，绑定TaskContextCrownBuff；护甲后单次暴击，由CrownPassiveDamage的EffectTask参数调用。

## 2. 入口图与关联图

### 入口图：CrownDamageCritical

- 驱动类型：行为树，Root.Tasks→Effect（HighLevelWar.TaskOnceCrownDamageCritical）。
- 字段来源摘要：固定环形模式由图常量；监听Event/EffectTask和暴击Probability/Multiplier由技能黑板；其余读取类型化参数。
- Blackboard来源摘要：技能CastCell/Target/Effect/Passive各自的独立CSV黑板，未复用前阶段隐含参数。
