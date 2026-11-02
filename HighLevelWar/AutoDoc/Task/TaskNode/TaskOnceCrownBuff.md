# TaskOnceCrownBuff

## 1. 节点声明

类名：`TaskOnceCrownBuff`；全名：`HighLevelWar.TaskOnceCrownBuff`。

## 2. 节点功能

对需要装填的存活单位施加装填Buff，或清除指定所属方已到期的AttackBlocked Buff；无适用单位时仍成功。同类Buff取较晚到期时刻，不叠加份数。

ActivateScheduled激活所属玩家本期待生效的基础伤害来源，并清除过期记录；ExpireScheduled在所属玩家回合末清除本期基础伤害来源与Buff。当前期和下一期待期独立，旧Expire仅处理AttackBlocked。

## 3. 字段列表

- `Operation`，`CrownBuffOperation`，效果操作；不可空，默认 `ApplyReload`（施加装填），`Expire` 仅清除已到期AttackBlocked，不处理破甲或强行军配对。

  ActivateScheduled表示激活本期待期伤害，ExpireScheduled表示回合末撤回本期伤害；两操作不使用Kind、Turns、UseAttackReloadTurns。未定义操作抛错。
- `Kind`，`CrownBuffKind`，施加的效果类型；条件可空，`Expire` 时不使用；默认 `AttackBlocked`，只禁止需要装填的攻击方式、该方式反击与散射，其他合法武器与移动不受影响。
- `Turns`，`int`，完整禁用装填武器的己方回合数；条件可空，`Expire` 时不使用；默认1，施加模式仅允许大于等于1，零或负数抛错；到期时刻为当前己方回合加Turns加1。


- `UseAttackReloadTurns`，`bool`，装填回合的参数来源开关；不可空，默认false。ApplyReload且true时读取Context实际AttackId的ReloadTurns，0表示不施加或延长装填，正数表示完整禁射回合数；false保留固定Turns。Expire不使用。
