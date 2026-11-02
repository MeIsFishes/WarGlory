## 1. 节点声明

TaskOnceCrownMilitaryTargetScore；HighLevelWar.TaskOnceCrownMilitaryTargetScore。

## 2. 节点功能

向当前军事候选分数累加一个观察指标乘权重。只修改本候选临时分数，不选目标或改任务。每候选查询开始时分数为零；没有有效作用域、指标对象类型不符、权重或累计分数非有限时报错。最高分候选优先，现伙伴跨候选优先级由外层Selector表达。

## 3. 字段列表

- Metric，ECrownMilitaryTargetMetric；不可空，默认Distance；Distance为发起单位锚点至候选锚点格距，ObjectiveDistance为候选锚点至显式参考格距，均非路径成本；AssignedUnits为其他己方存活单位中任务TargetBuilding相同的人数，只允许建筑候选；EnemiesNearby为可见敌军占地距候选锚点不超过Radius的观察条目数；ExistingPartner仅单位候选，等于发起者原伙伴为1，否则0。
- Weight，double；不可空，默认0；有限数，零不改变分数，负数惩罚，非有限值报错。
- Radius，int；条件可空，仅EnemiesNearby使用，默认0；非负，零仅统计占地包含候选锚点的观察敌军，负数报错；其他指标忽略。
