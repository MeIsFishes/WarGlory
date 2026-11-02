# TaskCrownPassiveListener

## 1. 节点声明

类名：TaskCrownPassiveListener；全名：HighLevelWar.TaskCrownPassiveListener。

## 2. 节点功能

在单位被动作用域内监听指定战斗事件并保持Running；触发时以独立Buff Context同步执行效果图，使用本技能的类型化黑板。单位卸载时退订，不把借用的死亡记录或事件上下文跨回调保存，不加入按帧队列。

## 3. 字段列表

- Event，CrownCombatEventKind，监听事件；不可空，默认枚举首项，非法枚举拒绝。
- EffectTask，string，同步效果图键；不可空，默认null；图必须适配TaskContextCrownBuff并通过即时定义校验。
