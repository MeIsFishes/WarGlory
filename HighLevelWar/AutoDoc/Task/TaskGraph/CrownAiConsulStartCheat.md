# 执政官开局作弊

## 1. Task图集概览

入口图：AiConsulStartCheat

运行配置为 Assets/Resources/Crown/Task/AiConsulStartCheat.json，绑定 TaskContextCrownTechnology。由角色 CSV 开局入口为本人登记普通据点黄金产出加成，正常收入管线持续消费；即时成功结束，不建立监听或后续帧任务。

## 2. 入口图与关联图

### 入口图：AiConsulStartCheat

- json 路径：Assets/Resources/Crown/Task/AiConsulStartCheat.json。
- 驱动类型：行为树。
- 图内职责：登记稳定来源的普通据点持久收益修正。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownPermanentVillageIncome）。
- 字段来源摘要：MinimumProsperity、FoodMultiplier、FoodBonus、GoldBonus 为 Value；GoldMultiplier ← Blackboard.GoldMultiplier。
- Blackboard来源摘要：CrownAiRoleCsvData.csv 的 republic-consul 行 CheatBlackboard 注入黄金倍率；State/Player/SourceId/Complete 由开局宿主提供。
- 可能打开的关联图：无。
