# TaskOnceCrownVillageIncome

## 1. 节点声明

TaskOnceCrownVillageIncome；HighLevelWar.TaskOnceCrownVillageIncome。

## 2. 节点功能

达到繁荣门槛时累计本次普通村庄粮金倍率与固定加成；不直接取整或发放库存，调用方完成所有修正后各资源只取整一次。未达门槛成功且不改变结果；非法门槛、非有限或非正倍率、缺少普通村庄时失败。

固定加成在所有倍率统一取整后加入；节点不直接改变玩家库存。

## 3. 字段列表

- MinimumProsperity，int，最低繁荣；不可空，默认0，合法范围0至3；零表示所有合法繁荣均可生效，负数失败。
- FoodMultiplier，double，食物倍率；不可空，默认0；必须有限且大于0，零或负数失败。
- GoldMultiplier，double，黄金倍率；不可空，默认0；必须有限且大于0，零或负数失败。

- FoodBonus，int，食物固定加成；可空，默认0；零表示无加成，允许非负值，负数失败。
- GoldBonus，int，黄金固定加成；可空，默认0；零表示无加成，允许非负值，负数失败。
