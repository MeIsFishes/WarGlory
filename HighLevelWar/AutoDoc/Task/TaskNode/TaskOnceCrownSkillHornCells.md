## 1. 节点声明

TaskOnceCrownSkillHornCells；HighLevelWar.TaskOnceCrownSkillHornCells。

## 2. 节点功能

只读枚举施法者四侧的抓取格。选格确定方向，收集同侧所有可抛单位并按单位去重，核验各自完整占地的轴对称落点、通行、占位与可见性。返回 Cells、全部落点 HintCells 和批次失败原因。

## 3. 字段列表

无自定义可配置字段。输入沿TaskContextCrownSkill的State/Unit/Cell/CheckTargetCell，池回收沿原Context。
