# 受击来源减伤节点

## 1. 节点声明
`HighLevelWar.TaskOnceCrownIncomingDamage`

## 2. 节点功能
攻击来源匹配任意指定标签时累计本次减伤，上限为百分之百；未匹配也成功返回。非法减伤比例失败。不读取或修改战局，不生成战斗事件。

## 3. 字段列表
- `SourceTags`，string，需匹配的ECrownAttackTag攻击来源标签，以竖线分隔；不可空，默认 null；空字符串或 None 不匹配任何攻击，未知标签报错。
- `Reduction`，int，减伤百分比；不可空，默认零；允许零至一百，零无变化，负值或超出上限失败。
