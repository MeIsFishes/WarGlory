# 冰霜吐息Task图集

## 1. Task图集概览

入口图：CrownSkillFrostBreath

配置路径：`Assets/Resources/Crown/Task/CrownSkillFrostBreath.json`。绑定TaskContextCrownSkill，先共享技能攻击结算，再为本次真实命中者附加冰冻。效果同步结束，由统一技能入口处理费用、行动与冷却。

## 2. 入口图与关联图

### 入口图：CrownSkillFrostBreath

- json路径：`Assets/Resources/Crown/Task/CrownSkillFrostBreath.json`。
- 驱动类型：行为树，TaskBtRoot仅连接一个TaskNodeSequence，顺序节点执行Attack、Freeze。目标子图同样由Root连接唯一Sequence，依次Cells、Targets。
- 图内职责：将既定区域交给TaskOnceCrownSkillAttack；TaskOnceCrownSkillFreezeHits为真实命中存活敌人冻结。
- 节点摘要：Attack共享攻击结算；Freeze桥接标准冻结规则。
- 字段来源摘要：无可配置字段，使用本次技能及目标格输入。
- EffectBlackboard 的 FreezeOwnTurns 决定命中后的冰冻期限。
- 可能打开的关联图：无。范围与目标为调用方独立阶段，分别使用通用子图CrownSkillDirectionalCells与CrownSkillDirectionalTargets，阶段结果不共享黑板。

### 入口图：CrownSkillDirectionalCells

- 行为树 `Assets/Resources/Crown/Task/CrownSkillDirectionalCells.json` 绑定 TaskContextCrownSkill，由施法格查询调用。根执行 TaskOnceCrownSkillCells。
- CastTargetBlackboard 提供 TargetType、MinRange、Range、GridColor、Shape、AreaWidth，AreaDepth 绑定 Range。按选中侧生成候选格与区域，不抽样。

### 入口图：CrownSkillDirectionalTargets

- 行为树 `Assets/Resources/Crown/Task/CrownSkillDirectionalTargets.json` 绑定 TaskContextCrownSkill。目标与预览各自创建上下文，采用相同的 CastTargetBlackboard 初值。
- 根顺序执行 TaskOnceCrownSkillCells 和 TaskOnceCrownSkillTargets。前者字段与施法格图相同，后者 AllCells 为 true，去重提交全部区域格。两张查询图均不启动其他图。
