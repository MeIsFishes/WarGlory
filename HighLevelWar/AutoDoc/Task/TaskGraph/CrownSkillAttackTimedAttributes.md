# CrownSkillAttackTimedAttributes

## 1. Task图集概览

入口图：CrownSkillAttackTimedAttributes

运行配置位于 `Assets/Resources/Crown/Task/CrownSkillAttackTimedAttributes.json`，绑定 TaskContextCrownSkill，供 `martin-tracer` 的 EffectTask 使用。结算标准技能攻击。攻击结束后将限时来源登记到本次真实命中的存活敌人。

## 2. 入口图与关联图

### 入口图 CrownSkillAttackTimedAttributes

- 驱动类型为行为树。
- 主节点为 SkillAttack（HighLevelWar.TaskOnceCrownSkillAttack）与 SkillTimedAttributes（HighLevelWar.TaskOnceCrownSkillTimedAttributes）顺序执行。
- 技能 EffectBlackboard 提供 DurationOwnTurns、ApplyToHitTarget、IncomingRollRules 与 MovePenaltyModifier。
