# 整体击杀队友奖励图集

## 1. Task图集概览

入口图：CrownKillAura

路径Assets/Resources/Crown/Task/CrownKillAura.json，绑定HighLevelWar.TaskContextCrownBuff。整体死亡确定且本人最终存活时，每合格敌方死者捕获中心范围队友名单，即时治疗与下次本人回合基础伤害Buff。即时查询已学范围/治疗强化，后学不追溯，同名同期不叠加。图同步结束，长期Buff归单位。

## 2. 入口图与关联图

### 入口图：CrownKillAura

- json路径：Assets/Resources/Crown/Task/CrownKillAura.json。
- 驱动类型：行为树。
- 图内职责：捕获名单，发放参数化队友奖励。
- 节点摘要：Root，BbxCommon.TaskBtRoot，唯一连接Reward；Reward，HighLevelWar.TaskOnceCrownKillReward，AllyAura操作。
- 字段来源摘要：Operation←Value.AllyAura；AllyRadius/AllyHeal/DamageBonus/StackKey/RadiusModifier/HealModifier均←同名Blackboard。
- Blackboard来源摘要：CrownSkillCsvData.csv中elliott-battle-example的PassiveBlackboard，提供范围、治疗、伤害比例、叠加键与两项Modifier种类。
- 可能打开的关联图：CrownTechnologyModifier，由已学升级UnitModifiers响应提供范围或回复增量。

### 关联图：CrownTechnologyModifier

- json路径：Assets/Resources/Crown/Task/CrownTechnologyModifier.json。
- 驱动类型：行为树，绑定TaskContextCrownModifier。
- 进入条件：配置非空Modifier种类，逐个查询已学且支持UnitModifiers的升级。
- 图内职责：返回匹配种类的只读增量，无匹配无增量。
- 节点摘要：TaskBtRoot连接TaskOnceCrownModifier。
- 字段来源摘要：节点无配置字段；Requested与Unit为本次输入。
- Blackboard来源摘要：升级CSV的Kind与Amount；鼓舞提供HeroKillAuraHeal，旌旗犹在提供HeroKillAuraRadius。
- 后续图：无。
