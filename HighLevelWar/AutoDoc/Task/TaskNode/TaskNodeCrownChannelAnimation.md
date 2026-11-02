## 1. 节点声明

TaskNodeCrownChannelAnimation；HighLevelWar.TaskNodeCrownChannelAnimation。

## 2. 节点功能

持续施法期间从举起姿态开始，按可配置间隔轮换两张正式姿态；较大时间步保留循环相位，零时间步保持当前姿态。施法状态消失或单位死亡时成功结束，不产生声音、投射物或特效。

## 3. 字段列表

- `FrameInterval`，`float`，每张姿态的停留时间，单位秒；不可空，默认0；必须为有限正数，零、负数、NaN和无穷值均拒绝。
