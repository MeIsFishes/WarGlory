## 1. 节点声明

TaskOnceCrownDispatchFronts；HighLevelWar.TaskOnceCrownDispatchFronts。

## 2. 节点功能

编成后、下令前，依战略点优先级，为每点分配实际地形距离最近的合格未分配小队。以队伍中心附近的存活成员代表距离，读取其移动类别和体型；同距按模板ID和队号稳定选择。资格由独立子图判断，只写上下文映射，不提交命令、不读取隐藏敌军。空候选成功；缺前置、重复派遣或已下令失败。异常清空部分分配并恢复作用域，临时容器回池。

## 3. 字段列表

- MaximumObjectives，int；默认0，不可负；与ActiveFrontCount取较小值，0不派遣。
- SquadsPerObjective，int；默认0，不可负；每点最多派遣数量，0不派遣，同一队本次只分配一次。
- IncludeReplenishing，bool；默认false；false要求Active且不补员，true允许其他有成员阶段，仍须通过资格图。
- CandidateTaskKey，string；必填，默认null；以StrategySquad为候选作用域的同步资格图，成功才参选；空键报错。
