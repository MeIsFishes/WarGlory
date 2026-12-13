# TaskOnceCrownFactionModelState

## 1. 节点声明

`HighLevelWar.TaskOnceCrownFactionModelState`

## 2. 节点功能

在阵营能力上下文设置玩家级模型条件，刷新单位模型和属性，切换最大生命时保留已损生命。

## 3. 字段列表

`StateKey` 为模型条件状态名。可空，默认空值，清除本技能的形态。设置非空形态要求技能有持续期，多个来源取最近施放且未清除的形态。
