# CrownAgricultureIncome

## 1. Task图集概览

入口图：CrownAgricultureIncome

运行配置为 `Assets/Resources/Crown/Task/CrownAgricultureIncome.json`，绑定 `HighLevelWar.TaskContextCrownVillageIncome`。农业行会在普通村庄达到繁荣门槛时累计食物固定加成，倍率和固定加成由调用方汇总，取整倍率结果后加入固定加成。预览与正式收入使用相同计算；图内不发放资源。配置源为同名 `.task.setting`，经项目转换脚本生成运行和编辑器文件。

## 2. 入口图与关联图

### 入口图：CrownAgricultureIncome

- json 路径：`Assets/Resources/Crown/Task/CrownAgricultureIncome.json`。
- 驱动类型：行为树。
- 图内职责：按繁荣门槛累计本次普通村庄的粮金倍率与固定加成。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownVillageIncome）。
- 字段来源摘要：MinimumProsperity、FoodMultiplier、GoldMultiplier、FoodBonus、GoldBonus分别读取同名Blackboard键。
- Blackboard来源摘要：`CrownTechnologyCsvData.csv` 的 `republic-agriculture-guild` 行通过 `TaskBlackboard` 注入；`ResponseTargets=VillageIncome`，`TaskKeys=CrownAgricultureIncome`。
- 可能打开的关联图：无。
