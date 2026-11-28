# TaskOnceCrownSpellEffect

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSpellEffect`，TaskOnceBase。

## 2. 节点功能

读取当前重的目标，提交带重次和实际目标的施法事件，调用一次标准伤害或状态结算，并把仍然生效的状态复制到该事件。一次合法效果之后设置 Resolved。没有目标或未触发的槽成功跳过。

## 3. 字段列表

- `CastIndex`，int，零基序号。
- `Operation`，ECrownSpellEffect，Fireblast、Ignite 或 Bloodlust。数值来自效果黑板。
