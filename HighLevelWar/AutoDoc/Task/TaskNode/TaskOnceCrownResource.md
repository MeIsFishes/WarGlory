# TaskOnceCrownResource

## 1. 节点声明

TaskOnceCrownResource；HighLevelWar.TaskOnceCrownResource。

## 2. 节点功能

Plan执行角色发展图；ResetPlan收集己方维护与可见情势，目标和权重由图中独立节点选择。FinalizeBudget按最终权重与未付款总成本计算库存预留，并按扣除存活部队及待产订单维护后的净收入计算收入预留。以上操作不扣款。

Research只尝试图选定目标的下一研究步骤，检查建设位、资金、维护及完成安全；升级步骤由独立Upgrade节点尝试。Save在下一步骤合法、当前预算不足且缺口资源有正净收入时成功，标记本次不投资；失败让选择器继续。部分资源预留由预算快照承担，Save不替代该机制。目标身份与等待回合持久保存，节点不自行更换目标顺序。

## 3. 字段列表

- Operation，ECrownResourceOperation；不可空，默认Invalid并失败；Research尝试研发，Save尝试储蓄，Plan执行当前角色发展图，ResetPlan重建本次事实且不清持久目标年龄，FinalizeBudget计算预留且在没有目标时释放预留。
