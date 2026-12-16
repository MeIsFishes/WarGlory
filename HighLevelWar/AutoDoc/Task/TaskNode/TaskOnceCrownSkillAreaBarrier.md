# TaskOnceCrownSkillAreaBarrier

## 1. 节点声明

HighLevelWar.TaskOnceCrownSkillAreaBarrier，TaskOnceBase。

## 2. 节点功能

具备解除疲劳能力时，仅对确有疲劳的护盾受益者移除疲劳并播放短闪。

此 TaskOnce 节点从 TaskContextCrownSkill 读取施法者、状态及技能配置。按占格距离遍历存活友军并包含自身，基础施加魔法盾，有额度升级时改为全伤害盾。疆域治疗仅对站在施法者领地的受益者触发。

## 3. 字段列表

CastEffectBlackboard 的 Shape、AreaRadius 控制占地筛选，Amount 指定额度，BarrierType 指定类别，BarrierModifier 和 TerritoryHealModifier 分别提供强化与疆域治疗修正。
