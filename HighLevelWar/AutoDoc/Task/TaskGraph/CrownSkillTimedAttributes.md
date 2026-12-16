## 1. Task图集概览

入口图：CrownSkillTimedAttributes

入口配置为`Assets/Resources/Crown/Task/CrownSkillTimedAttributes.json`，绑定`TaskContextCrownSkill`。技能效果阶段为自身或选定友方登记限时属性。狂信作用于自身，圣水作用于另一名选定友军。成功只标记效果已生效，SP及行动仍由原技能入口提交。自身模式拒绝正在持续的同来源，圣水可刷新同来源并在施法方回合开始时到期。效果图即时结束。

## 2. 入口图与关联图

### 入口图：CrownSkillTimedAttributes

- json路径：`Assets/Resources/Crown/Task/CrownSkillTimedAttributes.json`。
- 驱动类型：行为树。
- 图内职责：登记限时标准属性来源。
- 节点摘要：Root单入口调用`TaskOnceCrownSkillTimedAttributes`，无多父复用节点。
- 字段来源摘要：持续回合从同名Blackboard字段读取，施法单位/技能/状态由绑定Context提供。
- Blackboard来源摘要：技能CSV的独立EffectBlackboard注入`DurationOwnTurns`及标准`Changes/RollRules/IncomingRollRules`等属性来源参数。狂信提供攻击投骰来源。圣水通过 ApplyToSelectedFriendly、ExpireAtCasterTurnStart 和 MagicalDamageReduction 绑定目标、到期时机及魔法减伤。
- 可能打开的关联图：无。施放范围由技能查询阶段独立复用`CrownSkillCastCells`的Instant模式；到期由原回合事件处理，不启动等待图。

### 入口图：CrownSkillTimedWeaponAttributes

- json路径：Assets/Resources/Crown/Task/CrownSkillTimedWeaponAttributes.json；行为树，绑定TaskContextCrownSkill。
- 结构：Root → Sequence → Apply、Weapon，两个节点均为TaskOnceCrownSkillTimedAttributes；同步依次登记，不共用节点实例。
- 字段来源摘要：两节点DurationOwnTurns读取同名Blackboard；Weapon.InputPrefix固定为Weapon，Apply沿空前缀。
- Blackboard来源摘要：robinhood-aim的EffectBlackboard提供Changes以及WeaponChanges、WeaponAttackAllTags、WeaponRollRules。移动修正使用普通来源，武器射程及对盾优势使用独立远程筛选来源，避免射程影响近战。
- 关联图：无；同期限来源由原Buff回合事件撤回。状态模型匹配普通前缀的技能Buff。
- 暗夜祝福的 EffectBlackboard 提供 StatusIcon、TargetOverlay、Changes、DurationOwnTurns、ApplyToSelectedFriendly 和 ExpireAtCasterTurnStart。
