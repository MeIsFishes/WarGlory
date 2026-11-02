# 效果描述文本

用于技能、科技和英雄升级项面向玩家的效果描述；英雄传记、称号等身份文本另按其用途编写。

- 默认只陈述与战斗有关的实际效果：影响对象、触发时机、数值变化、持续时间，以及影响施放决策的消耗、冷却和行动占用。先写效果，不写实现过程或普通外观变化。
- 很重要的能力或用途变更可以简短交代，例如火枪塔升级保留“为瞭望塔装配火枪”，让玩家理解武器已经改变；不扩展成枪管、阁楼、材质等美术说明。
- 不在描述中补边界情况，例如“对xxx无效”“不叠加”“不能重复触发”等；这些规则仍由实现和验证保证，需要追溯时记录在技术文档。
- 核心适用对象与触发条件需要保留，例如“攻击装甲单位时”“本人击杀敌军时”；不因省略边界说明而把条件效果写成无条件效果。费用、冷却和行动占用属于核心战斗信息。
- 动态数值沿用当前描述模板与本地化机制，写法见[本地化](../../../private-skills/bbxcommon-localization/SKILL.md)；不在描述中固化可配置数值或另算效果。

## 当前文本例子

以下原文核对自`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`，保留当前占位符；整理示例用于说明规则，不表示本次已改动游戏文本。

| 类别 / 本地化键 | 当前原文 | 写法要点或整理示例 |
| --- | --- | --- |
| 英雄升级：耐力训练 `CROWN_HERO_UPGRADE_ENDURANCE_DESCRIPTION` | 生命上限+{Changes.Hp.Flat}，移动力+{Changes.Move.Flat}。 | 直接陈述战斗属性变化，沿用此写法。 |
| 英雄升级：体质增强 `CROWN_HERO_UPGRADE_CONSTITUTION_DESCRIPTION` | 生命上限+{Changes.Hp.Flat}，本人回合开始恢复{Changes.Regeneration.Flat}生命。 | 保留恢复时机，这是效果的一部分。 |
| 英雄升级：火枪塔 `CROWN_WILL_UPGRADE_MUSKET_DESC` | 为瞭望塔装配火枪，攻击力+{SummonChanges.DamageMin.Flat} ~ {SummonChanges.DamageMax.Flat}，射程+{SummonChanges.MaxRange.Flat} | 武器替换是重要变更，保留“装配火枪”，随后列战斗加成。 |
| 科技：破甲锤 `CROWN_TECH_REPUBLIC_ARMOR_SHRED_DESC` | 战锤兵攻击装甲单位或持盾单位时具有优势。 | 保留受益兵种和优势目标，不追加对其他目标无效的说明。 |
| 主动技能：装填 `CROWN_SKILL_RELOAD_DESC` | 消耗{SpCost}SP，清除装填状态。不占用攻击动作。 | SP和攻击行动关系影响使用决策，属于核心战斗信息，可保留。 |
| 被动技能：战场楷模 `CROWN_HERO_UPGRADE_BATTLE_EXAMPLE_DESCRIPTION` | 本人击杀敌军时，周围{AllyRadius}格内其他友军在各自下一个本人回合伤害+{DamageBonus:0%}；同名效果不叠加。 | 整理为“本人击杀敌军时，周围{AllyRadius}格内其他友军在各自下一个本人回合伤害+{DamageBonus:0%}。”，删除不叠加说明。 |
