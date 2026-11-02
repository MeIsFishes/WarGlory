# TaskOnceCrownGlobalIncome

## 1. 节点声明

TaskOnceCrownGlobalIncome；HighLevelWar.TaskOnceCrownGlobalIncome。

## 2. 节点功能

给本次玩家全局收入累计食物与黄金，不直接修改库存，正式结算与预览共用；增量为负时失败，整数溢出抛错。

## 3. 字段列表

- Food，int，食物增量；可空，默认0；零不增加，负数失败。
- Gold，int，黄金增量；可空，默认0；零不增加，负数失败。
