## 1. 节点声明

TaskOnceCrownSummonTarget；HighLevelWar.TaskOnceCrownSummonTarget。

## 2. 节点功能

从召唤物当前可见、敌对、合法攻击范围的候选中等概率选择一个目标，使用战斗随机源。没有候选时目标为空并成功；攻击定义缺失返回失败。

## 3. 字段列表

- `ExpectedAttackId`，`string`，适用的当前攻击ID；可空，默认null或空字符串不限制。非空时精确匹配本次攻击，不匹配清空目标并失败，不消耗随机数，也不切换武器；匹配后沿原逻辑选择目标，无目标仍成功。
