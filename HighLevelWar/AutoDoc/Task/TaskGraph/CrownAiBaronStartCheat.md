# 男爵开局作弊

## 1. Task图集概览

入口图：AiBaronStartCheat

运行配置为 Assets/Resources/Crown/Task/AiBaronStartCheat.json，绑定 TaskContextCrownTechnology。由角色 CSV 开局入口登记本人骑士黄金费用的永久减量，现有及后续单位属性和生产资格共用该投影；即时成功结束，不完成科技。

## 2. 入口图与关联图

### 入口图：AiBaronStartCheat

- json 路径：Assets/Resources/Crown/Task/AiBaronStartCheat.json。
- 驱动类型：行为树。
- 图内职责：复用永久属性来源精确筛选骑士并修改黄金费用。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownTechnology）。
- 字段来源摘要：InputPrefix ← Value.空字符串。
- Blackboard来源摘要：CrownAiRoleCsvData.csv 的 empire-baron 行 CheatBlackboard 注入 UnitId 与 Changes；State/Player/SourceId/Complete 由开局宿主提供。
- 可能打开的关联图：无。
