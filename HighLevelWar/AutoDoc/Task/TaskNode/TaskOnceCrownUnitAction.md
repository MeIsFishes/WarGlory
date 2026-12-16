# TaskOnceCrownUnitAction

## 1. 节点声明

TaskOnceCrownUnitAction；HighLevelWar.TaskOnceCrownUnitAction。

## 2. 节点功能

Plan 先按通用技能配置检查可生效的即时技能；有合法技能时输出 Skill 请求，不执行效果。其余逐攻击/治疗目标与行军意图运行评分图并抽选，再对合法落点评分。目标无可用站位时移除后重选；选定行军落点后仍比较可用攻击/治疗与等待。批次成员依据独立路点获得 B* 后续代价名次，集结到位时可获得当前位置软奖励；无反击及优势交换攻击获得配置机会因素。最终候选保存通过正式校验的 B* 行动路径，评分不能绕过移动、装填或攻击资格。无有效己方未行动单位时失败。

扩展树把技能和常规行动分开。Skill 在合法施法、调整施法位置或准备动作有收益时成功，失败会清空候选与选择。Combat 只规划攻击、治疗、行军和等待，沿用兵种评分和正式路径检查。

## 3. 字段列表

- Policy，ECrownUnitActionPolicy，不可空，默认 All。Plan 优先尝试通用技能再规划常规行动。Skill 只尝试技能决策，Combat 只规划常规行动。All、MoveOnly、HoldPosition 和 Engage 依次表示从现有候选筛选全部、移动等待、原地行动和有效攻击。筛选先比较任务优先级，再比较加入稳定轻量扰动的分数。Engage 排除撤退与避战编成。
