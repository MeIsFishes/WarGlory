## 1. 节点声明

TaskOnceCrownDefenseLine；HighLevelWar.TaskOnceCrownDefenseLine。

## 2. 节点功能

为需要驻防的队伍准备分散防区与成员槽位，不直接发出移动指令。要求本次小队规划完成，重复准备失败；无安全位置时保留原地候选并成功。医疗命令不参与驻防，成员军事图优先处理撤退、掩护和医疗命令。正式通行、视野、占位、生产占地及危险检查始终生效，字段只控制合格位置之间的偏好。

## 3. 字段列表

以下整数均可空，允许非负，负值报错；0表示取消该偏移、半径或评分项。

- CenterOffset，int；默认3；防区中心朝目标方向的偏移格数。
- MaxDistance，int；默认8；防区中心距所守位置的最大格距。
- SquadSeparation，int；默认3；队伍防区之间期望的最小格距。
- DistanceWeight，int；默认20；候选与期望位置距离的惩罚权重。
- TravelWeight，int；默认1；实际通行成本惩罚权重。
- DangerWeight，int；默认20；可见预计伤害的惩罚权重。
- OverlapPenalty，int；默认200；防区间隔不足时的额外惩罚。
- KeepCenterBonus，int；默认24；保持既有集合中心的评分奖励。
- KeepPostBonus，int；默认12；保持既有守卫槽位的评分奖励。
- TerrainWeight，int；默认2；地形护甲的评分奖励权重。
- RearOffset，int；默认1；支援成员位于防区后方的偏移及前沿深度限制，0允许同深度槽位。
- PreferSeparateSectors，bool；可空，默认true；true先搜间隔足够的防区，无候选才放宽，false统一评分。
- UseForwardBuilding，bool；可空，默认true；true允许非防守使命队选择更靠近威胁方向的己方可见据点，false使用基地。
- KeepFieldPosition，bool；可空，默认true；true使已出发且正在补员的非防守使命队，以其现有前排位置为驻地，false采用据点偏移搜索。
- FaceNearestEnemy，bool；可空，默认true；true优先面向基地附近最近可见敌人，false沿共同目标方向；无有效方向时使用固定轴作为几何兜底。
- FrontRoles，ECrownSquadMemberRole掩码；可空，默认Tank|Assault；按成员编成职责选择先安排的前排和野外补员驻地锚点，不按射程推断。
- RearRoles，ECrownSquadMemberRole掩码；可空，默认Ranged|Healer|Support；匹配的成员受RearOffset后排限制。与FrontRoles重叠或包含未知位时报错；None表示不匹配任何成员。两组之外的职责使用普通槽位，无前排时以稳定顺序的存活成员作几何锚点，不暗中按兵种能力补前排。

FrontRoles与RearRoles均不得含未知位，且交集必须为空；Tank为肉盾、Assault为突击、Ranged为远程、Healer为治疗、Support为支援职责，允许按位组合筛选。
