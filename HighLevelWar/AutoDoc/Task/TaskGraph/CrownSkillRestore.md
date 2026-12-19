# CrownSkillRestore

## 1. Task图集概览

入口图：CrownSkillRestore

配置 `Assets/Resources/Crown/Task/CrownSkillRestore.json`，绑定 TaskContextCrownSkill，供 `karl-second-wind`、`karl-action-surge`、`nomad-nectar` 和 `nomad-royal-nectar` 的 EffectTask 恢复自身生命或行动。

恢复入口支持技能黑板可选的 HealingRangeModifier。基础恢复区间先叠加施放者拥有的同名科技修正，再执行原有恢复抽样和表现；两种甘露配置 NectarHealing。

## 2. 入口图与关联图

### 入口图：CrownSkillRestore

- 驱动类型：行为树，Root.Tasks→Effect（HighLevelWar.TaskOnceCrownSkillRestore）。
- 字段来源摘要：执行节点使用独立的技能效果参数。
- Blackboard 来源摘要：`EffectBlackboard` 提供行动恢复标志、治疗区间和可选受疗配置。两种甘露通过 `DewHealingStyleId` 引用共享牧师治疗，并用各自的 `DewHealingAudioKey` 指定露滴落地音效。受疗与音效随同一次治疗事件提交。

共享恢复对每名受益者独立复用普通甘露效果。前定论保护到期时，仍在场且受伤的单位也走此入口。
