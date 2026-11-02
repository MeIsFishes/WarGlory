# CrownPassiveDamage

## 1. Task图集概览

入口图：CrownPassiveDamage

配置`Assets/Resources/Crown/Task/CrownPassiveDamage.json`，绑定TaskContextCrownPassive；单位作用域逐伤害监听，由卡尔监听被动PassiveTask调用。

## 2. 入口图与关联图

### 入口图：CrownPassiveDamage

- 驱动类型：行为树，Root.Tasks→Effect（HighLevelWar.TaskCrownPassiveListener）。
- 字段来源摘要：固定环形模式由图常量；监听Event/EffectTask和暴击Probability/Multiplier由技能黑板；其余读取类型化参数。
- Blackboard来源摘要：技能CastCell/Target/Effect/Passive各自的独立CSV黑板，未复用前阶段隐含参数。
- 关联图：CrownDamageCritical或CrownDamageShield，均同步TaskContextCrownBuff，按技能参数选择；伤害输入只在回调借用。
