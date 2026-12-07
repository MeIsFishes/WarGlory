## 1. 节点声明

TaskOnceCrownHitStatus，HighLevelWar.TaskOnceCrownHitStatus。

## 2. 节点功能

击晕模式在主动普通攻击的伤害准备时抽样，登记本击附伤及眩晕。流血和中毒在命中后给目标增加一层，满层时刷新最早到期的一层。中毒模式也可在伤害准备时向敌方近战攻击者反施中毒，同一攻击组对同一受击者触发一次。

## 3. 字段列表

- `Operation`，`CrownHitStatusOperation`，效果类型。不可空，默认 `StunWithDamage`。`StunWithDamage` 登记主动普攻的附伤及眩晕，`Bleed` 施加流血层，`Poison` 按事件施加命中或受击中毒层。
