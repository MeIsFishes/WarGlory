## 1. 节点声明

TaskOnceCrownSquadOrder；HighLevelWar.TaskOnceCrownSquadOrder。

## 2. 节点功能

为当前小队应用明确命令与目标来源，保存战线身份；没有当前小队时失败。掩护命令同时占用本次掩护容量，不直接执行移动或战斗。

AssignedObjective 使用小队已保存的战略点，目录暂时缺项时仍保留原目标；没有保存目标或地图中目标不存在时失败，不部分修改命令。

## 3. 字段列表

- Order，ECrownSquadOrder；不可空，默认Advance；Advance推进、Guard驻防、Screen掩护、Retreat撤退、Medical医疗命令。
- Point，ECrownSquadPoint；不可空，默认Objective；Objective为战线据点或共同目标，Strongpoint为战线支点，Support为战线支援点或主城，Home为小队集结点并关联主城，Current为存活成员平均位置，Candidate为已搜索的单位候选。上述来源缺少路线时按当前共同目标、主城或集结点回退。AssignedObjective只使用保存的FrontId（缺省时TargetBuilding），以该建筑锚点恢复目标位置，保留战略点身份，不采用上述回退；旧撤退位置不作为战略点位置。


- Range，int，默认0，回池归零；NearbyNeutralVillage模式的集结队周边搜索距离，可由黑板绑定。
- Point=NearbyNeutralVillage：只处理有成员的集结队，选择中心范围内最近的已知中立村庄，保存AssemblyObjective。已有目标仍中立时保持；易主后本次清除。该模式不更改主命令、战略点、集结点或生产绑定；无候选时正常成功。
