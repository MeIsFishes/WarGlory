# TaskContextCrownAnimation

## 1. TaskContext声明

TaskContextCrownAnimation；HighLevelWar.TaskContextCrownAnimation。

## 2. 使用场景

承载一次动画候选筛选的事件状态。重攻击表示本次抽样高于伤害或治疗区间中点；重受击按生命损失及最大生命关系判定，致死一律作为重受击；移动表示当前正在移动。所有候选共享同一输入，不改战斗数值。符合条件的候选均参与等概率随机选择。

## 3. 字段列表

无注册的Context配置字段，EField为空。

| 事件状态 | 类型 | 语义与可空性 |
| --- | --- | --- |
| heavyAttack | bool | 不可空；是否属于重攻击抽样，true/false。 |
| heavyHit | bool | 不可空；是否使用重受击候选，包含全部致死反应，true/false。 |
| moving | bool | 不可空；是否使用移动状态，true/false。 |
