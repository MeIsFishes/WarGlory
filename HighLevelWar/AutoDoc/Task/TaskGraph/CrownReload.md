# 装填与回合Buff图集

## 1. Task图集概览

入口图：CrownBuffEvents

配置位于 `Assets/Resources/Crown/Task/CrownBuffEvents.json`，绑定 `HighLevelWar.TaskContextCrownBuff`。入口先注册创建时、创建后、攻击前后与回合等事件监听，再同步广播本次事件。创建时登记实例身份，创建后执行原出生响应，攻击触发装填效果图，回合开始触发到期清理图；处理完即结束并回收订阅，持久效果保存为单位Buff记录或实例属性来源。

## 2. 入口图与关联图

### 入口图：CrownBuffEvents

- json路径：`Assets/Resources/Crown/Task/CrownBuffEvents.json`。
- 驱动类型：行为树。
- 图内职责：建立本次事件的监听作用域并派发事件。
- 节点摘要：Root为TaskBtRoot，Sequence为TaskNodeSequence；ListenAttack、ListenTurn为TaskOnceCrownListenCombatEvent；Dispatch为TaskOnceCrownDispatchCombatEvent。
- 字段来源摘要：ListenAttack.Event ← Value.AttackCompleted，EffectTask ← Value.CrownAfterAttack；ListenTurn.Event ← Value.OwnTurnStarted，EffectTask ← Value.CrownExpireBuffs；Dispatch使用本次运行输入的事件。
- Blackboard来源摘要：未读取Blackboard。
- 可能打开的关联图：CrownAfterAttack、CrownExpireBuffs，分别使用独立池化Context复制本次事件输入。

新增监听 ListenCreating（TaskOnceCrownListenCombatEvent），Event ← Value.UnitCreating，EffectTask ← Value.CrownOnCreating；原 TaskOnceCrownListenCombatEvent_7 保留 Event ← Value.UnitSpawned，EffectTask ← Value.CrownAfterSpawn。两者均在本次派发前注册，使用独立关联 Context。

### 关联图：CrownOnCreating

- json路径：`Assets/Resources/Crown/Task/CrownOnCreating.json`。
- 驱动类型：行为树。
- 进入条件：UnitCreating，主体尚未绑定所属方最终属性和加入战场。
- 图内职责：为召唤定义动态登记召唤物身份，普通单位成功跳过。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ TagSummon（HighLevelWar.TaskOnceCrownUnitTags）。
- 字段来源摘要：AddedTags ← Value.Summon；SummonDefinitionsOnly ← Value.true；SourceId ← Value.identity:summon。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：无；监听随后派发同名 UnitCreating 配置响应。

### 关联图：CrownAfterSpawn

- json路径：`Assets/Resources/Crown/Task/CrownAfterSpawn.json`。
- 驱动类型：行为树。
- 进入条件：UnitSpawned，主体已初始化生命护盾并加入战场。
- 图内职责：保留创建后的基础扩展入口。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Effects（BbxCommon.TaskNodeSequence，空）。
- 字段来源摘要：无配置字段。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：监听随后按原机制执行 UnitSpawned 科技配置响应。

### 关联图：CrownAfterAttack

- json路径：`Assets/Resources/Crown/Task/CrownAfterAttack.json`。
- 驱动类型：行为树。
- 进入条件：监听到AttackCompleted。
- 图内职责：对配置Reload的存活攻击者施加仅限制装填武器的Buff，包括实际发生的反击；一组多击只施加一次。
- 节点摘要：Root为TaskBtRoot；Effect为TaskOnceCrownBuff。
- 字段来源摘要：Operation ← Value.ApplyReload，Kind ← Value.AttackBlocked，Turns ← Value.1，UseAttackReloadTurns ← Value.true；实际回合数读取Context.AttackId的攻击表ReloadTurns。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：无。

### 关联图：CrownExpireBuffs

- json路径：`Assets/Resources/Crown/Task/CrownExpireBuffs.json`。
- 驱动类型：行为树。
- 进入条件：监听到OwnTurnStarted，回合计数已经递增。
- 图内职责：清除所属方到期AttackBlocked，再激活本期待生效的基础伤害Buff；玩家按OwnTurn，中立按Round。
- 节点摘要：Root为TaskBtRoot；Effect为TaskOnceCrownBuff。
- 字段来源摘要：原Effect.Operation ← Value.Expire；Kind和Turns保留配置默认值，本操作不使用。追加ScheduledDamage（HighLevelWar.TaskOnceCrownBuff），Operation ← Value.ActivateScheduled，置于原清理之后。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：无。

### 关联图：CrownBeforeAttack

- json路径：`Assets/Resources/Crown/Task/CrownBeforeAttack.json`。
- 驱动类型：行为树。
- 进入条件：AttackStarted；此回合清理路径不触发。
- 图内职责：当前空Sequence。
- 节点摘要：Root驱动Effects序列。
- 字段来源摘要：无配置字段。
- Blackboard来源摘要：未读取Blackboard。
- 后续图：无。

攻击后当前使用CrownAfterAttack，启用UseAttackReloadTurns，按实际武器读取回合数；原CrownApplyReload仍为默认false、固定Turns1，资源保留，当前事件入口不再引用。攻击组内的事件关联见CrownCombat。

共享入口亦监听HealCompleted并关联CrownAfterHeal，完整关系见[CrownHealing](CrownHealing.md)。


### 关联图：CrownAfterMove

- json路径：Assets/Resources/Crown/Task/CrownAfterMove.json。
- 驱动类型：行为树。
- 进入条件：MoveCompleted，整段移动结算后实际位置改变；中途受阻且有位移也派发。
- 图内职责：空基础序列，移动不消耗强行军；后续支持全局MoveCompleted科技响应。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（BbxCommon.TaskNodeSequence，空）。
- 字段来源摘要：无字段。
- Blackboard来源摘要：本图不读取Blackboard；后续CSV响应由科技绑定注入。
- 后续图：匹配的CSV响应图。
