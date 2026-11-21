# CrownSkillDrainSp

## 1. Task图集概览

入口图：CrownSkillDrainSp

运行配置位于 `Assets/Resources/Crown/Task/CrownSkillDrainSp.json`，绑定 TaskContextCrownSkill，供 `martin-debate` 的 EffectTask 使用。扣减所选敌军的现有SP。按施法者已有升级和实际扣减量计算返还。

## 2. 入口图与关联图

### 入口图 CrownSkillDrainSp

- 驱动类型为行为树。
- 主节点为 DrainSp（HighLevelWar.TaskOnceCrownSkillDrainSp）。
- 技能 EffectBlackboard 提供 DrainSp 与可选的 DrainSpRefundModifier。
