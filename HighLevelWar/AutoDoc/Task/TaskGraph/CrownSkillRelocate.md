# CrownSkillRelocate

## 1. Task图集概览

入口图：CrownSkillRelocate

运行配置位于 `Assets/Resources/Crown/Task/CrownSkillRelocate.json`，绑定 TaskContextCrownSkill，供 `martin-teleport` 的 EffectTask 使用。复验友军当前位置与完整落地足迹。合法时提交位移、位置通知及可选治疗。

## 2. 入口图与关联图

### 入口图 CrownSkillRelocate

- 驱动类型为行为树。
- 主节点为 Relocate（HighLevelWar.TaskOnceCrownSkillRelocate）。
- 技能 EffectBlackboard 提供 RelocationRange、RelocationHealModifier 与 RelocationHealAttackId。首次目标位置和落点由权威指令传入。
