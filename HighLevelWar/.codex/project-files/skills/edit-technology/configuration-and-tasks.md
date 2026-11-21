# 科技配置与响应

## CSV与研究

配置：`Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv`；约束：`Assets/Scripts/HighLevelWar/Config/Csv/CrownTechnologyCsvData.cs`。

| 字段 | 方法与约束 |
| --- | --- |
| Id / DisplayName / Description / Targets / Building | 独立ID，后四项为名称/效果/受益对象/建筑分类的本地化键；Building不是建筑实例ID |
| Faction / Tier | 阵营与大本营等级门槛；当前Tier允许1～3 |
| Prerequisites / Excludes | 分号分隔科技ID；前置必须同阵营、同建筑分类且等级更低，全部完成才能研发；Excludes在开始研发时锁定目标及其所有后续，后续继承前置的互斥选择。双向互斥须在两条入口分别配置；取消未完成研究解除选择 |
| Food / Gold / Turns / Placeholder | 非负粮金，当前Turns必须1；正式科技Placeholder=0 |
| IconKey | 图源Assets/Resources/Crown/Art/Technology/、Crown_Tech_<主题>键；参考见[图标](icons.md) |
| ResponseTargets / TaskKeys | 分号分隔、等长配对，同来源目标不重复，多效果在目标图内组合 |
| TaskBlackboard | 该来源的有类型参数，只有真实节点消费的输入才生效 |

AI 研发顺序与科研评分图由角色入口 JSON 的 `ResearchKey` 关联到研发配置：`Technologies` 指定顺序，`ScoreOverrides` 覆盖共享评分；共享来源为 `Assets/Resources/Crown/AI/shared/CrownAi_shared_research.json`。科技 CSV 不保存 AI 评分入口，新增科技时按实际需要更新对应角色研发 JSON。

单位筛选用UnitId/AnyUnitIds/AllTags/AnyTags/ExcludedTags，攻击筛选用AttackAllTags/AttackAnyTags/AttackExcludedTags，两类标签不混用。攻击限制只用于节点支持的攻击属性。科技图标没有IconUv字段，不假定技能裁剪自动同步科技卡；各显示入口保持同一内容区域。

链路：研究经统一规则完成，科技效果按响应生效，之后出生单位继承已完成科技。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownTechnologyRules.cs`的Start / Complete / ApplyOwnedToUnit。
- `Assets/Scripts/HighLevelWar/Gameplay/TaskContextCrownTechnology.cs`的TaskOnceCrownTechnology。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownAiFiveLayers.cs`的Development。

## 响应入口

| 响应 | 参照图 | Context与职责 |
| --- | --- | --- |
| Attributes | CrownTechnologyApply | TaskContextCrownTechnology，Complete登记/授予、Spawn出生授予、Describe只读声明 |
| GlobalIncome | CrownGlobalIncome | TaskContextCrownGlobalIncome，玩家收入，不能放入每村庄循环 |
| VillageIncome | CrownVillageIncome | TaskContextCrownVillageIncome，村庄条件收益 |
| UnitModifiers | CrownTechnologyModifier | TaskContextCrownModifier，按真实Kind查询参数，没有调用点不生效 |
| IncomingDamage | CrownIncomingDamage | TaskContextCrownIncomingDamage，伤害进入时的来源减免 |
| 已接入战斗事件 | CrownTechAlchemy等 | TaskContextCrownBuff，核验实际事件及单位/攻击筛选 |

科技“监听”通常是配置响应，不安装额外永久全局回调；参照empire-alchemy的AttackCompleted和empire-forced-march的UnitSpawned。枚举存在不等于所有来源都能收到，不能照搬英雄DeathsSettled。英雄独有响应见[升级项](../edit-hero/upgrades.md#入口task的职责)。

链路：正式事件按已完成科技及受益筛选派发同步效果。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownTaskResponses.cs`的CrownTaskResponseBinding。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownTechnologyRules.cs`的DispatchEffects。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownIncomingDamageRules.cs`的CrownIncomingDamageListeners。

## 挂载可见被动

科技授予参照republic-armor-shred：

```text
ResponseTargets = Attributes
TaskKeys = CrownTechnologyApply
TaskBlackboard = UnitId,String,REP-HAM;SkillId,String,technology-republic-armor-shred
```

主动授予参照republic-industrial-guild：AnyTags为Crossbow|Firearm，SkillId为reload。技能定义及一次性/监听初始化仅见[被动与所有权](../edit-unit-ability/passives-and-unlocks.md)，不在科技中重复登记其数值。

科技说明用`{Skill.<技能Id>.<参数路径>}`读取技能参数，例如`{Skill.technology-republic-armor-shred.RollRules.Advantage}`，不复制可调值。复合效果分责：反魔法训练被动只注册对法师加成，科技保留IncomingDamage减伤；技能描述局部效果，科技描述完整效果。

Describe及Source声明供组合校验，不能授予或触发监听；招募投影与真实授予一致。相关专项入口为`Assets/Scripts/HighLevelWar/Editor/CrownTechPassiveVerification.cs`。
