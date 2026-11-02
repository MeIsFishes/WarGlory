# CrownGlobalIncome

## 1. Task图集概览

入口图：CrownGlobalIncome

运行配置Assets/Resources/Crown/Task/CrownGlobalIncome.json，绑定TaskContextCrownGlobalIncome。累计每位玩家本次全局收入，不按村庄数量重复。 同步成功返回结果，非法输入失败或抛错。配置源为同名.task.setting，经官方转换生成json/editor.json。

## 2. 入口图与关联图

### 入口图：CrownGlobalIncome

- json路径：Assets/Resources/Crown/Task/CrownGlobalIncome.json。
- 驱动类型：行为树。
- 图内职责：累计每位玩家本次全局收入，不按村庄数量重复。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownGlobalIncome）。
- 字段来源摘要：Food ← Blackboard.Food；Gold ← Blackboard.Gold。
- Blackboard来源摘要：科技配置TaskBlackboard有类型参数；同一图可由其他提供相同Context及黑板的调用处复用。
- 可能打开的关联图：无。
