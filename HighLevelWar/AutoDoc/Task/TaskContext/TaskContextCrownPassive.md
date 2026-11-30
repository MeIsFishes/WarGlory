# TaskContextCrownPassive

## 1. TaskContext声明

类名：TaskContextCrownPassive；全名：HighLevelWar.TaskContextCrownPassive。

## 2. 使用场景

承载一个单位的一项被动初始化，可一次性登记参数，也可持有持续监听；不序列化，技能身份及已登记单位来源参与保存。描述模式只生成来源声明。卸载清除订阅，事件回调结束即解除借用事件引用。

移动换模使用独立表现通道，输出只在同一次移动期间有效；晚挂载可同步当前操作。此输出不进入权威单位模型或Buff结算，结束或回收撤回。

## 3. 字段列表

- Unit，CrownUnitState，被动拥有者；条件可空，默认null，描述模式可空，实际授予时必填。
- Skill，CrownSkillCsvData，被动身份及参数；不可空，默认null。
- Root，TaskBase，受本作用域持有的监听根图；条件可空，一次性成功图、建立前及清理后为null，监听时持续Running。
- Describe，bool，是否只声明来源；可空，默认false，true不登记单位参数或订阅事件，false执行实际初始化。
- FillAddedLimits，bool，是否补新增生命与护盾上限差；可空，默认false，true仅补增加的上限差，false只重算与限制当前值，描述模式不写入。
- Source，CrownAttributeSource，被动属性来源输出；条件可空，默认null，一次性属性节点输出，其余被动可为空。
- CurrentEvent，TaskContextCrownBuff，本次借用的同步事件；条件可空，只有派发期间有效，其余时间null。
- Events，MessageHandler<CrownCombatEventKind>，本挂载的既有消息通道；不可空，初始无监听，回收时清空。
- MovementEvents，MessageHandler<CrownMovementPresentationEvent>，本挂载的移动表现通道；不可空，初始无监听；Started表示当前移动开始，Ended表示当前移动结束，回收清空。
- MovementModelOperation，long，本挂载持有的移动模型启用输出；可空，默认0表示不替换，正值仅对同身份移动有效，结束或回收归零。

数值预览对尚未挂载的监听使用临时描述 Context，借用当前受击事件并在查询后退订和回收。正式授予和存档恢复仍持有单位自己的监听。
