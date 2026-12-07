# CrownTechnologyApplyTwoSources

## 1. Task图集概览

入口图：CrownTechnologyApplyTwoSources

配置位于 Assets/Resources/Crown/Task/CrownTechnologyApplyTwoSources.json，绑定 TaskContextCrownTechnology。陷阵之志按两种单位定义分别登记永久属性来源。描述模式保留两项来源供验证。

## 2. 入口图与关联图

### 入口图：CrownTechnologyApplyTwoSources

- json 路径 `Assets/Resources/Crown/Task/CrownTechnologyApplyTwoSources.json`。
- 驱动类型为行为树。
- 节点摘要为 Root → TaskNodeSequence → 两个 TaskOnceCrownTechnology。
- 字段来源为 首个节点使用默认输入前缀，第二个节点使用 Dismounted 前缀。
- 运行输入由下列配置提供。UnitId、Changes、DismountedUnitId 与 DismountedChanges 来自科技 CSV。
- 同步结束，无关联图。
