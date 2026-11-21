# CrownModelMatch

## 1. Task图集概览

入口图：CrownModelMatch

入口配置：`Assets/Resources/Crown/Task/CrownModelMatch.json`。绑定 `HighLevelWar.TaskContextCrownUnitModel`。逐行同步判断单位模型条件；成功行参与优先级选择，不修改战斗状态。 根流程同步结束，不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownModelMatch

- json 路径：`Assets/Resources/Crown/Task/CrownModelMatch.json`
- 驱动类型：行为树
- 图内职责：逐行同步判断单位模型条件；成功行参与优先级选择，不修改战斗状态。
- 节点摘要：
  - `Root`：`BbxCommon.TaskBtRoot`；Tasks -> Sequence。
  - `Sequence`：`BbxCommon.TaskNodeSequence`；Tasks -> ReadFacts, Pass。
  - `ReadFacts`：`HighLevelWar.TaskOnceCrownModelFacts`。
  - `Pass`：`BbxCommon.TaskOnceBlackboardNumber`。
  - `MinLevel`：`BbxCommon.TaskConditionCompare`。
  - `MaxLevel`：`BbxCommon.TaskConditionCompare`。
  - `Technology`：`BbxCommon.TaskConditionCompare`。
  - `Upgrade`：`BbxCommon.TaskConditionCompare`。
- 字段来源摘要：Pass.Key <- Value Crown.Model.Match；Pass.Operation <- Value Set；Pass.Value <- Value 1；Pass.Scale <- Value 1；MinLevel.LeftValue <- Blackboard Crown.Model.Level；MinLevel.CompareType <- Value GreaterOrEqual；MinLevel.RightValue <- Blackboard MinimumLevel；MaxLevel.LeftValue <- Blackboard Crown.Model.Level；MaxLevel.CompareType <- Value LessOrEqual；MaxLevel.RightValue <- Blackboard MaximumLevel；Technology.LeftValue <- Blackboard Crown.Model.HasTechnology；Technology.CompareType <- Value Equal；Technology.RightValue <- Value 1；Upgrade.LeftValue <- Blackboard Crown.Model.HasUpgrade；Upgrade.CompareType <- Value Equal；Upgrade.RightValue <- Value 1。
- Blackboard来源摘要：候选模型行 Blackboard 注入 MinimumLevel、MaximumLevel、Technology、Upgrade、ExcludedUpgrade、RequiredAttributeSourceId、State；ReadFacts 输出 Crown.Model.Level/HasTechnology/HasUpgrade。
- 可能打开的关联图：无。
