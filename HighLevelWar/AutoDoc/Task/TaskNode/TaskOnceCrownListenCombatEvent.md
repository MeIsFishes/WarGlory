# TaskOnceCrownListenCombatEvent

## 1. 节点声明

类名：`TaskOnceCrownListenCombatEvent`；全名：`HighLevelWar.TaskOnceCrownListenCombatEvent`。

## 2. 节点功能

订阅一次同步战斗事件图内的指定事件，事件到达时先运行基础效果图，再按所属玩家已完成科技的事件响应执行配置效果图；注册后成功。也支持技能效果 Context 持有的本次 Buff 事件通道；技能整体攻击与反击完成后可同步接收 DeathsSettled，回调不再额外重复派发科技。订阅仅在本次图回收之前有效，不适用于跨帧等待事件；效果图失败或缺少效果key抛错。

支持 UnitCreating 创建时事件与 UnitSpawned 创建后事件，分别选择对应效果图及同名配置响应；前者可初始化实例身份，后者保留原出生科技效果。两阶段不会相互替代或重复派发。

## 3. 字段列表

- `Event`，`CrownCombatEventKind`，订阅事件；不可空，默认 `AttackCompleted`（完成一组攻击或反击），`OwnTurnStarted` 表示所属方回合开始。
- `EffectTask`，`string`，响应时执行的效果图key；不可空，默认null，空值抛错。

支持MoveCompleted：真实移动结算结束派发，零位移不派发，部分移动受阻也派发；其基础图不消耗强行军。支持OwnTurnEnded供到期配对Buff清理。支持HealCompleted事件；主治疗完成派发一次，子效果Context复制目标、原始治疗抽样与实际恢复量，回收后不持有战局引用。

- EffectBlackboard，string，回调效果的标准有类型初始黑板；可空，默认 null 表示无额外注入，非法格式抛错。回池清除，回调独立注入，不借用其他阶段黑板。
