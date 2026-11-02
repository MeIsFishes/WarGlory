## 1. 节点声明

TaskConditionCrownSquadSituation；HighLevelWar.TaskConditionCrownSquadSituation。

## 2. 节点功能

只读当前小队的使命、命令、受压程度、健康或掩护容量。条件成立成功，否则失败；Invert反转结果。

## 3. 字段列表

- Condition，ECrownSquadSituation；不可空，默认Mission；Mission匹配模板使命，Order匹配命令，UnderThreat比较邻近观察敌军与友军生命护盾量，HealthBelowPercent比较存活成员生命比例，HasFrontline检查近战前排，ScreenSlotsBelow检查本次已指派掩护队数，ArmyPosture匹配总体态势，ReplenishmentClosed检查停止补员。
- Mission，ECrownSquadMission；条件可空，仅Mission条件必需，默认Defend；Defend守卫、Assault进攻、Capture占领、RaidRanged袭击远程、Medical医疗。
- Order，ECrownSquadOrder；条件可空，仅Order条件必需，默认Advance；Advance推进、Guard驻防、Screen掩护、Retreat撤退、Medical医疗命令。
- Posture，ECrownArmyPosture；条件可空，仅ArmyPosture条件必需，默认Expansion；Expansion扩张、Offensive攻势、Defensive守势、Emergency紧急。
- Threshold，int；条件可空，仅UnderThreat/HealthBelowPercent/ScreenSlotsBelow必需，默认0；分别为敌我比例百分数、生命百分数、队数上限，均严格比较。0的受压门槛表示存在邻近敌军即满足；负数不被代码裁切。
- Range，int；条件可空，仅UnderThreat使用，默认0；敌我各自移动力之外的影响距离，负值缩短距离，不裁切。
- Invert，bool；可空，默认false；true反转条件，false直接返回条件结果。
- MemberRoles，ECrownSquadMemberRole掩码；默认None，仅HasMemberRole条件使用。查询当前队伍的存活己方成员是否有职责与掩码相交，排除死亡及失效关联；None不匹配，未知位报错。该条件读取编成职责，原HasFrontline仍查询真实兵种能力，两者不能混同。

AssignedObjectiveSecured 读取本次 SquadAssignments 中当前小队的分配点；归属是己方或队友，且建筑占地至可见敌军占地的距离均超出 Range 时成立。无分配或未知归属不成立；Range 此时为非负固定格距，不是移动力修正。条件只读，不清目标，不下命令。

AssignedObjectiveOwned 按持久 FrontId（无值时 TargetBuilding）查询已知建筑归属；己方或队友占领即成立，不要求周围安全，不以抵达、击杀守军、占领进度增加判定完成。未知或不存在目标返回 false。小队图读取 StrategySquad；成员图无 StrategySquad 时从 StrategyUnit 的所属小队读取，因而 Mission 与 AssignedObjectiveOwned 可在成员入口独立组合。
