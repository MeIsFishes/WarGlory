# TaskOnceCrownAnimationEcho

## 1. 节点声明

TaskOnceCrownAnimationEcho；HighLevelWar.TaskOnceCrownAnimationEcho。

## 2. 节点功能

同步提交当前动画主体的虚影样式，独立控制比例、透明度和时间；起始比例小于末端时向外扩大，反之向内收拢，相等时大小不变。成功即完成，不持有UI或持续Task。每次样式解析只能提交一次虚影，重复提交或启用时参数无效会报错。

## 3. 字段列表

- Enabled，bool，是否显示虚影；可空，默认false，true按配置显示，false关闭且不补默认效果。
- FromScale，float，起始比例，相对当前已配准和镜像的主体；条件可空，启用时不可空，默认0无效，必须正有限。
- ToScale，float，末端比例；条件可空，启用时不可空，默认0无效，必须正有限。
- FromAlpha，float，起始透明度乘数；可空，默认0表示不可见，允许0到1的有限值。
- ToAlpha，float，末端透明度乘数；可空，默认0表示消失，允许0到1的有限值；大于起始为淡入，小于起始为淡出。
- Delay，float，相对动画开始的延迟；可空，默认0立即开始，必须非负有限。
- Duration，float，显示时长；条件可空，启用时不可空，默认0无效，必须正有限，延迟与时长之和也须有限；到时移除显示引用。
- Ease，ECrownAnimationEase，比例插值缓动；可空，默认Linear；Linear线性、InCubic三次加速、OutCubic三次减速、InOutCubic先加后减、SmoothStep平滑过渡。
- AlphaEase，ECrownAnimationEase，透明度插值缓动；可空，默认Linear，枚举语义同Ease，与比例缓动独立。
