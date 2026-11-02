# TaskNodeSequence

## 1. 节点声明

类名：`TaskNodeSequence`；全名：`BbxCommon.TaskNodeSequence`。

## 2. 节点功能

顺序执行子节点；全部成功则成功，首个失败则停止并失败，运行中的子节点阻止后续节点提前执行。

## 3. 字段列表

- `Tasks`，`TaskConnectPoint`，有序子节点；可空，默认空集合，空序列成功。
