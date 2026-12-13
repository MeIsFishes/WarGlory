# TaskOnceCrownSkillRemoveBuff

## 1. 节点声明

TaskOnceCrownSkillRemoveBuff；HighLevelWar.TaskOnceCrownSkillRemoveBuff。

## 2. 节点功能

移除施放者全部指定类型的Buff，同时撤销与这些效果关联的临时属性。实际移除才成功并标记技能生效，没有对应Buff时失败。技能有动画组时请求独立技能动作，不重新执行攻击或伤害。

## 3. 字段列表

- `Kind`，`CrownBuffKind`，要移除的效果类型；不可空，默认AttackBlocked。AttackBlocked表示装填禁用，ArmorShred表示护甲削弱记录，SpawnMovement与ConsumeSpawnMovement表示出生移动相关记录。本节点只删除Buff记录，不撤回关联属性来源；当前重装填图使用无独立属性来源的AttackBlocked。
