# 技能主体与互动方双叠层

## 1. Task图集概览

入口图：CrownAnimationPairedOverlayPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationPairedOverlayPresentation.json。绑定 TaskContextCrownAnimationEvent。CrownAnimation_Werewolf_Blacksmith_FineWeapons.asset 通过 PresentationTaskKey 引用本图。图同步返回主体特效、互动方前景和底层的特效样式，不持有单位或界面，不改变战斗结算。

## 2. 入口图与关联图

### 入口图：CrownAnimationPairedOverlayPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationPairedOverlayPresentation.json。
- 驱动类型：行为树。
- 图内职责：按技能事件捕获的 Actor 和 Interaction 分配独立特效。互动方需存在且与主体不同才能绘制互动方的两层。
- 节点摘要：Root（TaskBtRoot）进入 Sequence（TaskNodeSequence），依次执行 Actor、Target、Backdrop（TaskOnceCrownAnimationOverlay）。分别写入 PresentationStyle 的 Overlay、InteractionOverlay 与 InteractionBackdrop。
- 字段来源摘要：Placement 分别取固定值 ActorOrigin、InteractionOrigin 和 InteractionBackdrop。三节点的 AnimationKey、Delay、PlaybackRate、Opacity、FadeOutSeconds 分别绑定 Overlay.*、TargetOverlay.* 和 TargetBackdrop.*。主体微调读取 EffectOffsetX 和 EffectOffsetY，另两层的同名字段分别使用 TargetOverlay 和 TargetBackdrop 前缀，默认均为 0。底层同时读取 TargetBackdrop.UniformScale。
- Blackboard来源摘要：正式动画的 PresentationTaskParameters 注入参数。精良武器的 Forge_AnvilSparks 在 0.40 秒出现在砧面，动作的 LaunchOffset 为 (21.4, 5)。Forge_HammerMark 在 0.10 秒出现，偏移为 (0, 30)，播放 0.64 秒后渐隐 0.30 秒。Forge_WhiteColumn 从 0.40 秒起按 1.5625 倍速播放十帧，透明度 0.86，等比例缩放 2 倍。三层共用主体时钟，单独记录各自帧事件。
- 关联图：本图未调用子图。火花和金锤两项 Impact 的 ImpactShaderTask 分别使用 CrownShaderFromConfig。金锤的 _Lift、_Angles、_StrikeTime 配置抬升、转角和落锤时刻，_Spread、_EmberTime 配置火花范围与时长。光柱第一帧和主体第二帧分别调用 CrownAnimationSound，从帧参数读取 Audio.Key 和 Audio.Volume。
