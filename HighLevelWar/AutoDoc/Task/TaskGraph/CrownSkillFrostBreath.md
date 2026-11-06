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
- Blackboard来源摘要：未读取Blackboard。
- 可能打开的关联图：无。范围与目标为调用方独立阶段，分别使用通用子图CrownSkillDirectionalCells与CrownSkillDirectionalTargets，阶段结果不共享黑板。
