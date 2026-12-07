# TaskOnceCrownSkillRestore

## 1. 节点声明

TaskOnceCrownSkillRestore；HighLevelWar.TaskOnceCrownSkillRestore。

## 2. 节点功能

恢复自身生命或完整移动及一次攻击机会；没有实际收益时失败，不标记Resolved。

## 3. 字段列表

无自定义图字段。

- `RestoreAction`，bool，可空，默认 false。true 恢复已消耗行动，false 恢复生命。
- `Minimum`、`Maximum`，int，可空，默认 0。定义非负治疗闭区间，上限至少等于下限。
- `HealingRangeModifier`，string，可空，默认空。填写科技能力名后，所属方已完成科技可按施法者筛选，分别修正恢复区间的下限及上限。
- `HealingAttackId`，string，可空，默认空。指定治疗攻击配置。
- `DewHealingStyleId`，string，可空，默认空。指定甘露使用的受疗配置，需指向具有目标动画的治疗行，与 `HealingAttackId` 互斥。配置后由落地阶段同步播放涟漪和受疗，并显示实际回复量。
- `DewHealingAudioKey`，string，可空，默认空。甘露露滴落地时播放的音效资源键，随受疗表现提交。留空时沿用受疗配置的音效规则。
