# 治疗完成事件图集

## 1. Task图集概览

入口图：CrownBuffEvents

配置位于Assets/Resources/Crown/Task/CrownBuffEvents.json，绑定TaskContextCrownBuff。共用同步事件管线，按事件主体所属玩家的已完成科技及目标筛选执行配置响应，反击不借用当前行动方。所有关联效果立即结束；基础图或响应图失败会抛错，不被空分支吞掉。参数来自科技TaskBlackboard，旧FillBlackboard能力开关已移除。基础装填和到期维护仍由固定事件图管理。

## 2. 入口图与关联图

### 入口图：CrownBuffEvents

- json路径：Assets/Resources/Crown/Task/CrownBuffEvents.json。
- 驱动类型：行为树。
- 图内职责：订阅本次攻击前后、治疗、出生、移动完成、己方回合开始/结束事件并同步派发；监听回调先运行基础图，再按已研发科技ResponseTargets和TaskKeys选择响应图。
- 节点摘要：TaskBtRoot_0（BbxCommon.TaskBtRoot）；TaskNodeSequence_1（BbxCommon.TaskNodeSequence）；TaskOnceCrownListenCombatEvent_2（HighLevelWar.TaskOnceCrownListenCombatEvent）；TaskOnceCrownListenCombatEvent_3（HighLevelWar.TaskOnceCrownListenCombatEvent）；TaskOnceCrownDispatchCombatEvent_4（HighLevelWar.TaskOnceCrownDispatchCombatEvent）；TaskOnceCrownListenCombatEvent_5（HighLevelWar.TaskOnceCrownListenCombatEvent）；ListenHeal（HighLevelWar.TaskOnceCrownListenCombatEvent）；ListenSpawn（HighLevelWar.TaskOnceCrownListenCombatEvent）；ListenEnd（HighLevelWar.TaskOnceCrownListenCombatEvent）；ListenMove（HighLevelWar.TaskOnceCrownListenCombatEvent）。
- 字段来源摘要：TaskOnceCrownListenCombatEvent_2.Event ← Value.AttackCompleted；TaskOnceCrownListenCombatEvent_2.EffectTask ← Value.CrownAfterAttack；TaskOnceCrownListenCombatEvent_3.Event ← Value.OwnTurnStarted；TaskOnceCrownListenCombatEvent_3.EffectTask ← Value.CrownExpireBuffs；TaskOnceCrownListenCombatEvent_5.Event ← Value.AttackStarted；TaskOnceCrownListenCombatEvent_5.EffectTask ← Value.CrownBeforeAttack；ListenHeal.Event ← Value.HealCompleted；ListenHeal.EffectTask ← Value.CrownAfterHeal；ListenSpawn.Event ← Value.UnitSpawned；ListenSpawn.EffectTask ← Value.CrownAfterSpawn；ListenEnd.Event ← Value.OwnTurnEnded；ListenEnd.EffectTask ← Value.CrownAtOwnTurnEnd；ListenMove.Event ← Value.MoveCompleted；ListenMove.EffectTask ← Value.CrownAfterMove。
- Blackboard来源摘要：本图不直接读取Blackboard。
- 可能打开的关联图：基础监听图及匹配的CSV事件响应图，见下列关联项。

### 关联图：CrownBeforeAttack

- json路径：Assets/Resources/Crown/Task/CrownBeforeAttack.json。
- 驱动类型：行为树。
- 图内职责：攻击前基础空序列；科技破甲在随后配置响应中执行。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Effects（BbxCommon.TaskNodeSequence）。
- 字段来源摘要：无节点配置字段。
- Blackboard来源摘要：本图不直接读取Blackboard。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownAfterAttack

- json路径：Assets/Resources/Crown/Task/CrownAfterAttack.json。
- 驱动类型：行为树。
- 图内职责：仅施加基础装填；炼金及立即装填通过后续配置响应执行。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Apply（HighLevelWar.TaskOnceCrownBuff）。
- 字段来源摘要：Apply.Operation ← Value.ApplyReload；Apply.Kind ← Value.AttackBlocked；Apply.Turns ← Value.1。
- Blackboard来源摘要：本图不直接读取Blackboard。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownAfterHeal

- json路径：Assets/Resources/Crown/Task/CrownAfterHeal.json。
- 驱动类型：行为树。
- 图内职责：治疗完成基础空序列；附带治疗由随后配置响应执行。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Effects（BbxCommon.TaskNodeSequence）。
- 字段来源摘要：无节点配置字段。
- Blackboard来源摘要：本图不直接读取Blackboard。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownAfterSpawn

