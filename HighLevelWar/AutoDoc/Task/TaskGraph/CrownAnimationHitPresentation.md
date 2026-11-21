# 受击程序表现

## 1. Task图集概览

入口图：CrownAnimationHitPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationHitPresentation.json。绑定TaskContextCrownAnimationEvent，由Hit动画的PresentationTaskKey引用，PresentationTaskParameters提供类型化参数。Actor为受击者，Interaction为攻击者；同步输出受击推远与收拢虚影，未配置DeathGroup的致死反应继续使用同一重受击配置。

## 2. 入口图与关联图

### 入口图：CrownAnimationHitPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationHitPresentation.json。
- 驱动类型：行为树。
- 图内职责：分别按事件事实选择位移和虚影，成功后返回纯值样式。
- 节点摘要：Root只调用Submit（TaskNodeSequence）；Submit依次执行MotionGate和EchoGate（独立TaskNodeSelector）。各Gate先尝试独立请求节点，Enter分别引用独立TaskConditionCompare；失败时进入各自空Sequence跳过，所有节点单入口。
- 字段来源摘要：Motion.Duration读取Context.ReactionDuration，其他Motion/Echo数值与Enabled从Motion.*、Echo.*读取；Motion.Direction=AwayFromInteraction，比例/位移Ease=OutCubic，AlphaEase=Linear为图中可编辑Value。位移朝远离攻击者方向，未改变受击者棋盘格。
- Blackboard来源摘要：参数来自本Hit资产PresentationTaskParameters；Crown.Presentation.IsContactAttack、IsNonFatal由已结算事件和已选动作写入，参数不能覆盖。Motion条件要求普通或显式姿态攻击；Echo条件要求非致死。轻重虚影差异直接由各Hit资产起止比例声明，不在控制器分类补数值。
- 关联图：无。时钟从实际命中起算；每个散射受击者独立采样，普通连击前几击轻受击、最后一击重受击；后一次命中替换帧和本击虚影，固定距离的位移继续沿首击时钟采样，其曲线覆盖同目标整段实际受击跨度。同目标由轻击升级致死不会复用原虚影样式。整段位移在末击反应时扣除已经过的跨度，避免重复延长；延迟与时长计入完整反应跨度，事件结束清理。

### 入口图：CrownAnimationEchoHitPresentation

- 配置路径：Assets/Resources/Crown/Task/CrownAnimationEchoHitPresentation.task.setting，经ConvertTaskSetting转换为同名json/editor.json。
- 调用来源：模型HitGroup为空时，Shared_NoHitReaction.PresentationTaskKey；绑定现有TaskContextCrownAnimationEvent。
- 节点：TaskBtRoot → TaskNodeSequence → TaskOnceCrownAnimationMotion、TaskOnceCrownAnimationEcho，无新增节点或Context。
- 字段：Motion和Echo的数值及Enabled均来自正式资产Motion.*、Echo.*；Motion.Direction=OppositeFacing，Motion/Echo.Ease=OutCubic，Echo.AlphaEase=Linear。无Enter条件，允许无攻击者的环境伤害。
- 输出：只提交纯值样式，不拥有对象或时钟；Controller复用待机图片和PoseEcho，把Motion位移施加到虚影，本体保持站位，1.2秒回收虚影。专用DeathGroup不调用本图。
