# CrownPassiveDamage

## 1. Task图集概览

入口图：CrownPassiveDamage

配置`Assets/Resources/Crown/Task/CrownPassiveDamage.json`，绑定TaskContextCrownPassive；单位作用域逐伤害监听，由卡尔、半猛犸、吸血蝙蝠等单位的监听被动调用。

## 2. 入口图与关联图

### 入口图：CrownPassiveDamage

- 驱动类型：行为树，Root.Tasks→Effect（HighLevelWar.TaskCrownPassiveListener）。
- 字段来源摘要：Effect.Event与Effect.EffectTask来自技能黑板，效果图参数由各技能被动黑板独立注入。
- Blackboard来源摘要：技能CastCell/Target/Effect/Passive各自的独立CSV黑板，未复用前阶段隐含参数。
- 关联图：CrownDamageCritical、CrownDamageShield、CrownDamageSplash 或 CrownAttackLifesteal，均同步TaskContextCrownBuff，按技能参数选择；伤害输入只在回调借用。
