# TaskOnceCrownKillReward

## 1. 节点声明

类名：TaskOnceCrownKillReward；全名：HighLevelWar.TaskOnceCrownKillReward。

## 2. 节点功能

在 DeathsSettled 事件按死亡筛选与死者 ID 去重发奖：SelfHeal固定回复本人；AllyAura捕获中心曼哈顿范围内其他同队活单位名单，即时回复并添加下一所属回合基础伤害Buff。同名同一期不叠加，名单不随移动变更。无合格死者仍成功；错误事件或非法参数抛错，不创建异步任务。

## 3. 字段列表

- DeathFilter，CrownKillRewardDeathFilter，可空。默认 OwnEnemyKill 要求本人击杀敌军，AnyWithinRadius 检查死者占地到受益者的距离。
- DeathRadius，int，范围模式使用的非负半径，默认零，仅包含距离为零的死者，负值拒绝。
- Operation，CrownKillRewardOperation，奖励类型；不可空，默认SelfHeal，SelfHeal回复本人，AllyAura捕获队友并发奖。
- SelfHeal，int，本人回复量；条件可空，AllyAura不使用，默认0，非负，0不回复，负值抛错。
- AllyRadius，int，队友基础半径；条件可空，SelfHeal不使用，默认0，非负，0仅匹配同位置其他单位，负值抛错。
- AllyHeal，int，队友基础回复量；条件可空，SelfHeal不使用，默认0，非负，0不回复，负值抛错。
- DamageBonus，double，队友基础伤害比例；条件可空，SelfHeal不使用，默认0，范围0至99，0不加Buff，负值/非有限数/超限抛错。
- StackKey，string，延期伤害同名叠加标识；条件可空，仅AllyAura且DamageBonus大于0时必填，默认null，空不生成标识，必填分支空值抛错。
- RadiusModifier，string，已学升级提供的范围修正种类；可空，默认null，空不附加范围。
- HealModifier，string，已学升级提供的回复修正种类；可空，默认null，空不附加回复。
- SelfRestoreSp，int，本人每次有效敌方击杀回复SP；条件可空，Operation=SelfHeal时使用，默认0，非负，0不回复，负值抛错；不超过SP上限，不把召唤物击杀归为英雄本人击杀。
