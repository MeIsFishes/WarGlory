# TaskOnceCrownAnimationOverlay

## 1. 节点声明

TaskOnceCrownAnimationOverlay；HighLevelWar.TaskOnceCrownAnimationOverlay。

## 2. 节点功能

同步提交独立特效叠层，可配置动画、延迟、速度与透明度；成功即结束，不持有UI或独立时钟。同次解析只允许一次输出，特效必须为不带表现Task的Impact动画，不能引用当前主体或递归叠层。

## 3. 字段列表

- AnimationKey，string，独立特效动画标识；不可空，默认null，无默认特效，缺失或不合法时报错。
- Delay，float，特效开始延迟；可空，默认0表示立即开始，必须非负有限，负值无效。
- PlaybackRate，float，特效播放速度；可空，默认1表示原速，必须正有限，零和负值无效；特效跨度按动画时长除以速度计算。
- Opacity，float，特效透明度乘数；可空，默认1，允许0到1的有限值，0完全透明，负值及大于1无效。
- AimMode，ECrownOverlayAimMode，叠层转向；可空，默认None保持原固定位置，AtCell朝向本次捕获的技能目标格，CardinalToCell按主轴量化为上下左右；定向模式要求非零的稳定施放方向，右为零角。
- OriginOffsetX，float，特效原点横向地图像素偏移；可空，默认0，必须有限，正向右、负向左，随主体Facing围绕正式镜像中心翻转；定向模式中使用。
- OriginOffsetY，float，特效原点纵向地图像素偏移；可空，默认0，必须有限，正向上、负向下；定向模式中使用，原点偏移不随特效方向旋转。
