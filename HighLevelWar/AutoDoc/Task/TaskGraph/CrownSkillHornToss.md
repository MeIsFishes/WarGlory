# 巨角轴对称抛投

## 1. Task图集概览

入口图CrownSkillHornCells与CrownSkillHornToss，均为BehaviorTree并绑定HighLevelWar.TaskContextCrownSkill。northern-horn-toss的CastCellTask与EffectTask分别调用；两阶段独立黑板，查询只读，效果重验并提交。CrownSkillRules统一付款与攻击行动，CrownUnitChanges.Position同步中断祷告。

## 2. 入口图与关联图

### 入口图：CrownSkillHornCells

- 配置：Assets/Resources/Crown/Task/CrownSkillHornCells.json（由同名.task.setting转换）。
- 结构：Root（BbxCommon.TaskBtRoot）→Execute（HighLevelWar.TaskOnceCrownSkillHornCells）。
- 字段来源：调用者提供 State、Unit、Cell。CastCellBlackboard 提供 AreaWidth、AreaDepth 和 GridColor，悬停、确认与落点复查使用同一抓取区。
- 输出：Cell范围、完整落点HintCells和失败原因；不消耗随机数。

### 入口图：CrownSkillHornToss

- 配置：Assets/Resources/Crown/Task/CrownSkillHornToss.json（由同名.task.setting转换）。
- 结构：Root→Execute（HighLevelWar.TaskOnceCrownSkillHornToss）。
- 字段来源：TossImpactAttackId从独立EffectBlackboard注入Northern_HalfMammoth_HornImpact。
- 副作用：先提交同侧全部目标的位移和位置通知，再逐目标结算 SkillOnly 物理冲击并设置 Resolved。抬角、多人飞行和落地使用同一个范围表现批次。
