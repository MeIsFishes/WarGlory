## 1. TaskContext声明

TaskContextCrownUnitModel；HighLevelWar.TaskContextCrownUnitModel。

## 2. 使用场景

承载一次单位模型候选条件求值的只读输入。每条候选有独立注入黑板，条件不修改游戏状态，回收后不保留单位或军队引用。

## 3. 字段列表

当前EField为空，没有注册的图字段。

- Unit，CrownUnitState，当前单位；招募默认预览时可空，空时等级按1、已购升级为空。
- Army，CrownArmyState，所属军队的科技事实；可空，空时没有已完成科技。
- 黑板MinimumLevel/MaximumLevel，double，候选等级上下限。
- 黑板Technology，string，要求已完成的科技；空表示无要求。
- 黑板Upgrade/ExcludedUpgrade，string，以竖线分隔的全部必需升级/任一排除升级；空表示无要求。
- 黑板State，string，Completed要求完成召唤物，Constructing要求未完成召唤物，空不限制。
- 黑板Crown.Model.Level/HasTechnology/HasUpgrade，double，当前等级与综合匹配事实；条件图比较后得到成功或失败。
