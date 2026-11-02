# TaskOnceCrownSkillRestore

## 1. 节点声明

TaskOnceCrownSkillRestore；HighLevelWar.TaskOnceCrownSkillRestore。

## 2. 节点功能

恢复自身生命或完整移动及一次攻击机会；没有实际收益时失败，不标记Resolved。

## 3. 字段列表

无自定义图字段。参数语义：RestoreAction=true恢复已消耗行动，false恢复生命；Minimum/Maximum为非负闭区间，Maximum不得小于Minimum；HealingAttackId可空，指定治疗表现。
