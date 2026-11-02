# TaskOnceCrownAnimationMotion

## 1. 节点声明

TaskOnceCrownAnimationMotion；HighLevelWar.TaskOnceCrownAnimationMotion。

## 2. 节点功能

同步提交当前动画主体的视觉位移样式，支持前进、后退、朝向/远离互动方及固定轴方向；成功即完成，不等待或改变棋盘位置。每次样式解析只能提交一次位移；重复提交或启用时参数无效会报错。

## 3. 字段列表

- Enabled，bool，是否应用位移；可空，默认false，true启用，false不产生位移且忽略其余参数。
- Direction，ECrownAnimationDirection，位移方向；条件可空，启用时不可空，默认Facing；Facing沿主体朝向，OppositeFacing相反，TowardInteraction朝互动方，AwayFromInteraction远离互动方，Right/Left/Up/Down沿地图显示固定轴。互动方向需要双方；同位置时方向为零，不随机回退。
- FromDistance，float，起始距离，单位格；条件可空，启用时不可空，默认0；有限值，零为基础位置，负数沿反方向。
- ToDistance，float，末端距离，单位格；条件可空，启用时不可空，默认0；有限值，零可回位，负数沿反方向。
- Delay，float，相对动画开始的延迟；可空，默认0表示立即开始，必须非负有限。
- Duration，float，位移插值时长；条件可空，启用时不可空，默认0无效，必须正有限，延迟与时长之和也须有限。
- Ease，ECrownAnimationEase，位移缓动；可空，默认Linear；Linear线性，InCubic三次加速，OutCubic三次减速，InOutCubic先加速后减速，SmoothStep平滑过渡。
- HoldEnd，bool，时长结束后是否保持末端；可空，默认false，true保持至当前事件结束，false恢复基础位置；两者均在事件结束时清理。
