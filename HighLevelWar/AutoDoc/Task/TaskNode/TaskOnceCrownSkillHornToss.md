## 1. 节点声明

TaskOnceCrownSkillHornToss；HighLevelWar.TaskOnceCrownSkillHornToss。

## 2. 节点功能

按 Skill.CastCellBlackboard 的 AreaWidth、AreaDepth 重新核验同侧全部目标的完整镜像落点，先提交整批位移，再通过 SkillImpact 逐目标结算物理伤害。抬角首帧与全部飞行同刻开始，落地时应用同批受击反馈。成功时设置 Resolved，费用与行动由技能入口统一处理。

## 3. 字段列表

| 字段 | 类型 | 来源与含义 |
| --- | --- | --- |
| TossImpactAttackId | string | EffectBlackboard；必须为SkillOnly且非治疗的伤害载荷。此字段同时声明抛投交互能力，UI不按单位或技能Id特判。 |

回池清空TossImpactAttackId。非法落点返回Failed，不改变位置/HP/SP/行动；死亡处理沿技能入口finally。
- `HitType`，`CrownHitType`，命中时的受击表现。可空，默认 `Inherit`，沿用攻击载荷。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。
