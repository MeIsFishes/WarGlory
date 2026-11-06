# CrownSkillRingTargets

## 1. Task图集概览

入口图：CrownSkillRingTargets。

配置Assets/Resources/Crown/Task/CrownSkillRingTargets.json，绑定TaskContextCrownSkill，由karl-windmill的TargetTask调用。同步构建有序姿态声明，实际攻击仅为合法可见敌军生成姿态与命中。空格、友军、越界、死亡及多格重复项跳过并压紧时序；公共攻击与技能入口继续负责伤害、费用和冷却。

## 2. 入口图与关联图

### 入口图：CrownSkillRingTargets

- json路径：Assets/Resources/Crown/Task/CrownSkillRingTargets.json。
- 驱动类型：行为树。
- 节点摘要：Root（TaskBtRoot）调用Build（TaskOnceCrownSkillTargets），构建一次有限姿态声明。
- 字段来源摘要：Build.SequenceTask=Value:CrownSkillWindmillSequence；恢复Group=Idle、Task=CrownAnimationRecoveryPresentation、保持时间与类型化Echo参数由Build常量配置。
- Blackboard来源摘要：本图不读Blackboard；FacingLeft由提交动作携带的显示朝向提供，目标/效果阶段参数仍独立。
- 关联图：CrownSkillWindmillSequence，沿TaskApi.RunImmediate同步执行声明，不结算伤害或等待。

### 关联图：CrownSkillWindmillSequence

- json路径：Assets/Resources/Crown/Task/CrownSkillWindmillSequence.json。
- 驱动类型：行为树。
- 节点摘要：Root -> Steps（TaskNodeSequence）-> Hit1..Hit8（八个独立TaskOnceCrownSkillTargets）。
- 字段来源摘要：每步AppendPose=true，AnimationGroup=Windmill，Frame按0、2、4、6、8、10、12、14声明下劈，AlternateFrame分别为1、3、5、7、9、11、13、15的同向上挑，Seconds为每次有效挥击保持时长；所有字段为Value。OffsetX/OffsetY依次为(1,0)、(1,1)、(0,1)、(-1,1)、(-1,0)、(-1,-1)、(0,-1)、(1,-1)，Y正向上，朝左仅X镜像。每次施放从下劈开始，仅有效挥击推进下劈/上挑交替；空格、友军和已过滤目标不消耗交替序号。
- Blackboard来源摘要：不读Blackboard，输入由构建Context提供，声明规格按同一值结构传递。
- 后续图：原CrownSkillCatapult与CrownAttackGroup。实际每击前重查目标与占格去重，成功时才增加姿态时间；事件记录真实帧、开始时刻、显示朝向及恢复规格，统一更新有效StrikeCount和总跨度。目标受击尾部可跨越后续挥击，最后恢复指定Idle姿态与收拢虚影。
