## 1. 节点声明

TaskConditionCrownMilitaryTarget；HighLevelWar.TaskConditionCrownMilitaryTarget。

## 2. 节点功能

查询当前军事搜索候选的一项事实，使候选资格由图决定。保持发起单位不变，不改变候选或持久任务。没有有效候选作用域时报错；单位专用条件遇到建筑候选时报错，Invert不吞掉错误。

## 3. 字段列表

- Condition，ECrownMilitaryTargetCondition；不可空，默认Frontline；Frontline按真实能力判断近战非治疗非间接且可攻击，Support判断治疗/间接/远程能力，Guard查询当前驻军名单，Retreating查询撤退任务，ExistingPartner匹配发起者原伙伴，HealthAtLeastFraction比较健康比例，DistanceWithin/DistanceAbove比较发起者至候选锚点格距，ObjectiveDistanceWithin比较候选锚点至显式参考格距，EnemyWithin比较可见敌方占地至候选锚点距离，HasSquad检查候选已编队，MemberRole按已赋编成职责筛选。除四个距离条件外均要求单位候选。能力条件不覆盖已赋职责，是否先判断HasSquad由图决定。
- Threshold，int；条件可空，默认0；HealthAtLeastFraction为正分母，判断生命乘分母大于等于最大生命，零或负数报错；四个距离条件为非负格距，零只匹配同锚点/占地或严格离开原格，负数报错；其他条件忽略。
- Invert，bool；可空，默认false；false使用原判断，true反转成功与失败，配置与作用域错误仍抛出。
- MemberRoles，ECrownSquadMemberRole掩码；条件可空，仅MemberRole使用，默认None不匹配；Tank肉盾、Assault突击、Ranged远程、Healer治疗、Support支援，可按位组合，未知位报错；要求候选已编队且职责与掩码相交。
