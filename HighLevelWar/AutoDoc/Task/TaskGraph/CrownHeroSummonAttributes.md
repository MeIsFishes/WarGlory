# CrownHeroSummonAttributes

## 1. Task图集概览

入口图：CrownHeroSummonAttributes

入口配置：`Assets/Resources/Crown/Task/CrownHeroSummonAttributes.json`。绑定 `HighLevelWar.TaskContextCrownTechnology`。读取升级行带 Summon 前缀的属性输入，产出供所属召唤物继承的独立属性源。 根流程同步结束，不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownHeroSummonAttributes

- json 路径：`Assets/Resources/Crown/Task/CrownHeroSummonAttributes.json`
- 驱动类型：行为树
- 图内职责：读取升级行带 Summon 前缀的属性输入，产出供所属召唤物继承的独立属性源。
- 节点摘要：
  - `Root`：`BbxCommon.TaskBtRoot`；Tasks -> Describe。
  - `Describe`：`HighLevelWar.TaskOnceCrownTechnology`。
- 字段来源摘要：Describe.InputPrefix <- Value Summon。
- Blackboard来源摘要：升级行 Blackboard 注入 SummonChanges；InputPrefix 为 Value Summon，只读取该前缀，不回退个人 Changes。
- 可能打开的关联图：无。
