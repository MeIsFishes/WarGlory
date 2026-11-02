# CrownSkillFlyingHammer

## 1. Task图集概览

入口图：CrownSkillFlyingHammer

入口配置为 `Assets/Resources/Crown/Task/CrownSkillFlyingHammer.json`。绑定 TaskContextCrownSkill；外部施放格确定单位目标，TargetTask 留空使用默认目标。先订阅本次整体死亡回调，再执行公共攻击。动画和投射物由关联攻击档案及原事件链驱动，图结束时监听退订，资源与最终死亡回收由技能流程处理。死亡回调在攻击结果确定后、效果图回收前运行。标准攻击事件链见 [CrownCombat](CrownCombat.md)。

## 2. 入口图与关联图

### 入口图：CrownSkillFlyingHammer

- json 路径：`Assets/Resources/Crown/Task/CrownSkillFlyingHammer.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownSkill。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Sequence（BbxCommon.TaskNodeSequence）；Listen（HighLevelWar.TaskOnceCrownListenCombatEvent）；Attack（HighLevelWar.TaskOnceCrownSkillAttack）。
- 字段来源摘要：Listen.Event <- Value.DeathsSettled；Listen.EffectTask <- Value.CrownWillKillSp；Listen.EffectBlackboard <- Blackboard.CallbackBlackboard。
- Blackboard 来源摘要：CallbackBlackboard 由当前阶段对应的 CSV 黑板注入；回调图由监听节点转发。

### 关联图：CrownAttackGroup

- json 路径：`Assets/Resources/Crown/Task/CrownAttackGroup.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownAttack。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Attack（HighLevelWar.TaskOnceCrownAttack）。
- 字段来源摘要：无自定义节点字段，使用 Context 输入。
- Blackboard 来源摘要：未读取 Blackboard。

### 关联图：CrownWillKillSp

- json 路径：`Assets/Resources/Crown/Task/CrownWillKillSp.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownBuff。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Choose（BbxCommon.TaskNodeSelector）；Reward（HighLevelWar.TaskOnceCrownKillReward）；Tag（HighLevelWar.TaskConditionCrownUnitTags）；Skip（BbxCommon.TaskNodeSequence）。
- 字段来源摘要：Reward.Operation <- Value.SelfHeal；Reward.SelfRestoreSp <- Blackboard.SelfRestoreSp；Tag.Unit <- Context.Unit；Tag.Tags <- Value.HeroHammerKillSp；Tag.Match <- Value.All。
- Blackboard 来源摘要：SelfRestoreSp 由当前阶段对应的 CSV 黑板注入；回调图由监听节点转发。
