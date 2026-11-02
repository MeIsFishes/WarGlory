# 角色动作程序表现

## 1. Task图集概览

入口图：CrownAnimationActionPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationActionPresentation.json。绑定TaskContextCrownAnimationEvent，由CrownAnimationData.PresentationTaskKey引用，PresentationTaskParameters提供类型化参数。同步输出当前动画主体的位移与虚影样式，普通近战朝受击者方向移动，远程默认留在原位；也供显式配置的技能动作复用。输出只含值，不播放声音或持有UI。

## 2. 入口图与关联图

### 入口图：CrownAnimationActionPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationActionPresentation.json。
- 驱动类型：行为树。
- 图内职责：一次解析动作主体的位移与虚影；同步成功结束。
- 节点摘要：Root（TaskBtRoot）只调用Submit（TaskNodeSequence）；Submit依次调用MotionGate（TaskNodeSelector）与Echo（TaskOnceCrownAnimationEcho）。MotionGate先尝试Motion（TaskOnceCrownAnimationMotion），不满足MotionCondition（TaskConditionCompare）时执行空Sequence跳过。
- 字段来源摘要：Motion的Enabled/HoldEnd/FromDistance/ToDistance/Delay/Duration读取Motion.*；Echo的Enabled/FromScale/ToScale/FromAlpha/ToAlpha/Delay/Duration读取Echo.*。Direction=TowardInteraction、Ease=OutCubic及AlphaEase=Linear是图中Value字段，可直接编辑或改为显式来源。攻击者沿双方占地中心连线朝受击者移动，支持上下、左右及斜向，不受人物左右朝向影响；中心重合时位移为零。
- Blackboard来源摘要：Motion.*、Echo.*由同一正式动画的PresentationTaskParameters显式注入；Crown.Presentation.IsMeleeAttack由当前已选动作和投射物事实写入，不能被资产参数覆盖。条件要求该事实成立；改图可替换条件，不在控制器补旧效果。
- 关联图：无。样式按当前事件、动画、双方身份与致死/动作事实缓存，由原动作时钟采样，延迟与持续时间纳入表现总时长。未配图或关闭Enabled即无对应效果。
