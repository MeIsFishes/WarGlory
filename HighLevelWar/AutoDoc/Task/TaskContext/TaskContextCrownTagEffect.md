# TaskContextCrownTagEffect

## 1. TaskContext声明

TaskContextCrownTagEffect；HighLevelWar.TaskContextCrownTagEffect。

## 2. 使用场景

表示一次单位标签能力重建，可同时累加多个标签效果。所有匹配图成功后才发布结果，未匹配标签保持无额外能力。

## 3. 字段列表

- `PendingFlags`，`CrownUnitFlags`，本次待发布能力集合；可空，默认 `None`；运行时字段，不暴露为图的可配置字段。