- json路径：Assets/Resources/Crown/Task/CrownAfterSpawn.json。
- 驱动类型：行为树。
- 图内职责：出生基础空序列；出生奖励由随后配置响应执行。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Effects（BbxCommon.TaskNodeSequence）。
- 字段来源摘要：无节点配置字段。
- Blackboard来源摘要：本图不直接读取Blackboard。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownExpireBuffs

- json路径：Assets/Resources/Crown/Task/CrownExpireBuffs.json。
- 驱动类型：行为树。
- 图内职责：仅移除到期禁攻，不处理强行军。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Effects（BbxCommon.TaskNodeSequence）；Effect（HighLevelWar.TaskOnceCrownBuff）。
- 字段来源摘要：Effect.Operation ← Value.Expire；Effect.Kind ← Value.AttackBlocked；Effect.Turns ← Value.1。
- Blackboard来源摘要：本图不读取黑板。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownAtOwnTurnEnd

- json路径：Assets/Resources/Crown/Task/CrownAtOwnTurnEnd.json。
- 驱动类型：行为树。
- 图内职责：清理出生移动、已到期破甲及本期延期基础伤害，不要求当前仍持有施加能力。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；ConsumeSpawn（HighLevelWar.TaskOnceCrownTechnologyEffect）；Effects（BbxCommon.TaskNodeSequence）；ExpireArmor（HighLevelWar.TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：ConsumeSpawn.Operation ← Value.ConsumeSpawnMovement；ExpireArmor.Operation ← Value.ExpireArmorShred；ScheduledDamage（HighLevelWar.TaskOnceCrownBuff）追加在原序列末尾，Operation ← Value.ExpireScheduled。
- Blackboard来源摘要：本图不直接读取Blackboard。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownTechAlchemy

- json路径：Assets/Resources/Crown/Task/CrownTechAlchemy.json。
- 驱动类型：行为树。
- 图内职责：按死亡值记录给击杀方黄金，同一目标去重。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Apply（HighLevelWar.TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：Apply.Operation ← Value.RewardDeaths。
- Blackboard来源摘要：科技TaskBlackboard的Crown.AlchemyAmount及目标筛选；死亡记录来自事件输入。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownTechSpawnMovement

- json路径：Assets/Resources/Crown/Task/CrownTechSpawnMovement.json。
- 驱动类型：行为树。
- 图内职责：为新生适用单位登记移动来源及双Buff，到期为首个可行动己方回合末，移动及受阻不消费。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Apply（HighLevelWar.TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：Apply.Operation ← Value.ApplySpawnMovement。
- Blackboard来源摘要：目标筛选由科技TaskBlackboard注入；出生奖励数值通过UnitModifiers图读取Amount。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownTechHealingSplash

- json路径：Assets/Resources/Crown/Task/CrownTechHealingSplash.json。
- 驱动类型：行为树。
- 图内职责：使用主治疗原始抽样给范围内其他合法友军附带治疗，不递归派发事件。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Apply（HighLevelWar.TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：Apply.Operation ← Value.HealingSplash。
- Blackboard来源摘要：科技TaskBlackboard的Crown.HealingSplashMultiplier、Crown.HealingSplashRange及目标筛选。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。

### 关联图：CrownTechArmorShred

- json路径：Assets/Resources/Crown/Task/CrownTechArmorShred.json。
- 驱动类型：行为树。
- 图内职责：攻击伤害前施加可独立到期的破甲层。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Apply（HighLevelWar.TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：Apply.Operation ← Value.ApplyArmorShred。
- Blackboard来源摘要：科技TaskBlackboard的Crown.ArmorShredAmount、Crown.ArmorShredTurns及目标筛选。
- 后续图：无图内后续调用；监听回调可以继续执行其他匹配响应。



### 关联图：CrownAfterMove

- json路径：Assets/Resources/Crown/Task/CrownAfterMove.json。
- 驱动类型：行为树。
- 进入条件：MoveCompleted，整段移动结算后实际位置改变；中途受阻且有位移也派发。
- 图内职责：空基础序列，移动不消耗强行军；后续支持全局MoveCompleted科技响应。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（BbxCommon.TaskNodeSequence，空）。
- 字段来源摘要：无字段。
- Blackboard来源摘要：本图不读取Blackboard；后续CSV响应由科技绑定注入。
- 后续图：匹配的CSV响应图。

### 关联图：CrownTechRestoreSp

- json路径：Assets/Resources/Crown/Task/CrownTechRestoreSp.json。
- 驱动类型：行为树。
- 进入条件：HealCompleted且施治者匹配已完成科技的单位筛选。
- 图内职责：恢复主目标SP，仅有技能时恢复，实际增加生成反馈。
- 节点摘要：Root（TaskBtRoot）→ Restore（TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：Operation ← Value.RestoreSp。
- Blackboard来源摘要：科技TaskBlackboard提供SpRestored（Int）。
- 后续图：无；不会递归生成治疗回调。
