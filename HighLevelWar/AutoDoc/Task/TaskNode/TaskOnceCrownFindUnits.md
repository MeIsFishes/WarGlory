# TaskOnceCrownFindUnits

## 1. 节点声明

TaskOnceCrownFindUnits，HighLevelWar.TaskOnceCrownFindUnits。

## 2. 节点功能

检索欧氏半径内的存活单位，按候选占地离中心最近的单元格计算距离。半径 1 包含四个正交相邻格，半径 1.5 另外包含四个对角格。匹配数量达到门槛时成功，否则返回无有效目标。每个单位只计一次。

## 3. 字段列表

- `Center`，`ECrownUnitSearchCenter`，可空，默认 `Caster`。可选施法者所在格、`CastCell` 当前查询格或 `Coordinates` 指定坐标。
- `CenterX` / `CenterY`，`int`，条件可空，在 `Coordinates` 模式提供地图坐标，默认零。
- `Radius`，`double`，不可空，默认零表示只查中心格，须为有限非负值。
- `Relation`，`ECrownScanRelation`，关系筛选；可空，默认 `Any`；`Enemy` 查敌军，`Friendly` 查同队。
- `Tags`，`ECrownUnitTag`，标签筛选；可空，默认 `None` 表示不限标签。
- `TagMatch`，`ECrownTagMatch`，可空，默认 `Any` 表示至少匹配一个标签，`All` 要求匹配全部配置标签。
- `VisibleOnly`，`bool`，可空，默认 false；true 仅保留施法者玩家可见单位，false 不限制可见性。
- `ExcludeCaster`，`bool`，可空，默认 false；true 排除施法者，false 允许其参与其他筛选。
- `MinimumCount`，`int`，可空，默认零表示只查询，正数表示最少匹配数量，负数无效。
- `OutputPrefix`，`string`，可空，默认空。设置后输出 `<Prefix>.Count` 和按战局单位顺序取到的 `<Prefix>.FirstId`，无匹配时 ID 为 -1。
