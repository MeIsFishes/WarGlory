## 1. TaskContext声明

TaskContextCrownChannelAnimation；HighLevelWar.TaskContextCrownChannelAnimation。

## 2. 使用场景

承载一个单位的一次持续施法姿态循环。单位与准备后的动画为借用引用，当前姿态是表现输出，不改战斗结果；快照切换可重绑同一单位身份，循环相位保持。回收时清空借用引用与姿态输出。

## 3. 字段列表

- `Unit`，`CrownUnitState`，本次持续施法的单位；不可空，默认null；进入时须处于持续施法状态，死亡或该状态消失表示结束。
- `Animation`，`FrameAnimationRuntime`，当前模型已经准备的双姿态；不可空，默认null；必须恰好含两张帧。
- `Frame`，`int`，当前显示姿态索引；不可空，默认-1表示尚未提交；运行时0为举起、1为落下，退出与回收恢复-1。
