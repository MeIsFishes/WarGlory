# CrownSkillCells

## 1. Task图集概览

入口图：CrownSkillCastCells

入口配置为 `Assets/Resources/Crown/Task/CrownSkillCastCells.json`。绑定 TaskContextCrownSkill，供全部技能的 CastCellTask 查询范围、目标模式、颜色与悬停方形区域；正常查询同步结束，不选择随机目标，不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownSkillCastCells

- json 路径：`Assets/Resources/Crown/Task/CrownSkillCastCells.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownSkill。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Grid（HighLevelWar.TaskOnceCrownSkillCells）。
- 字段来源摘要：Grid.TargetType <- Blackboard.TargetType；Grid.MinRange <- Blackboard.MinRange；Grid.Range <- Blackboard.Range；Grid.AreaRadius <- Blackboard.AreaRadius；Grid.GridColor <- Blackboard.GridColor。
- Blackboard 来源摘要：TargetType、MinRange、Range、AreaRadius、GridColor 由当前阶段对应的 CSV 黑板注入；回调图由监听节点转发。
- Grid.OwnerOnly、Grid.WoundedOnly分别读取同名bool；缺省false，作为单位首目标过滤结果，不在范围图执行效果或抽样。
