# TaskOnceCrownDamageCritical

## 1. 节点声明

TaskOnceCrownDamageCritical；HighLevelWar.TaskOnceCrownDamageCritical。

## 2. 节点功能

在本次护甲及减伤后的准备阶段独立判定暴击，修改同一事件伤害和强化显示，不产生第二次命中。

## 3. 字段列表

- Probability，double，触发概率；不可空，默认0，范围0～1，0永不触发，负数/非数拒绝。
- Multiplier，double，触发倍率；不可空，默认0无效，必须≥1且有限；1保留伤害值。
