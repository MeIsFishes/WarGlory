# TaskOnceCrownDispatchCombatEvent

## 1. 节点声明

类名：`TaskOnceCrownDispatchCombatEvent`；全名：`HighLevelWar.TaskOnceCrownDispatchCombatEvent`。

## 2. 节点功能

同步广播本次攻击开始、攻击完成、治疗完成或所属方回合开始事件；所有响应执行完毕后成功。

## 3. 字段列表

无可配置字段。

支持HealCompleted事件；主治疗完成派发一次，子效果Context复制目标、原始治疗抽样与实际恢复量，回收后不持有战局引用。
