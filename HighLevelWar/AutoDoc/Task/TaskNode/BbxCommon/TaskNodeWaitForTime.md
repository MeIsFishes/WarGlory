# TaskNodeWaitForTime

## 1. 节点声明

TaskNodeWaitForTime；BbxCommon.TaskNodeWaitForTime。

## 2. 节点功能

等待指定秒数后成功，等待期间保持运行。有限顺序声明图也可以读取该节点的固定时长来安排后续事件，不改变正常执行时的等待行为。

## 3. 字段列表

- `Time`，`float`，等待秒数；可空，默认零；零或负数在普通执行的首次更新成功。顺序调度声明只接受非负有限常量时长，负数、NaN和无穷会被拒绝。
