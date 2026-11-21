# TaskOnceCrownDamageShield

## 1. 节点声明

TaskOnceCrownDamageShield；HighLevelWar.TaskOnceCrownDamageShield。

## 2. 节点功能

合法攻击命中或存活受损且低于生命比例时获得临时盾，触发冷却保存在拥有者技能实例。

监听 SkillCompleted 时，按 CompletedSkillIds 验证触发技能，成功后授予 Amount 加 AmountPerHeroLevel 乘英雄等级的临时护盾。

## 3. 字段列表

无自定义图字段。参数语义：Amount为非负护盾量；Threshold=0表示攻击者命中奖励，0～1正值表示受击后严格低于对应生命比例，负值拒绝；TriggerCooldown为非负己方回合数；AttackIdFilter可空，空值不限制攻击方式。
