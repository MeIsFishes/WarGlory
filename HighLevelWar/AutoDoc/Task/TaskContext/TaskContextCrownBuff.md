# TaskContextCrownBuff

## 1. TaskContext声明

类名：`TaskContextCrownBuff`；全名：`HighLevelWar.TaskContextCrownBuff`。

## 2. 使用场景

承载一次技能开始、技能完成、攻击开始、攻击完成、治疗完成、出生、移动完成或所属方回合开始/结束事件及其Buff效果。事件同步执行，状态属于当前战局；关联效果使用独立Context，订阅不跨帧保存。Unit 注册为可配置对象字段，供单位标签条件复用。

## 3. 字段列表

- `State`，`CrownBattleState`，当前战局；不可空，默认null。
- `Unit`，`CrownUnitState`，攻击、治疗、出生或完成移动的主体；条件可空，回合事件不需要；默认null。
- `AttackId`，`string`，本次实际攻击或治疗方式；条件可空，回合及出生事件可空，默认null；用于按实际方式判定装填与治疗溅射。装填节点UseAttackReloadTurns启用时读取该方式的ReloadTurns；反击同样使用发起者武器和Owner回合。
- `Player`，`int`，事件所属玩家；攻击/治疗为发起者Owner，回合事件为该回合所属方；默认0，-1表示中立按完整轮数计时，其余须为有效玩家编号。
- `Settlement`，`CrownBuildingState`，占领完成后的据点，只在 SettlementCaptured 提供。
- `DispatchScope`，`TaskContextCrownBuff`，被动回调借用的原事件上下文。范围效果按来源与目标去重，去重集合随原事件回池，子回调不持久化。
- `Event`，`CrownCombatEventKind`，本次事件；不可空，默认AttackCompleted，OwnTurnStarted表示所属方回合开始。
- `Events`，`MessageHandler<CrownCombatEventKind>`，本次同步图或技能效果作用域的事件通道；不可空，默认空订阅集合。

- `Target`，`CrownUnitState`，单体目标；条件可空，散射及回合事件为空，默认null。
- `Deaths`，`List<CrownAttackDeath>`，借用死亡值记录；条件可空，回合事件为空，默认null；AttackCompleted仅本组，DeathsSettled为整体攻击/反击/相关效果完成后的记录；回池只解除引用。

- SourceId，string，本次效果来源标识；条件可空，无来源的基础事件为空，默认null，关联Context复制，回池解除引用。
- SourceName，string，本次效果来源显示名；条件可空，无来源基础事件为空，默认null，关联Context复制，回池解除引用。

- `CompletedCallbacks`，`int`，本次已成功执行的关联效果图数量；不可空，默认0，回池归零。

- `HealingRoll`，`int`，主治疗未按缺失生命截断的原始抽样；默认0。治疗完成事件复制给关联Context，回池归零。
- `PrimaryHealing`，`int`，主目标实际恢复量；默认0，回池归零。附带治疗应按HealingRoll计算，不按此值。

单位创建时使用UnitCreating：主体已具备标识、定义、所属方及坐标，尚未授予科技技能、绑定所属方最终属性、初始化生命护盾或加入战场。CrownOnCreating 可登记实例身份标签，召唤定义由 CrownUnitCsvData.IsSummon 判断，此时运行时 Summon 施工信息尚不存在。单位创建后仍使用UnitSpawned，此时单位已初始化并加入战场；旧出生科技响应保留该阶段。两个事件分别匹配同名配置响应，不相互重放。己方回合结束使用OwnTurnEnded。事件响应上下文接收对应配置的有类型参数；各响应独立借用事件主体和死亡/治疗输入，结束后不持有战局引用。

- `SkillId`，`string`，本次技能身份；条件可空，SkillStarted/SkillCompleted使用，其他事件可空，默认null，回池解除引用。
- `TriggerSkillId`，`string`，被动回调所接收的实际施放技能，供魔法屏障判断触发范围。被动效果使用自己的 `SkillId` 标识来源，回池清空触发技能字段。

- Damage，CrownDamageEvent，单次伤害准备/完成阶段的借用输入；条件可空，其他事件为空；持有Actor/Target、护甲后Amount、攻击完成时的税前PreMitigationAmount、强化标记、AttackId及完成后的Loss；税前值包含本击出手倍率与反击修正，不含主目标护甲、来源减伤或盾血截断，非攻击附带效果保持零，事件回池归零，回池只解除引用。

- `EffectTriggered`，bool，仅在本次效果图上下文生效。保命节点成功设置后，表现请求节点才可登记命中表现。
- LethalDamagePending 借用 Damage 的 HpBefore、PendingHpLoss 与 Target。ForecastSkills 非空时是伤害区间预览，各次命中只消费该列表中的技能冷却，禁止登记表现。
