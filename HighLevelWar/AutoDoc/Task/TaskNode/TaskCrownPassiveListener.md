# TaskCrownPassiveListener

## 1. 节点声明

类名：TaskCrownPassiveListener；全名：HighLevelWar.TaskCrownPassiveListener。

## 2. 节点功能

在单位被动作用域内监听主事件及可选的第二个战斗事件。节点保持 Running，任一事件触发时均同步执行同一效果图，使用本技能的类型化参数。单位卸载时解除事件订阅。

## 3. 字段列表

- Event，CrownCombatEventKind，监听事件；不可空，默认枚举首项，非法枚举拒绝。
- EffectTask，string，同步效果图键；不可空，默认null；图必须适配TaskContextCrownBuff并通过即时定义校验。
- AdditionalEvent，string，第二个战斗事件的枚举名称。可空，默认空，表示仅监听主事件。同名时只订阅一次，非法枚举拒绝。
