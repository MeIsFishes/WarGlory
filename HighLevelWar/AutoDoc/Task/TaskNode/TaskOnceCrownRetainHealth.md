# TaskOnceCrownRetainHealth

## 1. 节点声明

HighLevelWar.TaskOnceCrownRetainHealth，继承 TaskOnceBase。

## 2. 节点功能

目标即将受到致死净损失时，按监听技能的就绪回合限制损失并消费实例冷却。

## 3. 字段列表

MinimumHp（int）和 RecoveryTurns（int），从技能黑板读取。生命下限为正数，冷却非负。预测使用技能状态副本。
