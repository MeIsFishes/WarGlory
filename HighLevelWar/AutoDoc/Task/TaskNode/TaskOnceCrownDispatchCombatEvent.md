# TaskOnceCrownDispatchCombatEvent

## 1. 节点声明

类名：`TaskOnceCrownDispatchCombatEvent`；全名：`HighLevelWar.TaskOnceCrownDispatchCombatEvent`。

## 2. 节点功能

按当前事件同步执行本图订阅的响应，全部完成后成功。没有匹配的订阅时直接成功。

## 3. 字段列表

无可配置字段。

支持HealCompleted事件；主治疗完成派发一次，子效果Context复制目标、原始治疗抽样与实际恢复量，回收后不持有战局引用。
