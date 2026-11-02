# TaskNodeParallel

## 1. 节点声明

类名：TaskNodeParallel。全名：BbxCommon.TaskNodeParallel。

## 2. 节点功能

启动多个分支，所有已启动分支成功后整体成功；分支失败则整体失败并终止其他活动分支，支持已成功子节点的可选补偿。可配置跳过进入条件不成立的分支，用于彼此独立的评分因素；这不会忽略执行中失败。

## 3. 字段列表

- `Tasks`，`TaskConnectPoint`，并行分支连接；不可空，默认空连接集合，空集合成功，空子节点失败。
- `SkipUnavailableChildren`，`bool`，跳过不能进入的分支；可空，默认 false；true 跳过进入条件不成立的分支，false 保持普通并行失败语义。执行失败仍使整个节点失败。
