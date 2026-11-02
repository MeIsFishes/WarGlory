# CrownSkillTargets

## 1. Task图集概览

入口图：CrownSkillAreaTargets

入口配置为 `Assets/Resources/Crown/Task/CrownSkillAreaTargets.json`。绑定 TaskContextCrownSkill，供投石技能 TargetTask 从已经确定的区域格子无放回抽取，数量由 TargetBlackboard 提供；区域不足时取全部，空区域失败，成功后输出 TargetCells。不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownSkillAreaTargets

- json 路径：`Assets/Resources/Crown/Task/CrownSkillAreaTargets.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownSkill。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Select（HighLevelWar.TaskOnceCrownSkillTargets）。
- 字段来源摘要：Select.Count <- Blackboard.Count。
- Blackboard 来源摘要：Count 由当前阶段对应的 CSV 黑板注入；回调图由监听节点转发。
