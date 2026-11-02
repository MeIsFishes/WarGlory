## 1. 节点声明

TaskOnceCrownEmergencyResponders；HighLevelWar.TaskOnceCrownEmergencyResponders。

## 2. 节点功能

为当前选定的大本营危机生成本次响应名单，不派兵、不改变编成。要求MilitaryObserved和ThreatsReady，缺失或未配置候选图会报错；无危机时清空名单并成功。逐己方活单位同步调用候选图，失败表示不合资格，成功才检查地形通达成本。不会先占名额再排除医疗、掩护等单位。

候选按通行成本除移动力排序，交叉乘法比较、相同则按单位ID；不含动态占位。不可达跳过；零移动只允许成本0的单位，以分母1处理。人数desired=max(MinimumCount,范围内敌人数×UnitsPerThreat)，容量max(1,全部活己军数−ReserveCount)，实际取desired、容量和合格候选数的最小值。desired=0可无人响应。ReserveCount只控制数量，不保证其他基地有适当驻军。每敌军按观察列表只计一次。

当前图在旧任务刷新前和本次编成、驻守选择后各调用一次，分别供旧任务有效性与最终指派使用。finally恢复StrategyUnit并归还临时列表，名单由Context回收清空。

## 3. 字段列表

- CandidateTaskKey，string；不可空，默认null；当前单位只读资格子图，不得改任务、编成或响应名单，也不能返回未完成状态；现有公共图排除医疗/掩护/撤退及其他总部争夺成员，并检查响应距离。
- MinimumCount，int；可空，默认0，非负；期望响应人数下限，仍受容量与候选限制。
- ReserveCount，int；可空，默认0，非负；从全部活己军中预留的数量，紧急情况下容量至少为1。
- UnitsPerThreat，int；可空，默认0，非负；每个范围内敌军贡献的期望响应人数；与MinimumCount取较大值。
- ThreatReachBonus，int；可空，默认0，非负；敌军占地到目标基地锚点距离不超过敌军移动力加此值时计数。以上数值负值均报错。
