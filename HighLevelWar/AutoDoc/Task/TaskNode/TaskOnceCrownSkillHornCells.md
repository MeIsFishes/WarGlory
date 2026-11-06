## 1. 节点声明

TaskOnceCrownSkillHornCells；HighLevelWar.TaskOnceCrownSkillHornCells。

## 2. 节点功能

只读枚举施法者四侧紧邻的两格抓取区，以Cell模式从选格确定目标，计算完整足迹轴对称落点并检查通行、占位与可见性。返回Cells/HintCells/Problem，不消费随机数或改变战局。上下镜像保留X，左右保留Y；默认查询不要求当前选格合法。

## 3. 字段列表

无自定义可配置字段。输入沿TaskContextCrownSkill的State/Unit/Cell/CheckTargetCell，池回收沿原Context。
