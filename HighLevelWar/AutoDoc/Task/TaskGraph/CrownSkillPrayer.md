# 北境祷告

## 1. Task图集概览

入口图：CrownSkillPrayer

配置`Assets/Resources/Crown/Task/CrownSkillPrayer.json`，绑定HighLevelWar.TaskContextCrownSkill，由northern-prayer的EffectTask调用。登记友方单体祷告，成功后由统一技能入口支付费用和占用攻击行动，跨回合状态归单位Channel；失败不标记Resolved。

## 2. 入口图与关联图

### 入口图：CrownSkillPrayer

- json路径：`Assets/Resources/Crown/Task/CrownSkillPrayer.json`。
- 驱动类型：行为树。
- 图内职责：同步登记持续治疗目标。
- 节点摘要：Root（BbxCommon.TaskBtRoot）Tasks连接BeginPrayer（HighLevelWar.TaskOnceCrownPrayer）。
- 字段来源摘要：无节点自定义字段；正式技能调用者提供State、Unit、Target、Skill。
- EffectBlackboard 的 DelayOwnTurns 指定等待的施法者回合数。CastCellBlackboard 的 Range 和关联载荷的有效属性修正共同决定选格、持续距离和提示。
- 可能打开的关联图：无。本图不启动持续等待；CrownChannelAnimation由已有单位表现作用域读取Channel独立挂载。
