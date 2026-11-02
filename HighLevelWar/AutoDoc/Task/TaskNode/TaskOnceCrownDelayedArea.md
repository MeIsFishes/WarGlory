# TaskOnceCrownDelayedArea

## 1. 节点声明

类名：TaskOnceCrownDelayedArea；全名：HighLevelWar.TaskOnceCrownDelayedArea。

## 2. 节点功能

同步只读预览或创建/注入延迟区域；Preview输出实际阶段范围与可选目标拒绝，不改变战局，Commit仅真实登记/增强成功才设置Resolved。跨回合状态归战局，节点不自行扣资源或保留监听。

## 3. 字段列表

- `Mode`，`ECrownDelayedAreaMode`，操作；可空，默认Preview。Preview生成只读结果，Commit登记或注入；非法枚举拒绝。
