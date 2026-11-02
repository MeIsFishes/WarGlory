---
name: edit-hero
description: 创建或编辑英雄身份、等级外形、升级项、技能关联及文档时使用。
---

# 编辑英雄

负责身份、成长和升级项；具体单位归[单位](../edit-unit/SKILL.md)，技能定义归[技能](../edit-unit-ability/SKILL.md)。

| 配置 | 职责 |
| --- | --- |
| `Assets/Resources/Crown/Data/CrownHeroCsvData.csv` | 独立身份：Id、UnitId、Faction、NameKey、TitleKey、DescriptionKey、PortraitKey、UpgradeIds |
| [单位配置](../edit-unit/implementation.md) | 实际单位、基础属性/攻击、Hero标签、初始SkillIds和SP |
| [升级项](upgrades.md) | 独立升级CSV、选项归属/顺序、前置/互斥、点数及Task |
| [技能配置](../edit-unit-ability/tasks-and-csv.md) | 独立技能CSV，天生能力与升级解锁分开 |
| [等级外形](appearances.md) | 各级不同外形及模型选择，不在身份表虚构外形数组 |
| `Assets/Resources/Crown/Data/CrownHeroProgression.asset` | 共享等级、经验、升级点和成长 |

Id与UnitId不同，例如ELLIOTT关联REP-ELLIOTT；同一单位不可登记多个身份，须有Hero标签且支持英雄阵营。UpgradeIds分号分隔、不重复；招募约束以ValidateCatalog为准。身份胸像与等级模型预览分开维护。

链路：英雄身份关联单位，生成时初始化成长、初始升级和技能并选择模型。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownHeroRules.cs`的Definition / Initialize / ValidateCatalog。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownEconomyRules.cs`的AddUnit。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownUnitModelRules.cs`的Select。

## 英雄文档

英雄作为特殊单位，创建或编辑时须同步维护[单位文档](../edit-unit/SKILL.md#单位文档)，仍存于`AutoDoc/Project/Units/<faction>/<unit-id>.md`（按阵营分目录），不另建重复的英雄文档。保留单位通用章节，并作以下扩展：

| 章节 | 英雄特有内容 |
| --- | --- |
| 2. 英雄定位（替代“单位定位”） | 战场职责、强弱项及成长方向，不写详细属性表 |
| 3. 外观与武装 → 每一级外形 | 逐级列出等级、外形差异、模型/VisualId及预览资源引用；剧本共享与比例要求见[等级外形](appearances.md)，动画章节引用同一套剧本 |
| 10. 升级项（新增） | 名称、升级ID、效果、点数、前置/互斥及授予技能的关联；实际配置规则见[升级项](upgrades.md) |

天生技能、可获得技能沿用单位通用章节；升级项授予的技能在“可获得技能”中注明来源升级ID，升级项章节交叉引用，避免重复说明。只记录已核实的当前配置。

## 描述文本

编写或修改英雄升级项、天生或可获得技能的玩家效果描述时，读取共用的[效果描述文本规则与当前例子](../edit-unit-ability/description-text.md)。

## 专项审计

- 身份/单位关联、阵营及招募约束有效，各级外形覆盖且选择唯一。
- 升级前置、互斥、点数与实例隔离正确，预设和购买一致。
- 成长、已学项与模型组合恢复后正确；英雄文档通用与专属章节齐全，技能和动画检查引用各自skill。
