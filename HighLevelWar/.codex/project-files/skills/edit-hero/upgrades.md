# 英雄升级项

配置：`Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv`；约束：`Assets/Scripts/HighLevelWar/Config/Csv/CrownHeroUpgradeCsvData.cs`。

## 字段与归属

| 字段 | 方法与约束 |
| --- | --- |
| Id / NameKey / DescriptionKey / IconKey | 独立升级及双语/资源键，加入对应英雄UpgradeIds后才成为选项 |
| PrerequisiteIds | 分号分隔，全部已学；不得自身、重复、跨英雄选项集合或成环 |
| DisabledUpgradeIds | 分号分隔；任一方向声明即双向互斥，不得自身/重复/跨集合或冲突直接前置 |
| Row | 从 0 开始的自定义展示行号。存在大于 0 的行号时，空白与 0 表示第一行，同行按 UpgradeIds 顺序排列。全为空白或 0 时，按 UpgradeIds 顺序每八项自动换行。界面最多支持三行 |
| PointCost / MaxPurchases | 当前PointCost至少1、MaxPurchases必须1 |
| ResponseTargets / TaskKeys / TaskBlackboard | 配对语义见[响应配置](../edit-technology/configuration-and-tasks.md#csv与研究)；英雄额外要求含Attributes |
| IconUv | 归一化x;y;width;height，空值全图；裁剪语义见[技能字段](../edit-unit-ability/tasks-and-csv.md#配置源与字段) |

升级Task不再扣点、改等级或维护第二份已学集合。预设通过CrownUnitStartupData的HeroLevel/HeroExperience/HeroUpgradeIds走现有初始化。

## 入口Task的职责

| 响应 | 图与Context | 英雄职责/参照 |
| --- | --- | --- |
| Attributes | CrownTechnologyApply，TaskContextCrownTechnology | Describe声明本英雄来源，包装为hero-upgrade:并限定本单位；Spawn授予SkillId，不能以科技Complete登记玩家全局效果；参照ELLIOTT-ENDURANCE / WILL-HAMMER |
| UnitModifiers | CrownTechnologyModifier，TaskContextCrownModifier | 按真实Kind查询，参照ELLIOTT-INSPIRE的HeroKillAuraHeal、WILL-MASTERY的BuildCost |
| DeathsSettled | CrownKillRecovery，TaskContextCrownBuff | 最终死亡归属奖励，不从每击推测击杀；参照ELLIOTT-BATTLE_VIGOR |
| SummonAttributes | CrownHeroSummonAttributes，TaskContextCrownTechnology | InputPrefix=Summon，只读SummonChanges等输入并投射所属召唤物，不回退英雄参数；参照WILL-LOOKOUT / WILL-REINFORCE |

技能授予参照WILL-HAMMER：Attributes / CrownTechnologyApply / `SkillId,string,will-hammer`；完整技能定义及生命周期仅见[技能](../edit-unit-ability/SKILL.md)，天生技能归单位SkillIds。图标风格见[能力图标](../edit-unit-ability/icons.md)。

被动接入限制：Source(unitId)要求Describe非空来源，纯监听可返回null；属性被动若既被包装为hero-upgrade:登记又按skill:初始化，会重复加成。须明确单一来源责任并补足现有框架支持后验证，不能假定填入任意被动SkillId即完成接入，也不能用空图或虚构数值掩盖。

链路：权威升级动作校验并消费点数，按当前英雄的已学配置应用实例效果与技能授予。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownActionRules.cs`的BuyHeroUpgrade分支。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownHeroRules.Upgrades.cs`的UpgradeProblem / BuyUpgrade / ApplyStartup。
- `Assets/Scripts/HighLevelWar/Config/Csv/CrownHeroUpgradeCsvData.cs`的Source。

专项验证包含前置闭包、互斥双向购买顺序、点数不足/重复购买、其他实例隔离、预设与购买一致及召唤物归属；参照`Assets/Scripts/HighLevelWar/Editor/CrownRulesVerification.cs`，技能检查不再重复。
