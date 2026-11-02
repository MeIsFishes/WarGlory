# TaskContextCrownGlobalIncome

## 1. TaskContext声明

TaskContextCrownGlobalIncome；HighLevelWar.TaskContextCrownGlobalIncome。

## 2. 使用场景

承载单个玩家本次全局收入修正，独立于村庄产出；预览与实际产出具有相同计算语义。

## 3. 字段列表

- Player，int，所属玩家；不可空，默认0，使用有效玩家下标。
- Food，int，累计食物增量；可空，默认0，零为无增量。
- Gold，int，累计黄金增量；可空，默认0，零为无增量。
- IsPreview，bool，预览标识；可空，默认false；true预览，false正式结算，均不直接发放库存。
