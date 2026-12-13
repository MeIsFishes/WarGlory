# TaskOnceCrownFactionCells

## 1. 节点声明

TaskOnceCrownFactionCells，HighLevelWar.TaskOnceCrownFactionCells。

## 2. 节点功能

无需施法单位即可查询全局技能的目标。单位模式返回存活单位的完整界内占地，地格模式仅检查当前指向格。无候选格仍可成功，未知模式失败。查询不修改战局或抽取随机数。

## 3. 字段列表

- TargetType，ECrownSkillTarget，不可空，默认 Instant。Instant 直接施放，Enemy 选择敌军，Friendly 选择同队单位，Cell 选择地图内地格。
