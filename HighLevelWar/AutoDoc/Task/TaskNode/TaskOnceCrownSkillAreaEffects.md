# TaskOnceCrownSkillAreaEffects

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSkillAreaEffects`

## 2. 节点功能

按施法中心或移动落点的曼哈顿距离查询单位，可提交伤害、治疗、疲劳和限时属性。每个单位只提交一次。施法格可作为药瓶落点。

## 3. 字段列表

无图字段。黑板读取 `UseRelocationCell`、`Radius`、`Damage`、`HealingMin`、`HealingMax`、`Fatigue`、`BypassFatigueImmunity`、`DurationOwnTurns`，限时属性字段复用 `CrownTaskInputs.Source`。

使用施法格时，可选字符串 Delivery 选择投掷表现。HealPotion、PowerPotion 和 FatiguePotion 分别对应治疗、力量和疲劳药水。省略时保留原技能动作，空格不影响落点。
