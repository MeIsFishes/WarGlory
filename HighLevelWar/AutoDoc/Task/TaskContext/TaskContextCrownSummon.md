## 1. TaskContext声明

TaskContextCrownSummon；HighLevelWar.TaskContextCrownSummon。

## 2. 使用场景

承载一座已完成召唤物本次己方回合开始行动的输入和临时选定目标。每次运行同步完成，施工关系、到期时间和最后行动回合保存在单位状态中，不保留Context。

当前武器已由召唤定义的升级ID/攻击ID映射与继承集合确定。选择器分支只限定该攻击并选择目标，不在失败时切换武器。实例属性与观察面板仅暴露当前已选攻击。

## 3. 字段列表

当前EField为空，没有注册的图字段。

- State，CrownBattleState，当前战斗与唯一战斗随机源；不可空。
- Unit，CrownUnitState，本次行动的召唤物；不可空。
- AttackId，string，本组攻击档案；不可空。
- Target，CrownUnitState，临时选定目标；可空，无合法目标时为空且不攻击。
