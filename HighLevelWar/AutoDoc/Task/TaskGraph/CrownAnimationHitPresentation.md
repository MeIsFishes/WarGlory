# 受击程序表现

## 1. Task图集概览

入口图：CrownAnimationHitPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationHitPresentation.json。绑定TaskContextCrownAnimationEvent，由Hit动画的PresentationTaskKey引用，PresentationTaskParameters提供类型化参数。Actor为受击者，Interaction为攻击者；同步输出受击推远与收拢虚影，致死继续使用同一重受击配置。

## 2. 入口图与关联图

### 入口图：CrownAnimationHitPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationHitPresentation.json。
- 驱动类型：行为树。
- 图内职责：分别按事件事实选择位移和虚影，成功后返回纯值样式。
- 节点摘要：Root只调用Submit（TaskNodeSequence）；Submit依次执行MotionGate和EchoGate（独立TaskNodeSelector）。各Gate先尝试独立请求节点，Enter分别引用独立TaskConditionCompare；失败时进入各自空Sequence跳过，所有节点单入口。
- 字段来源摘要：Motion/Echo数值与Enabled从Motion.*、Echo.*读取；Motion.Direction=AwayFromInteraction，比例/位移Ease=OutCubic，AlphaEase=Linear为图中可编辑Value。位移朝远离攻击者方向，未改变受击者棋盘格。
- Blackboard来源摘要：参数来自本Hit资产PresentationTaskParameters；Crown.Presentation.IsContactAttack、IsNonFatal由已结算事件和已选动作写入，参数不能覆盖。Motion条件要求普通或显式姿态攻击；Echo条件要求非致死。轻重虚影差异直接由各Hit资产起止比例声明，不在控制器分类补数值。
- 关联图：无。时钟从实际命中起算；每个散射受击者独立采样，后一次命中覆盖该目标先前表现。同目标由轻击升级致死不会复用原虚影样式。延迟与时长计入完整反应跨度，事件结束清理。
