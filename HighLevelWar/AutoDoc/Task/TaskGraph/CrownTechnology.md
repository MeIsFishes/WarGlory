# CrownTechnology

## 1. Task图集概览

入口图：CrownTechnologyApply

运行配置Assets/Resources/Crown/Task/CrownTechnologyApply.json，绑定TaskContextCrownTechnology。按模式描述、登记永久属性来源，完成及出生模式可按SkillId和受益单位筛选赋予技能，描述模式不赋予技能。 同步成功返回结果，非法输入失败或抛错。配置源为同名.task.setting，经官方转换生成json/editor.json。

## 2. 入口图与关联图

### 入口图：CrownTechnologyApply

- json路径：Assets/Resources/Crown/Task/CrownTechnologyApply.json。
- 驱动类型：行为树。
- 图内职责：按模式描述、登记永久属性来源，完成及出生模式可按SkillId和受益单位筛选赋予技能，描述模式不赋予技能。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownTechnology）。
- 字段来源摘要：无可配置节点字段；运行输入提供来源ID、名称与模式。
- Blackboard来源摘要：调用方注入TaskBlackboard。AllTags、AnyTags、ExcludedTags、UnitId、ExcludedUnitId、AnyUnitIds控制受益单位筛选；AttackAllTags、AttackAnyTags、AttackExcludedTags（string，缺键或空值不限制）提供攻击标签的全部、任意、排除筛选；使用竖线分隔ECrownAttackTag，未知标签报错。AddedTags（string，缺键或空值不增加标签）提供以竖线分隔的ECrownUnitTag；Changes、VisualId、PortraitOverride提供属性与表现修正；SkillId提供要赋予的技能ID，留空不赋予，未知ID失败。RollRules（string，缺键或空值无规则）提供条件伤害抽样修正。
- 可能打开的关联图：SkillId指向被动时由技能授予入口初始化对应PassiveTask；科技优势被动使用CrownPassiveAttributes。Describe只获取其来源声明，不授予技能或修改单位。

RollRules为六段`AttackIds:TargetAnyTags:TargetAllTags:TargetExcludedTags:Advantage:Disadvantage`，规则用`/`分隔，攻击ID和标签各用`|`分隔。空攻击集合适用来源受益单位的全部武器；空目标集合不限制。层数为非负整数且一条规则至少有一种正层数；未知攻击/标签、重复规则及非法段数报错。目标Any同时匹配多个身份只贡献一次，All与Excluded相交非法。此输入构造可复制的条件来源；Describe不匹配当前敌人、不抽随机。原节点无新增图字段，图配置不变。

Changes支持AntiFlying、AntiArcher、AntiArcherOrMage、AntiMage及Regeneration、SpMax、SpRecovery。数值来源在具体攻击查询时按攻击标签筛选，不能登记为整个单位所有武器的加成。攻击筛选只允许攻击属性和RollRules，生命、护甲、移动、费用和外观仍按单位身份处理。RollRules同时满足来源攻击筛选与其AttackIds。淬火各档使用AttackAllTags=Melee|Physical；锥头箭各档使用Ranged|Physical；步兵护甲排除骑兵及野兽，骑兵护甲匹配骑兵或野兽；塔盾通过AddedTags=ShieldBearer赋予弩民兵持盾身份；宫廷法师使用AttackAllTags=Magical。俯冲用AntiArcherOrMage对Archer|Crossbow|Mage目标集合计一次。弩车配置Crossbow，相关科技不再单列弩车ID。抗魔训练保留AntiMage，来源减伤通过IncomingDamage按本次攻击标签查询。工业行会AnyTags=Crossbow|Firearm；炼金事件配置AttackAllTags=Magical。轮耕仍由GlobalIncome与CrownGlobalIncome处理。
- 配置的 IncludedModelIds 和 ExcludedModelIds 对当前外观生效，InitialSp 只在首次研究时补给已有单位。
