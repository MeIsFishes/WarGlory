# 延迟区域炸裂表现

## 1. Task图集概览

入口图：CrownDelayedAreaBurst。

配置路径：Assets/Resources/Crown/Task/CrownDelayedAreaBurst.json。绑定TaskContextCrownAnimationEvent，根据区域事件捕获的等级同步提交独立爆开动画和末帧渐隐参数，不执行战斗结算。每个等级使用独立十二帧Impact资产，无关联图。

## 2. 入口图与关联图

### 入口图：CrownDelayedAreaBurst

- json路径：Assets/Resources/Crown/Task/CrownDelayedAreaBurst.json。
- 驱动类型：行为树。
- 图内职责：声明捕获等级的独立爆开动画及尾段渐隐。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→PlayBurst（HighLevelWar.TaskOnceCrownAnimationOverlay）。
- 字段来源摘要：PlayBurst.AnimationKey读取Blackboard.Burst.AnimationKey；Delay、PlaybackRate、Opacity及FadeOutSeconds为图内固定配置，方向采用默认None。
- Blackboard来源摘要：Burst.AnimationKey来自区域快照AreaStages第六项BurstAnimationKey；入口Task key来自EffectBlackboard.AreaBurstTask。没有额外黑板输出。
- 关联图：无。Impact资产无PresentationTask；图提交完整序列及FadeOutSeconds，图不等待、不持有UI，Context同步解析后回池。调用方在既有回合事件中先预留镜头移动时间，再沿爆炸本地时钟单次播放十二帧，VisualTime保持末帧、OpacityAt采样尾部渐隐；战场传入区域快照时按实际影响范围计算模型扩张与连续渐隐，独立叠层仍读取EffectSize。整组结果事件在爆炸中段应用，结束后再处理下一颗球；这些时序由原表现队列管理，不在Task内重复结算。
