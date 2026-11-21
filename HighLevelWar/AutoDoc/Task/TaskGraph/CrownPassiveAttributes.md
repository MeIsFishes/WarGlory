# 一次性属性被动图集

## 1. Task图集概览

入口图：CrownPassiveAttributes

配置Assets/Resources/Crown/Task/CrownPassiveAttributes.json，绑定TaskContextCrownPassive。为单位登记当前被动的属性来源后同步结束；描述模式只输出来源。科技完成与出生授予沿CrownTechnologyApply接入，技能身份和单位来源参与存取/复制。

## 2. 入口图与关联图

### 入口图：CrownPassiveAttributes

- json路径：Assets/Resources/Crown/Task/CrownPassiveAttributes.json。
- 驱动类型：行为树。
- 图内职责：一次性登记单位实例来源，来源Id为skill:<技能Id>，名称取技能名称。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownPassiveAttributes）。
- 字段来源摘要：节点无配置字段，Context提供拥有者、技能及描述模式。
- Blackboard来源摘要：CrownSkillCsvData.PassiveBlackboard；Changes为属性变更，RollRules/IncomingRollRules为条件抽样因素，单位与攻击标签筛选沿标准来源语义。
- RollRules格式为`AttackIds:TargetAnyTags:TargetAllTags:TargetExcludedTags:Advantage:Disadvantage[:TargetHpBelowPercent[:TargetFromBehind]]`；旧六段的生命阈值为0，新增第七段0～100，0不限制，正数为严格小于。当前`goblin-bat-ambush`配置`Goblin_Bat_PrimaryAttack::::1:0:50`，单位CSV初始技能授予；声明在初始化时登记，生命事实由每击/反击、预览和AI消费，不在本图监听目标或注册永久半血标记。
- 可选第八段 TargetFromBehind 仅接受0/1，省略为false；1要求具体目标背后事实成立。共和国刺客的 republic-backstab 限定 Republic_Assassin_Daggers，逐击结算与具体目标预览沿相同条件匹配。double-strike 复用空参数入口，仅登记无属性与无抽样规则的空来源，提示身份不改变攻击次数。
- 外部来源：科技CrownTechnologyApply按SkillId授予，已有目标与后续出生目标共用此图；被动可由其他合法授予入口复用。
- 英雄成长与坚韧复用同一入口；技能CSV的LevelChangedTask在每次升级同步运行，使用当前等级与原PassiveBlackboard，按skill身份替换来源，不拆装其他监听。GrowthChanges、UpgradeChanges、LevelChanges、IntervalChanges、ThresholdChanges及其等级参数均由技能CSV提供；Describe只读，FillAddedLimits控制新增生命/护盾上限差。
- 关联图：无；同步成功即结束，不需要配置空监听节点。
