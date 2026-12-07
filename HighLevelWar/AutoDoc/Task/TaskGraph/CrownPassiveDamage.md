# CrownPassiveDamage

## 1. Task图集概览

入口图：CrownPassiveDamage

配置`Assets/Resources/Crown/Task/CrownPassiveDamage.json`，绑定TaskContextCrownPassive；单位作用域逐伤害监听，由卡尔、半猛犸、吸血蝙蝠及沙漠游牧民的毒素等监听被动调用。

沙漠之舟由同一监听节点接收 OwnTurnEnded，再执行 CrownTurnEndHeal。重叠范围共用本次事件的来源与目标去重。

## 2. 入口图与关联图

### 入口图：CrownPassiveDamage

- 驱动类型：行为树，Root.Tasks→Effect（HighLevelWar.TaskCrownPassiveListener）。
- 字段来源摘要：Effect.Event与Effect.EffectTask来自技能黑板，效果图参数由各技能被动黑板独立注入。毒素用可选 AdditionalEvent 额外监听 DamagePreparing。
- Blackboard来源摘要：技能CastCell/Target/Effect/Passive各自的独立CSV黑板，未复用前阶段隐含参数。
- 关联图：CrownDamageCritical、CrownDamageShield、CrownDamageSplash、CrownAttackLifesteal、CrownHitPoison 或 CrownSurviveLethalHit，均同步TaskContextCrownBuff，按技能参数选择；伤害输入只在回调借用。

### 关联图 CrownHitPoison

- json 路径为 `Assets/Resources/Crown/Task/CrownHitPoison.json`，绑定 TaskContextCrownBuff。
- 行为树 Root → ApplyPoison。节点 TaskOnceCrownHitStatus 的 Operation 固定为 Poison。
- DamageCompleted 对实际命中且仍存活的敌人施毒。DamagePreparing 对近战攻击持有者的敌人反施，按攻击组的受击者去重。
- Amount、Turns、MaxLayers 来自同一个被动黑板。

### 关联图 CrownSurviveLethalHit

行为树绑定 TaskContextCrownBuff。Root → Sequence → RetainHealth → QueueImpact。技能黑板提供 MinimumHp、RecoveryTurns 和 PresentationTask。受击者在两类护盾吸收后仍面临致死净损失时派发 LethalDamagePending；监听者就绪时限制本击损失并写入自己的技能冷却。只有本次回调成功保命且属于实际结算时才在命中记录登记表现图。伤害区间预测沿同一效果图运行，独立保存推演中的冷却。

### 关联图 CrownHolyFoolImpact

行为树绑定 TaskContextCrownAnimationEvent。命中记录携带的 ImpactTask 在实际命中时间被播放一次。Root → Sequence → GoldLight（TaskOnceCrownShader）→ HolySound（TaskOnceFrameAnimationSound）。图中配置金光材质、宽高、竖向偏移、播放时长和战斗音效键。
