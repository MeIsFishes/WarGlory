# 重装填技能图集

## 1. Task图集概览

入口图：CrownSkillReload

配置位于 `Assets/Resources/Crown/Task/CrownSkillReload.json`，绑定 `HighLevelWar.TaskContextCrownSkill`。即时清除施放者装填Buff并请求技能配置的独立动画；实际清除才成功，随后由技能规则结算资源及冷却。没有装填效果时失败，不扣资源或攻击动作。

## 2. 入口图与关联图

### 入口图：CrownSkillReload

- json路径：`Assets/Resources/Crown/Task/CrownSkillReload.json`。
- 驱动类型：行为树。
- 图内职责：即时清除装填。
- 节点摘要：Root（TaskBtRoot）→ Remove（TaskOnceCrownSkillRemoveBuff）。
- 字段来源摘要：Kind ← Value.AttackBlocked。
- Blackboard来源摘要：技能表 EffectBlackboard 注入，本图不读取额外黑板。
- 可能打开的关联图：无；动画组读取技能配置的AnimationGroup，由通用表现事件播放。
