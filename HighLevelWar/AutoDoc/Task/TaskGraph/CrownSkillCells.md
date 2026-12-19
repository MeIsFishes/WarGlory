# CrownSkillCells

## 1. Task图集概览

入口图：CrownSkillCastCells、CrownSkillCrossCells

入口配置为 `Assets/Resources/Crown/Task/CrownSkillCastCells.json`。绑定 TaskContextCrownSkill，供全部技能的 CastCellTask 查询范围、目标模式、颜色与悬停方形区域；正常查询同步结束，不选择随机目标，不启动关联图。

受控召唤分支沿原Grid节点读取召唤兵占地，以几何中心判断射程并保留共享边保底；只有角接触不满足保底。输出有中心单元格时的中心格，否则输出左下格，HintCells还原整块占地。占地/通行/边界/可见性/单位/建筑仍完整筛选；不新增节点、字段或配置分支。

## 2. 入口图与关联图

### 入口图：CrownSkillCastCells

- json 路径：`Assets/Resources/Crown/Task/CrownSkillCastCells.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownSkill。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Grid（HighLevelWar.TaskOnceCrownSkillCells）。
- 字段来源摘要：Grid.TargetType <- Blackboard.TargetType；Grid.MinRange <- Blackboard.MinRange；Grid.Range <- Blackboard.Range；Grid.AreaRadius <- Blackboard.AreaRadius；Grid.GridColor <- Blackboard.GridColor。
- Blackboard 来源摘要：TargetType、MinRange、Range、AreaRadius、GridColor 由当前阶段对应的 CSV 黑板注入；回调图由监听节点转发。
- 两种乔治授勋从 CastEffectBlackboard 读取 TargetUnitId，从 CastCellBlackboard 读取 ExcludedTargetSourceId，使范围查询只列出对应的未受勋友军。
- Grid.OwnerOnly、Grid.WoundedOnly分别读取同名bool；缺省false，作为单位首目标过滤结果，不在范围图执行效果或抽样。

### 入口图：CrownSkillCrossCells

- json路径：`Assets/Resources/Crown/Task/CrownSkillCrossCells.json`。
- 驱动类型：行为树；绑定TaskContextCrownSkill。
- 图内职责：范围查询沿用现有施放距离，悬停区域按配置的几何形状裁切；不抽随机数。
- 节点摘要：TaskBtRoot_0（BbxCommon.TaskBtRoot）调用TaskOnceCrownSkillCells_1（HighLevelWar.TaskOnceCrownSkillCells）。
- 字段来源摘要：Shape、TargetType、MinRange、Range、AreaRadius、GridColor、OwnerOnly、WoundedOnly读取同名Blackboard。
- 输入由 CastCellBlackboard 和 CastEffectBlackboard 合并。药水和护盾的 Shape、AreaRadius 同时用于结算，连射和冰霜新星继续按技能配置执行目标图。

CrownSkillCsvData.csv 的 CastCellBlackboard 提供筛选条件。musa-dew 通过 RequireWoundedAllyInArea 和 CastEffectBlackboard 的 AreaRadius 过滤十字中心，musa-foresight 通过 RequireSpentOrder 限制受控单位。两者分别用 SpellRangeModifier 读取施法者的距离修正。
