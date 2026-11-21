# 角色动作程序表现

## 1. Task图集概览

入口图：CrownAnimationActionPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationActionPresentation.json。绑定TaskContextCrownAnimationEvent，由CrownAnimationData.PresentationTaskKey引用，PresentationTaskParameters提供类型化参数。同步随机选择当前击次主体的一张候选帧，多候选时排除本组上一击，并输出位移与虚影样式，普通近战朝受击者方向移动，远程默认留在原位；显式技能姿态使用指定索引形成的固定区间。输出只含值，不播放声音或持有UI。

## 2. 入口图与关联图

### 入口图：CrownAnimationActionPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationActionPresentation.json。
- 驱动类型：行为树。
- 图内职责：为每个实际击次选择动作主体候选帧并解析位移与虚影；同步成功结束。
- 节点摘要：Root（TaskBtRoot）调用Submit（TaskNodeSequence）；Submit依次调用RandomFrame（TaskOnceRandomInteger）、SubmitFrame（TaskOnceCrownAnimationFrame）、MotionGate（TaskNodeSelector）与Echo（TaskOnceCrownAnimationEcho）。MotionGate先尝试Motion（TaskOnceCrownAnimationMotion），不满足MotionCondition（TaskConditionCompare）时执行空Sequence跳过。反向转换生成的节点名称带类型和序号，其连接关系与此摘要一致。
- 候选字段：RandomFrame.MinInclusive/MaxInclusive分别读取Context.FirstCandidateFrame/LastCandidateFrame，WriteToBlackboardKey固定为Crown.Presentation.Frame；SubmitFrame.Frame读取该整数黑板键。RandomFrame.ExcludeEnabled为Value=true，ExcludedValue读取PreviousCandidateFrame；SubmitFrame.HoldSeconds读取AttackHoldSeconds，FinalHoldSeconds来自图中配置。上下界来自表现入口对当前动画及显式姿态的校验；随机与提交都在本图内完成。选帧、音效和持帧时间沿用本击缓存结果；非末击按CSV间隔切换，末击沿图保持，重绘不重新抽取。
- 字段来源摘要：Motion的Enabled/HoldEnd/FromDistance/ToDistance/Delay/Duration读取Motion.*；Echo的Enabled/FromScale/ToScale/FromAlpha/ToAlpha/Delay/Duration读取Echo.*。Direction=TowardInteraction、Ease=OutCubic及AlphaEase=Linear是图中Value字段，可直接编辑或改为显式来源。攻击者沿双方占地中心连线朝受击者移动，支持上下、左右及斜向，不受人物左右朝向影响；中心重合时位移为零。
- Blackboard来源摘要：Motion.*、Echo.*由同一正式动画的PresentationTaskParameters显式注入；Crown.Presentation.IsMeleeAttack由攻击的Ranged标记、当前已选动作及投射物事实写入，不能被资产参数覆盖。普通远程攻击即使没有投射物图片，也不启用近战位移，仍沿Echo配置原地放大虚影；显式接触位移保留。条件要求该事实成立；改图可替换条件，不在控制器补旧效果。
- 关联图：无。样式按当前事件、动画、双方身份与致死/动作事实、AttackId及StrikeIndex缓存，由原动作时钟采样，延迟与持续时间纳入表现总时长。未配图或关闭Enabled即无对应效果。
