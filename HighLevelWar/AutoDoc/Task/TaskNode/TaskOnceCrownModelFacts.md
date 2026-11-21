## 1. 节点声明

TaskOnceCrownModelFacts；HighLevelWar.TaskOnceCrownModelFacts。

## 2. 节点功能

读取当前模型候选要求的等级、科技、全部升级与排除升级及施工/完成状态，输出供通用比较节点使用的事实。RequiredStatusSkillId非空时还要求拥有对应skill-status限时属性Buff，结果并入HasUpgrade综合事实；空值保持原行为。RequiredAttributeSourceId 非空时要求单位持有该实例属性来源，结果同样并入 HasUpgrade。只查询，不修改单位；读取完成返回成功。

## 3. 字段列表

无自定义图字段。
