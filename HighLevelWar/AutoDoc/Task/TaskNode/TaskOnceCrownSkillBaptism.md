# TaskOnceCrownSkillBaptism

## 1. 节点声明

TaskOnceCrownSkillBaptism · HighLevelWar.TaskOnceCrownSkillBaptism。

## 2. 节点功能

对主目标施放洗礼，按实际恢复量在其邻格生成固定魔法伤害。成功完成主治疗后，技能可提交行动与消耗。

## 3. 字段列表

- AreaRadius 为正整数，CornerAreaModifier 指定对角扩展修正。CriticalAllyHpPercent 为生命百分比阈值，范围 0 至 100，严格低于时使用 CriticalAllyModifier。SelfHealModifier 和 SplashModifier 分别指定自疗和溅射修正。

- `HitType`，`CrownHitType`，邻域伤害的受击表现。可空，默认 `Physical`，`Inherit` 也按 `Physical` 处理。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。

- `SimultaneousHits`，`bool`，可空，默认 `false`。为 `true` 时同次溅射的受击与主治疗共用命中时刻，为 `false` 时使用通常的事件播放顺序。
- `KeepHitPosition`，`bool`，可空，默认 `false`。为 `true` 时受击保持位置，为 `false` 时沿用受击动画的位移和震动设置。
- `KeepHitFacing`，`bool`，可空，默认 `false`。为 `true` 时受击保持当前朝向，为 `false` 时使用事件捕获的受击朝向。
- `MuteHitSound`，`bool`，可空，默认 `false`。为 `true` 时静音溅射受击声，为 `false` 时播放配置的受击声。两种配置都保留独立死亡音效。
