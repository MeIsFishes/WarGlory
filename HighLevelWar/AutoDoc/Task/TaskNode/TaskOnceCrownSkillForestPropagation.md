# TaskOnceCrownSkillForestPropagation

## 1. 节点声明

TaskOnceCrownSkillForestPropagation；HighLevelWar.TaskOnceCrownSkillForestPropagation。

## 2. 节点功能

使用 TaskContextCrownSkill，以八邻接遍历连续树林并记录最短传播深度。查询模式保留可施放的树林和可见传播格，解析模式重算后对每个最多命中一次。

## 3. 字段列表

| 字段 | 类型 | 作用 |
| --- | --- | --- |
| Resolve | bool | 默认 false 为只读查询。开启则提交伤害并设置 Resolved。 |

Spread 来自阶段黑板。解析还读取 AttackId 和 SpreadRetention。
