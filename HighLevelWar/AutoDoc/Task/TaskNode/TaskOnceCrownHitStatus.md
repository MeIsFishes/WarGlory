## 1. 节点声明

TaskOnceCrownHitStatus，HighLevelWar.TaskOnceCrownHitStatus。

## 2. 节点功能

筛选具名攻击对敌方的命中。击晕模式在伤害准备时按主动普通攻击组抽样，将加值和击晕期限写入本击载荷。目标承受本击后仍存活时施加击晕。流血保存独立到期层，满层刷新最早到期的一层。成功跳过不满足条件的事件，非法效果数值返回失败。

## 3. 字段列表

- `Operation`，`CrownHitStatusOperation`，效果类型。不可空，默认 `StunWithDamage`。该值表示主动普攻击晕和附伤，`Bleed` 表示为目标施加流血层。
