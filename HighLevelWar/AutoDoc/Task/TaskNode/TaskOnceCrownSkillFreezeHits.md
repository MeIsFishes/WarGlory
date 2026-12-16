# TaskOnceCrownSkillFreezeHits

## 1. 节点声明

TaskOnceCrownSkillFreezeHits；HighLevelWar.TaskOnceCrownSkillFreezeHits。

## 2. 节点功能

为本次技能实际命中的存活敌人附加标准冰冻；以施法者、攻击载荷及真实伤害投骰事件筛选并按目标去重，不对历史命中或同次回调的其他伤害附加状态。冰冻生命周期归通用Buff规则；当前效果已生效则成功，否则失败。

## 3. 字段列表

效果黑板 FreezeOwnTurns 为正整数，表示目标所属回合计数的增量，到期回合结束时解除。
