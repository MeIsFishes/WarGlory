## 1. 节点声明

TaskOnceCrownTaskMaintenance；HighLevelWar.TaskOnceCrownTaskMaintenance。

## 2. 节点功能

对当前单位已有任务执行一个明确指定的维护操作，不选择策略分支。需要TaskContextCrownAi及有效StrategyUnit/Strategy；没有当前任务或参数非法时抛异常，防止错误被Selector兜底吞掉。操作不会凭规划更新LastProgressTurn，实际行动仍由普通命令结算记录。

## 3. 字段列表

- Operation，ECrownTaskMaintenance；不可空，默认Invalid并报错。AdvanceWaypoints推进已抵达路点（侧翼距离1，其它任务精确锚点）；FollowPartner更新为存活伙伴位置；BeginWait首次开始等待；ReleasePartner只解除当前任务伙伴关系、清理等待及路点并延长冷却；Rewrite修改类型/半径与可选姿态；Invalidate清除任务并记录结果及冷却；HoldArrival保持到达姿态和结果；ObserveTaskProgress计算距离并记录检查回合。
- Kind，ECrownStrategicTask；条件可空，默认None；Rewrite时必须为有效非None枚举，其它操作忽略。改写保留任务年龄、真实进展时间、目标、路点索引及已有结果。
- Stance，ECrownBattleStance；可空，默认枚举零值；HoldArrival使用，Rewrite仅ChangeStance为true时使用。非法枚举报错。
- ChangeStance，bool；可空，默认false；true允许Rewrite改变姿态，false保留。
- Radius，int；条件可空，默认0；Rewrite的目标半径，允许0至8，其它操作忽略。
- Cooldown，int；可空，默认0，允许非负，负数报错；ReleasePartner/Invalidate/HoldArrival取原冷却与当前己方回合加此值的较大者，其它操作忽略。
- Outcome，ECrownUnitTaskOutcome；可空，默认枚举零值；Invalidate写入清理结果，HoldArrival固定Arrived，其它操作忽略；非法枚举报错。

BeginWait不会重置已有等待起点。ReleasePartner不会写另一单位任务；另一单位在自身刷新中检查互惠关系。ObserveTaskProgress写Context.TaskProgressObserved/TaskDistance及任务LastDistance/LastCheckedTurn，不视为实际移动。

其它维护操作执行前清除临时距离事实，后续距离条件必须重新观察。HoldArrival只在结果不是Arrived或结果回合不是当前己方回合时更新Outcome/OutcomeTurn；同回合重复调用不改这些值，也不改任务年龄、等待起点或真实进展。现有图仅在本回合新分配的Yield到达时保持，次回合则清理任务。
