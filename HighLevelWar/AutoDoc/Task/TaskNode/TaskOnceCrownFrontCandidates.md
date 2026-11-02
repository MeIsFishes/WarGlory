## 1. 节点声明

TaskOnceCrownFrontCandidates；HighLevelWar.TaskOnceCrownFrontCandidates。

## 2. 节点功能

为已知或待探索建筑生成地面可达路线候选，记录据点资源价值、支持据点、沿途狭窄通道、支点及可见军力。只收集候选，不选择军事态势；空候选仍成功。敌军数据只来自当前观察列表。

## 3. 字段列表

- EnemyPadding，int；可空，默认0，敌军可影响范围相对于其移动力的距离修正，可为负数。
- SupportPadding，int；可空，默认0，己军可支援范围相对于其移动力的距离修正，可为负数。
- AdvancePercent，int；不可空，默认0，支点初始推进比例，限制在0至100；负值按0处理，0位于支持据点。此前途经更窄通道时优先记录通道为支点。

- IncludeFriendly，bool；默认 false，仅生成非友方目标；true 同时纳入己方和队友战略点。
