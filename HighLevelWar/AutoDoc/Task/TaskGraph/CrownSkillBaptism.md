# 洗礼技能 Task 图集

## 1. Task图集概览

入口图：CrownSkillBaptism

`Assets/Resources/Crown/Task/CrownSkillBaptism.json` 绑定 `TaskContextCrownSkill`。洗礼选中受伤友军后完成一次主治疗，并按实际治疗量对周边敌军结算魔法溅射。技能范围由独立的施放查询图提供。

## 2. 入口图与关联图

### 入口图 · CrownSkillBaptism

- json 路径为 `Assets/Resources/Crown/Task/CrownSkillBaptism.json`。
- 驱动类型为行为树。
- `Apply` 通过 `TaskOnceCrownSkillBaptism` 调用正式治疗和区域魔法伤害入口。主治疗验证失败时返回失败，正常结算后设置已解决。
- 字段来源为 `TaskContextCrownSkill` 的施法者、主目标和技能载荷。
- `SplashPercent`、`SimultaneousHits`、`KeepHitPosition`、`KeepHitFacing` 和 `MuteHitSound` 由 `john-baptism` 的 EffectBlackboard 注入。正式配置在治疗命中时同步播放原地溅射受击并静音受击声。强度与区域修正来自英雄升级。

### 同一技能的施放查询 · CrownSkillBaptismCells

- json 路径为 `Assets/Resources/Crown/Task/CrownSkillBaptismCells.json`。
- 驱动类型为行为树。
- `Query` 以 `TaskOnceCrownSkillCells` 查询友军施放格并返回主目标邻格，供界面使用。
- CastCellBlackboard 指定 TargetType、MinRange、Range、GridColor。CastEffectBlackboard 指定 AreaRadius 和 CornerAreaModifier，选区与溅射共用。攻击表 BuildBlackboard 的 HealingSkillId 指回技能，治疗预览和实际治疗都按其 CriticalAllyHpPercent 严格小于判断，修正键由 CriticalAllyModifier、SelfHealModifier 和 SplashModifier 指定。

