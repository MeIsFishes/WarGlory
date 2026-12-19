# 独立技能特效表现

## 1. Task图集概览

入口图：CrownAnimationOverlayPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationOverlayPresentation.json。绑定TaskContextCrownAnimationEvent，由正式动画PresentationTaskKey引用，提交与人物帧独立的特效样式。同步成功结束，不结算技能、不持有UI。当前动作如潮各级使用单张干净人物姿态与独立白光束序列。

## 2. 入口图与关联图

### 入口图：CrownAnimationOverlayPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationOverlayPresentation.json。
- 驱动类型：行为树。
- 图内职责：声明独立特效动画、延迟、速度和透明度。
- 节点摘要：Root（TaskBtRoot）调用Overlay（TaskOnceCrownAnimationOverlay）提交唯一叠层。
- 字段来源摘要：Overlay的AnimationKey、Delay、PlaybackRate、Opacity读取同名Overlay.*黑板字段。方向默认 None。EffectOffsetX 和 EffectOffsetY 读取同名黑板键，默认 0，叠加到所选帧挂点或 LaunchOffset 后统一镜像。
- Blackboard来源摘要：动画的 PresentationTaskParameters 提供默认参数。攻击行可用 AttackEffectBlackboard 指定叠层并按轴覆盖偏移。各级 ActionSurge 引用 Shared_Effects_WhiteColumn。
- 关联图：无。资源由原事件作用域准备，时长纳入原表现跨度；Board沿原时钟采样既有Effect层，结束解除图像引用。自疗及牧师治疗沿目标Impact路由，无重复的主体治疗叠层。

需要定向的龙息使用独立通用入口CrownAnimationAimedOverlayPresentation，详见对应图集文档。
