# TaskOnceCrownSkillTargets

## 1. 节点声明

TaskOnceCrownSkillTargets；HighLevelWar.TaskOnceCrownSkillTargets。

## 2. 节点功能

随机模式在悬停区域无放回抽格；姿态声明模式按指定偏移、动作组、帧与保持时间追加一个值规格；构建模式同步执行有限声明图并校验正式姿态、恢复及表现跨度。姿态攻击结算时跳过空格、友军、死亡、不可见及重复占格目标，无效项不占用时间；不在即时结算中跨帧等待。

## 3. 字段列表

- Count，int，随机模式最多抽格数；条件可空，默认1，随机模式必须为正，其他模式忽略。
- SequenceTask，string，有限姿态声明图；条件可空，默认null表示不构建，构建模式不可空；不能与AppendPose同时配置，也不允许递归构建。
- AppendPose，bool，追加姿态声明；可空，默认false，true仅允许在声明图中追加一个值规格，false且SequenceTask为空时为随机模式。
- OffsetX，int，相对显示面朝右时的横向格偏移；可空，默认0；正向右、负向左，显示朝左时X镜像，零为同列。
- OffsetY，int，纵向格偏移；可空，默认0；正向上、负向下，零为同排，不随显示朝向翻转。
- AnimationGroup，string，姿态动作请求组；条件可空，声明模式不可空，默认null；必须能解析到正式SkillAction姿态库。
- Frame，int，正式姿态库中的帧索引；可空，默认0，必须非负且小于该库帧数，负数或越界无效。
- Seconds，float，有效姿态保持时间；条件可空，声明模式不可空，默认0无效，必须正有限，且覆盖其表现样式跨度；跳过的格不占时间。
- RecoveryGroup，string，最后一次有效姿态后的恢复来源组；条件可空，构建模式不可空，默认null。
- RecoveryTask，string，恢复段纯表现图；条件可空，构建模式不可空，默认null；必须同步成功，不持有额外时钟。
- RecoveryParameters，string，恢复图的类型化参数；可空，默认null表示不注入参数，格式必须有效，图所需值仍须齐全。
- RecoverySeconds，float，恢复段保持时间；条件可空，构建模式不可空，默认0无效，必须正有限，且覆盖恢复样式跨度。
