# 定向独立特效表现

## 1. Task图集概览

入口CrownAnimationAimedOverlayPresentation，配置Assets/Resources/Crown/Task/CrownAnimationAimedOverlayPresentation.json，使用TaskContextCrownAnimationEvent。复用TaskOnceCrownAnimationOverlay提交纯表现样式，不结算技能或创建独立时钟。

## 2. 入口图与关联图

Root调用Overlay；AnimationKey、Delay、PlaybackRate、Opacity、AimMode 读取 Overlay.* 字段，EffectOffsetX 和 EffectOffsetY 读取同名黑板键，默认 0。正式动画通过 PresentationTaskParameters 注入。

普通龙息使用AtCell；主动冰霜吐息使用独立的[CrownAnimationAreaOverlayPresentation](CrownAnimationAreaOverlayPresentation.md)，按固定喷口至捕获区域播放。定向入口支持AtCell、CardinalToCell及历史水平采样模式。命中与落空事件捕获AimOrigin/AimCell纯值，Board沿原表现时钟采样Effect层；地图Y向下转换为显示Y向上，嘴部X偏移随角色朝向镜像。结束随原表现解除资源引用。

约翰洗礼使用AimMode为None的固定偏移。动作资产的 LaunchOffset 定位在本级举锤帧的锤面，由已有角色镜像规则转换左右朝向。该模式沿原表现时钟执行，直接读取已配准的位置。
