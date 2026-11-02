## 1. TaskContext声明

- 类名：`TaskContextCrownAttributeSourceSet`
- 全拓展名：`HighLevelWar.TaskContextCrownAttributeSourceSet`

## 2. 使用场景

承载一次玩家持续属性来源集合替换的输入。一次输入表示指定范围的完整最终来源集合，允许用空集合撤回；不表示增量添加，也不直接发放资源。输入引用仅供本次运行借用，回收时清除，不持有独立长期状态。

## 3. 字段列表

- `State`，`CrownBattleState`，目标战斗；不可空，默认 null。
- `Player`，`int`，目标玩家下标；不可空，默认 0；允许 0 至军队数组长度减一，不允许负数，目标军队必须存在。
- `SourcePrefix`，`string`，待替换来源 ID 的精确前缀，区分大小写；不可空，默认 null；长度至少 3，不能空白或以冒号开头，必须以冒号结尾。调用者应选择所需最小范围，例如 `settlement:b1:` 不会匹配 `settlement:b10:`；宽前缀会替换其所有子范围。
- `Sources`，`IReadOnlyList<CrownAttributeSource>`，指定范围的完整最终来源集；不可空，默认 null；空集合有效且表示撤回。每项非空、ID 唯一、以指定前缀开头且有非空后缀，属性与筛选须合法。建筑层固定值非负、倍率至少 1；来源会被复制，不保留输入列表作为权威。
