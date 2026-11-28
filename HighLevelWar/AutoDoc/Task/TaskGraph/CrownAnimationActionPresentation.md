# 角色动作程序表现

## 1. Task图集概览

入口图：CrownAnimationActionPresentation。

配置路径：Assets/Resources/Crown/Task/CrownAnimationActionPresentation.json。绑定TaskContextCrownAnimationEvent，由CrownAnimationData.PresentationTaskKey引用，PresentationTaskParameters提供类型化参数。同步随机选择当前击次主体的一张候选帧，多候选时排除本组上一击，并输出位移与虚影样式，普通近战朝受击者方向移动，远程默认留在原位，动画可通过 Recoil 参数启用沿朝向反向的表现后坐；显式技能姿态使用指定索引形成的固定区间。输出只含值，不播放声音或持有UI。

## 2. 入口图与关联图

### 入口图：CrownAnimationActionPresentation

- json路径：Assets/Resources/Crown/Task/CrownAnimationActionPresentation.json。
- 驱动类型：行为树。
- 图内职责：为每个实际击次选择动作主体候选帧并解析位移与虚影；同步成功结束。
- 节点摘要：Root（TaskBtRoot）调用Submit（TaskNodeSequence）；Submit依次调用RandomFrame（TaskOnceRandomInteger）、SubmitFrame（TaskOnceCrownAnimationFrame）、MotionGate（TaskNodeSelector）与Echo（TaskOnceCrownAnimationEcho）。MotionGate 按顺序尝试近战位移、远程后坐和空 Sequence。近战分支读取 IsMeleeAttack，后坐分支读取 Recoil.Enabled。两条分支均使用 TaskOnceCrownAnimationMotion 和 TaskConditionCompare。反向转换生成的节点名称带类型和序号，其连接关系与此摘要一致。
- 候选字段：RandomFrame.MinInclusive/MaxInclusive分别读取Context.FirstCandidateFrame/LastCandidateFrame，WriteToBlackboardKey固定为Crown.Presentation.Frame；SubmitFrame.Frame读取该整数黑板键。RandomFrame.ExcludeEnabled为Value=true，ExcludedValue读取PreviousCandidateFrame；SubmitFrame.HoldSeconds读取AttackHoldSeconds，FinalHoldSeconds来自图中配置。上下界来自表现入口对当前动画及显式姿态的校验；随机与提交都在本图内完成。选帧、音效和持帧时间沿用本击缓存结果；非末击按CSV间隔切换，末击沿图保持，重绘不重新抽取。
- 字段来源摘要：Motion的Enabled/HoldEnd/FromDistance/ToDistance/Delay/Duration读取Motion.*；Echo的Enabled/FromScale/ToScale/FromAlpha/ToAlpha/Delay/Duration读取Echo.*。Direction=TowardInteraction、Ease=OutCubic及AlphaEase=Linear是图中Value字段，可直接编辑或改为显式来源。攻击者沿双方占地中心连线朝受击者移动，支持上下、左右及斜向，不受人物左右朝向影响；中心重合时位移为零。
- Blackboard来源摘要：Motion.*、Echo.*由同一正式动画的PresentationTaskParameters显式注入；Crown.Presentation.IsMeleeAttack由攻击的Ranged标记、当前已选动作及投射物事实写入，不能被资产参数覆盖。普通远程和即时命中攻击走同一远程分支。Recoil.Enabled 等于 1 时，图按 Recoil.HoldEnd、FromDistance、ToDistance、Delay 和 Duration 采样，Direction 固定为 OppositeFacing，Ease 固定为 SmoothStep。Echo 仍由独立参数控制。火箭食人魔远程显式启用 0.94 秒向后 0.32 格，并关闭 Echo。
- 关联图：无。样式按当前事件、动画、双方身份与致死/动作事实、AttackId及StrikeIndex缓存，由原动作时钟采样，延迟与持续时间纳入表现总时长。未配图或关闭Enabled即无对应效果。
