# TaskConditionCrownDevelopment

## 1. 节点声明
TaskConditionCrownDevelopment；HighLevelWar.TaskConditionCrownDevelopment。

## 2. 节点功能
查询本次发展计划和可见战略事实。成立成功，否则失败，不改目标或预算。Calm表示既无基地危机也无争夺焦点；Contested表示同一建筑附近有双方可见力量可介入；Threatened表示己方建筑的已知紧急危机，二者可以同时成立。

## 3. 字段列表
- Condition，ECrownDevelopmentCondition；不可空，默认Pending；Pending查询未完成目标，Calm/Contested/Threatened查询情势，StrongAdvantage查询已见敌方主城且已观察战力优势，BasicForceNeeded查询军力是否不足任一门槛，BasicForceReady查询全部军力门槛达到，WeightAtLeast查询有目标且权重达到阈值。
- Threshold，int；条件可空，默认0；StrongAdvantage为己敌战力倍率，非正值按最低倍率处理；WeightAtLeast和净收入模式为有符号下限，使用大于等于比较；HeadquartersTierAtLeast要求1至3，其他值报配置错误；其他模式忽略。
- MinimumUnits，int；条件可空，默认0；基础军力模式和StrongAdvantage的存活数量门槛；零与负值不产生额外人数要求。
- MinimumFrontline，int；条件可空，默认0；基础军力模式的近战前排门槛，其他模式忽略；零与负值不产生额外要求。
- MinimumRanged，int；条件可空，默认0；基础军力模式的远程门槛，其他模式忽略；零与负值不产生额外要求。

Condition追加NetFoodIncomeAtLeast/NetGoldIncomeAtLeast，比较当前总收入减活军及待产订单维护、再减科技收入预留；保留负数，必须在本次发展计划预算完成后使用。HeadquartersTierAtLeast读取当前已完成的主城等级，升级订单不提前解锁。

HasUnpaidCost 表示存在发展目标且食物或黄金的未付总成本大于零；已经付款的步骤不重复计入，但目标链后续未付款步骤仍计入。例如商人公会已付款、二本未付款时仍成立；整条链已付款后才不再因该目标储蓄。该条件忽略 Threshold。

NetIncomeMarginBelowPercent读取总收入与已观察活军、订单维护；任一资源有维护且（收入－维护）×100 ≤ 维护×Threshold时成立。Threshold是有符号上界百分比，包含边界；不减发展收入预留，无维护资源不触发。
