# TaskOnceCrownUnitFlag

## 1. 节点声明

TaskOnceCrownUnitFlag；HighLevelWar.TaskOnceCrownUnitFlag。

## 2. 节点功能

累加本次单位标签的能力标志，成功后结束；不直接改变地形规则。未知标志位抛错，不发布部分结果。

## 3. 字段列表

- `Flags`，`CrownUnitFlags`，要附加的能力；可空，默认 `None` 表示不附加；`IgnoreTerrain` 表示无视地形标志，其他位非法。
