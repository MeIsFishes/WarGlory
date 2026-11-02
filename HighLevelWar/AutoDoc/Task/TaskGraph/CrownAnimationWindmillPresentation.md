# 姿态挥击虚影

## 1. Task图集概览

入口图：CrownAnimationWindmillPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationWindmillPresentation.json。绑定TaskContextCrownAnimationEvent，由各级Windmill资产的PresentationTaskKey及PresentationTaskParameters调用；同步返回纯表现样式，沿原事件时钟采样，不结算伤害或启动独立播放器。

## 2. 入口图与关联图

### 入口图：CrownAnimationWindmillPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationWindmillPresentation.json。
- 驱动类型：行为树。
- 图内职责：声明挥击姿态向外扩大的虚影，本体不提交位移；成功输出后结束。
- 节点摘要：Root（TaskBtRoot）直接调用Echo（TaskOnceCrownAnimationEcho），无等待或条件兼容分支。
- 字段来源摘要：Enabled、FromScale、ToScale、FromAlpha、ToAlpha、Delay、Duration分别来自Blackboard的同名Echo.*；Ease=Value:OutCubic，AlphaEase=Value:Linear。
- Blackboard来源摘要：由调用资产或恢复声明的类型化参数提供，不读取单位名称、英雄等级或固定技能分支。起止比例决定扩大或收拢，起止透明度及时间由配置独立控制。
- 关联图：无。显示资源及清理复用原姿态与快照生命周期。
