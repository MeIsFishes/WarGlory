# TaskOnceCrownAnimationOverlay

## 1. 节点声明

TaskOnceCrownAnimationOverlay；HighLevelWar.TaskOnceCrownAnimationOverlay。

## 2. 节点功能

同步提交独立特效叠层，可配置动画、延迟、速度、透明度、末帧渐隐与从主体喷口至目标区域的布局；成功即结束，不持有UI或独立时钟。同次解析可分别提交主体层、互动方前景层和互动方底层，同一层重复提交报错，特效必须为不带表现Task的Impact动画，不能引用当前主体或递归叠层。末帧尾段只延长视觉持有，不倒放事件。

## 3. 字段列表

- AnimationKey，string，独立特效动画标识；不可空，默认null，无默认特效，缺失或不合法时报错。
- Delay，float，特效开始延迟；可空，默认0表示立即开始，必须非负有限，负值无效。
- PlaybackRate，float，特效播放速度；可空，默认1表示原速，必须正有限，零和负值无效；特效跨度按动画时长除以速度计算。
- Opacity，float，特效透明度乘数；可空，默认1，允许0到1的有限值，0完全透明，负值及大于1无效。
- AimMode，ECrownOverlayAimMode，叠层转向；可空，默认None保持原固定位置，AtCell朝捕获目标格，CardinalToCell按主轴量化；HorizontalSweepToCell保留旧水平时间反向采样，HorizontalToCell按目标水平侧或垂直时的主体朝向选择图片镜像，始终正向推进序列。
- FadeOutSeconds，float，原序列结束后保持最终视觉帧并线性降至透明的额外秒数；可空，默认0保持原结束与末帧淡出行为，必须非负有限；独立于PlaybackRate，非零时不提前淡出原序列末帧。
- Placement，ECrownOverlayPlacement，叠层布局；可空，默认ActorOrigin沿原主体偏移；ActorToCapturedArea以主体喷口为固定起点，朝已捕获的区域矩形展开，要求事件有有效AimArea；不在表现期间查询技能范围。原图GroundAnchor标识喷口，正式帧Offset用于喷口配准，Scale控制范围留边。InteractionOrigin 使用独立的 InteractionOverlay 输出，技能事件有不同于主体的互动方时，特效跟随该单位。InteractionBackdrop 把精灵序列对齐互动方脚底，绘制在 InteractionOrigin 下方，使用固定朝向。
- UniformScale，float，仅用于 InteractionBackdrop，可空，默认 1，必须是正有限数。保持精灵宽高比，以同一倍率缩放两个方向。
- EffectOffsetX，float，动画挂点上的横向微调，单位为地图像素；可空，默认0，必须有限，正向右、负向左，随主体Facing围绕正式镜像中心翻转；也可用于固定位置的叠层。
- EffectOffsetY，float，动画挂点上的纵向微调，单位为地图像素；可空，默认0，必须有限，正向上、负向下；固定和定向叠层均可使用，微调不随特效方向旋转。主体先选 FrameEffectOrigins 或 LaunchOffset，再叠加微调。互动方前景和底层分别使用自身原点和脚底。
