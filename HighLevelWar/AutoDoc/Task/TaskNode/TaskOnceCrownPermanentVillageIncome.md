# TaskOnceCrownPermanentVillageIncome

## 1. 节点声明

TaskOnceCrownPermanentVillageIncome；HighLevelWar.TaskOnceCrownPermanentVillageIncome。

## 2. 节点功能

登记玩家普通据点的持久粮金倍率和固定加成，未来取得的据点同样适用；相同来源替换而不叠加。仅允许 Complete 模式及有效玩家和来源，成功后由正常收益预测与结算消费，不直接发放库存；大本营不适用。非法运行输入、门槛或倍率失败。

## 3. 字段列表

- MinimumProsperity，int，最低繁荣门槛；可空，默认 0，合法范围 0 至 3；零表示全部合法繁荣，负数失败。
- FoodMultiplier，double，食物产出倍率；可空，默认 1，须有限且大于零，零或负数失败。
- GoldMultiplier，double，黄金产出倍率；可空，默认 1，须有限且大于零，零或负数失败。
- FoodBonus，int，倍率取整后的食物固定增量；可空，默认 0，须非负，零表示无固定增量，负数失败。
- GoldBonus，int，倍率取整后的黄金固定增量；可空，默认 0，须非负，零表示无固定增量，负数失败。
