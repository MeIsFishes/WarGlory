# 甘露赐福

## 1. Task图集概览

入口图：CrownSkillShareRecovery

`Assets/Resources/Crown/Task/CrownSkillShareRecovery.json` 绑定 TaskContextCrownSkill。按范围筛选受伤友军，每名受益者独立结算免费恢复。施法动作结束后，所有受益者的甘露在同一批次播放，分甘返还单独播放。以受伤名单为准，先应用本场尚未获得的上限加成，再按各自科技恢复并刷新持有的普通甘露冷却。可保护中心受疗者，并按实际受疗人数返还施法者资源。范围内无伤员时，施法成功并正常消耗，跳过恢复、保护和返还。有伤员时，至少一人恢复成功才算成功。

## 2. 入口图与关联图

### 入口图：CrownSkillShareRecovery

- 行为树 `Assets/Resources/Crown/Task/CrownSkillShareRecovery.json` 由 Root（TaskBtRoot）同步执行 Effect（TaskOnceCrownSkillShareRecovery，一次性效果）。
- 无节点字段。施法者、战场、选择的目标与中心格由本次技能上下文提供，成功写入 Resolved。
- CrownSkillCsvData.csv 的 `musa-dew` 行由技能黑板注入 AreaRadius、RecoverySkillId、HealthModifier、ShareModifier、ShareMinimum、ShareHp、ProtectionModifier。

### 关联图：CrownSkillRestore

- 行为树 `Assets/Resources/Crown/Task/CrownSkillRestore.json` 绑定 TaskContextCrownSkill。每名受益者作为施法者与目标进入独立的同步恢复图。
- Root（TaskBtRoot）执行 Effect（TaskOnceCrownSkillRestore）。nomad-nectar 的 EffectBlackboard 提供 Minimum、Maximum、DewHealingStyleId、DewHealingAudioKey、HealingRangeModifier，决定抽样、受疗表现与科技修正。完成后返回外层结算。
