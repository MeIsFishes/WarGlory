# 范围药水

## 1. Task图集概览

入口图：CrownSkillLocalAreaEffects

三种药水从技能表的 EffectTask 启动，绑定 TaskContextCrownSkill。选格阶段单独使用 CrownSkillCrossCells，结算复用配置中的区域几何。

## 2. 入口图与关联图

### 入口图：CrownSkillLocalAreaEffects

- 行为树 `Assets/Resources/Crown/Task/CrownSkillLocalAreaEffects.json` 的 TaskBtRoot 执行 TaskOnceCrownSkillAreaEffects，无关联图。
- CastEffectBlackboard 提供 Shape 和 AreaRadius。按单位完整占地筛选，每个单位结算一次。
- EffectBlackboard 按药水类型提供治疗区间、属性与期限或疲劳标记，Delivery 选择表现。
