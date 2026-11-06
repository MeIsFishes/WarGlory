## 1. Task图集概览

入口图：CrownSkillTimedAttributes

入口配置为`Assets/Resources/Crown/Task/CrownSkillTimedAttributes.json`，绑定`TaskContextCrownSkill`。技能效果阶段将标准属性来源施加给自身，并配对保存所属回合期限；当前调用方为`northern-fanaticism`。成功只标记效果已生效，SP及行动仍由原技能入口提交。效果持续期间拒绝相同来源，回合末沿原Buff事件撤回；效果图即时结束。

## 2. 入口图与关联图

### 入口图：CrownSkillTimedAttributes

- json路径：`Assets/Resources/Crown/Task/CrownSkillTimedAttributes.json`。
- 驱动类型：行为树。
- 图内职责：登记自身限时标准属性来源。
- 节点摘要：Root单入口调用`TaskOnceCrownSkillTimedAttributes`，无多父复用节点。
- 字段来源摘要：持续回合从同名Blackboard字段读取，施法单位/技能/状态由绑定Context提供。
- Blackboard来源摘要：技能CSV的独立EffectBlackboard注入`DurationOwnTurns`及标准`Changes/RollRules/IncomingRollRules`等属性来源参数。狂信使用2个窗口与1层攻击优势，排除治疗攻击。
- 可能打开的关联图：无。施放范围由技能查询阶段独立复用`CrownSkillCastCells`的Instant模式；到期由原回合事件处理，不启动等待图。
