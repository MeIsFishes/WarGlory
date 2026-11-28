# TaskOnceCrownSkillForestPropagation

## 1. 节点声明

TaskOnceCrownSkillForestPropagation；HighLevelWar.TaskOnceCrownSkillForestPropagation。

## 2. 节点功能

使用 TaskContextCrownSkill，以八邻接遍历连续树林并记录最短传播深度。查询模式保留可施放的树林和可见传播格，解析模式重算后对每个最多命中一次。

## 3. 字段列表

| 字段 | 类型 | 作用 |
| --- | --- | --- |
| Resolve | bool | 默认 false 为只读查询。开启则提交伤害并设置 Resolved。 |
| HitType | CrownHitType | 命中时的受击表现。可空，默认 `Inherit`，沿用攻击载荷。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。 |

Spread 来自阶段黑板。解析还读取 AttackId 和 SpreadRetention。
