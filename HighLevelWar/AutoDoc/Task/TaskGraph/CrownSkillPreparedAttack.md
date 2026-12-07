# 带施放前段的攻击Task

## 1. Task图集概览

入口图：CrownSkillPreparedAttack。

配置路径：Assets/Resources/Crown/Task/CrownSkillPreparedAttack.json。绑定TaskContextCrownSkill，由技能EffectTask启动。图中明确依次提交施法者动画与执行原攻击；表现事件队列按已配置的动画跨度串行播放，玩法同步结算不等待。艾略特强力攻击与北境强力一击共用此图。

## 2. 入口图与关联图

### 入口图：CrownSkillPreparedAttack

- json路径：Assets/Resources/Crown/Task/CrownSkillPreparedAttack.json。
- 驱动类型：行为树。
- 图内职责：将可配置的纯表现前段与原技能攻击组合；资格失败时前段节点不提交动画。
- 节点摘要：Root（TaskBtRoot）调用Sequence（TaskNodeSequence），Sequence.Tasks依次为CastFlash（TaskOnceCrownSkillAnimation）与Attack（TaskOnceCrownSkillAttack）。CastFlash 请求施法者姿态或独立叠层。Attack 负责攻击、死亡回调和 Resolved。
- 字段来源摘要：CastFlash.AnimationGroup 与 UnitOverlay 分别读取 Prepare.AnimationGroup 和 Prepare.UnitOverlay。目标及攻击载荷由技能 Context 提供。
- Blackboard来源摘要：两种强力攻击的 EffectBlackboard 都将 Prepare.AnimationGroup 设为 Shared_Effects_PowerStrikeCast，并开启 Prepare.UnitOverlay。表现队列播完共用起手特效后，播放绑定的近战攻击帧与目标受击光线。时长由正式动画资产决定。
- 关联图：无RunTask调用。查询和载荷构建仍由原技能/攻击入口启动；该Sequence不承诺任意后继失败时回滚此前已提交事件。
