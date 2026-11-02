# TaskContextCrownVillageIncome

## 1. TaskContext声明

TaskContextCrownVillageIncome；HighLevelWar.TaskContextCrownVillageIncome。

## 2. 使用场景

承载一座已拥有村庄本次产出或收益预览；粮食和金币共用一次计算，两个结果均已含繁荣加成。引用为借用，只读输入不转移所有权。

## 3. 字段列表

- State，CrownBattleState，战局；不可空，默认null。
- Building，CrownBuildingDefinition，本次普通村庄；不可空，默认null，大本营不适用。
- Player，int，村庄收入所属玩家；不可空，默认0，必须为有效玩家下标。
- Prosperity，int，本次结算或已知繁荣；不可空，默认0，范围0—3。
- Food，int，已含繁荣加成的本次食物收入及可写结果；不可空，默认0，不允许负数。
- Gold，int，已含繁荣加成的本次黄金收入及可写结果；不可空，默认0，不允许负数。
- FoodMultiplier，decimal，累计食物倍率；可空，默认1，不修正时保持1。
- GoldMultiplier，decimal，累计黄金倍率；可空，默认1，不修正时保持1。
- IsPreview，bool，是否收益预览；可空，默认false。true为预览，false为正式产出；两种模式计算相同且均不发放资源。

- FoodBonus，int，本次累计食物固定加成；可空，默认0，倍率结算后加入结果。
- GoldBonus，int，本次累计黄金固定加成；可空，默认0，倍率结算后加入结果。
