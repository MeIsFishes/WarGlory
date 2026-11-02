# TaskOnceCrownUnitTags

## 1. 节点声明

TaskOnceCrownUnitTags；HighLevelWar.TaskOnceCrownUnitTags。

## 2. 节点功能

使用 TaskContextCrownBuff.Unit，为单位实例登记动态身份标签来源；同一 SourceId 替换而不重复叠加。不登记玩家来源，不自动恢复生命。单位或来源标识缺失时失败，非法标签位抛错；限定召唤定义但当前定义非召唤物时成功跳过。读取 CrownUnitCsvData.IsSummon，不依赖运行时施工信息。节点回池清空配置字段，来源随单位实例生命周期保存与回收。

## 3. 字段列表

- `AddedTags`，`ECrownUnitTag`，附加身份标签；可为空集，默认 None，不附加标签。
- `SummonDefinitionsOnly`，`bool`，是否仅处理召唤定义；可空，默认 false，处理所有单位；true 只处理召唤定义，其他单位成功跳过。
- `SourceId`，`string`，实例属性来源的稳定标识；不可空且不能空白，默认 null，缺失则失败。
