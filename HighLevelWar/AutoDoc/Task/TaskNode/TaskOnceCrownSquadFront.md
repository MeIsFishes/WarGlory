## 1. 节点声明

TaskOnceCrownSquadFront；HighLevelWar.TaskOnceCrownSquadFront。

## 2. 节点功能

为当前小队重置战线评分、累加单项指标或选择最高分战线。没有小队时失败；Reset/Score/Select没有战线时成功且不选目标；UseAssignment没有分配时失败并清空当前目标。平分使用候选顺序，评分前必须重置。

## 3. 字段列表

- Operation，ECrownSquadFrontOperation；不可空，默认Reset；Reset清空候选目标及评分，Score累加指标，Select选择最高分；UseAssignment显式读取本次SquadAssignments，成功时使用顶层分配的战略点及路线，不重新评分。
- Metric，ECrownSquadFrontMetric；条件可空，仅Score必需，默认StrategicValue；StrategicValue为总体战线分数，Distance为距支点格数，Headquarters为主城标志，AssignedSquads为其他有成员的已分配队数，ExistingRoute为保留原战线标志，Threat为观察敌军力量，FriendlyOwned为观察归属是否己方或队友的标志。
- Weight，double；条件可空，仅Score必需，默认0；指标乘此值加入分数，负数为惩罚，0不改变分数，代码不限制范围。
