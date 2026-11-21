# 带施放前段的攻击Task

## 1. Task图集概览

入口图：CrownSkillPreparedAttack。

配置路径：Assets/Resources/Crown/Task/CrownSkillPreparedAttack.json。绑定TaskContextCrownSkill，由技能EffectTask启动。图中明确依次提交施法者动画与执行原攻击；表现事件队列按已配置的动画跨度串行播放，玩法同步结算不等待。当前用于艾略特强力攻击。

## 2. 入口图与关联图

### 入口图：CrownSkillPreparedAttack

- json路径：Assets/Resources/Crown/Task/CrownSkillPreparedAttack.json。
- 驱动类型：行为树。
- 图内职责：将可配置的纯表现前段与原技能攻击组合；资格失败时前段节点不提交动画。
- 节点摘要：Root（TaskBtRoot）调用Sequence（TaskNodeSequence），Sequence.Tasks依次为CastFlash（TaskOnceCrownSkillAnimation）与Attack（TaskOnceCrownSkillAttack）。CastFlash仅请求施法者技能动画；Attack保持原攻击/死亡回调与Resolved语义。
- 字段来源摘要：CastFlash.AnimationGroup读取Blackboard.Prepare.AnimationGroup；Attack无新增字段。目标及载荷由原技能Context提供。
- Blackboard来源摘要：elliott-power-strike.EffectBlackboard的Prepare.AnimationGroup为PowerStrikeFlash；各级模型映射本级待机首帧的SkillAction与独立金光，跨度0.6秒。随后攻击映射原Primary，零接触延迟使目标Impact与攻击帧同起。时长保存在正式动画资产，不在C#或Task中重复等待。
- 关联图：无RunTask调用。查询和载荷构建仍由原技能/攻击入口启动；该Sequence不承诺任意后继失败时回滚此前已提交事件。
