# CrownSkillCancelChannel

## 1. Task图集概览

入口图：CrownSkillCancelChannel

入口配置：`Assets/Resources/Crown/Task/CrownSkillCancelChannel.json`。绑定 `HighLevelWar.TaskContextCrownSkill`。取消单位当前持续施工，保留已支付SP，移除未完成塔架。 根流程同步结束，不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownSkillCancelChannel

- json 路径：`Assets/Resources/Crown/Task/CrownSkillCancelChannel.json`
- 驱动类型：行为树
- 图内职责：取消单位当前持续施工，保留已支付SP，移除未完成塔架。
- 节点摘要：
  - `Root`：`BbxCommon.TaskBtRoot`；Tasks -> Cancel。
  - `Cancel`：`HighLevelWar.TaskOnceCrownSummon`。
- 字段来源摘要：Cancel.SummonId <- Value ；Cancel.Cancel <- Value True。
- Blackboard来源摘要：未读取 Blackboard；Cancel 为 Value true。
- 可能打开的关联图：无。
