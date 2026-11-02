# 战场楷模被动图集

## 1. Task图集概览

入口图：CrownPassiveBattleExample

路径：Assets/Resources/Crown/Task/CrownPassiveBattleExample.json；绑定TaskContextCrownPassive。单位持有被动期间监听整体死亡结算，符合本人击杀条件时执行队友奖励；卸载结束监听。

## 2. 入口图与关联图

### 入口图：CrownPassiveBattleExample

- json路径：Assets/Resources/Crown/Task/CrownPassiveBattleExample.json。
- 驱动类型：行为树，由单位作用域持有。
- 图内职责：保持击杀事件监听。
- 节点摘要：TaskBtRoot唯一连接TaskCrownPassiveListener。
- 字段来源摘要：Event为DeathsSettled，EffectTask为CrownKillAura，均为Value。
- Blackboard来源摘要：技能CSV的elliott-battle-example行PassiveBlackboard。
- 可能打开的关联图：CrownKillAura。

### 关联图：CrownKillAura

- json路径：Assets/Resources/Crown/Task/CrownKillAura.json。
- 驱动类型：行为树，绑定TaskContextCrownBuff。
- 进入条件：整体死亡事件中拥有者存活且有合格本人击杀。
- 图内职责：按黑板及已学修正捕获其他友军，治疗或添加下一本人回合增益。
- 节点摘要：TaskBtRoot连接TaskOnceCrownKillReward，操作为AllyAura。
- 字段来源摘要：奖励与修正字段读取同名Blackboard。
- Blackboard来源摘要：该被动的PassiveBlackboard；范围及治疗增量读取既有升级修正。
- 后续图：CrownTechnologyModifier；定义参见既有CrownKillAura图集。
