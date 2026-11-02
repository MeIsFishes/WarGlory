# CrownVillageIncome

## 1. Task图集概览

入口图：CrownVillageIncome

运行配置Assets/Resources/Crown/Task/CrownVillageIncome.json，绑定TaskContextCrownVillageIncome。按繁荣门槛累计单村庄两种资源倍率，旧图固定加成为零；调用方统一取整后加入各图累计的固定加成。 同步成功返回结果，非法输入失败或抛错。配置源为同名.task.setting，经官方转换生成json/editor.json。

## 2. 入口图与关联图

### 入口图：CrownVillageIncome

- json路径：Assets/Resources/Crown/Task/CrownVillageIncome.json。
- 驱动类型：行为树。
- 图内职责：按繁荣门槛累计单村庄两种资源倍率，旧图固定加成为零；调用方统一取整后加入各图累计的固定加成。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownVillageIncome）。
- 字段来源摘要：MinimumProsperity ← Blackboard.MinimumProsperity；FoodMultiplier ← Blackboard.FoodMultiplier；GoldMultiplier ← Blackboard.GoldMultiplier。
- Blackboard来源摘要：已完成科技VillageIncome响应的TaskBlackboard；不匹配的科技不调用此图。
- 可能打开的关联图：无。
