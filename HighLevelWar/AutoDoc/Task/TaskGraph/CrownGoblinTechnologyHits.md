# 哥布林科技被动 Task 图集

## 1. Task图集概览

入口图：CrownHitStun / CrownHitBleed / CrownKillRestoreSp / CrownAttackLifesteal

科技授予对应被动，CrownPassiveDamage 监听命中或整体死亡事件并同步打开绑定 TaskContextCrownBuff 的效果。规则负责状态到期、伤害、击杀归属及 SP 上限。

## 2. 入口图与关联图

### 入口图：CrownHitStun

- 路径为 `Assets/Resources/Crown/Task/CrownHitStun.json`，行为树。
- Root → Effect（TaskOnceCrownHitStatus）。Operation 为 StunWithDamage。
- CrownSkillCsvData 的被动黑板提供 AttackIdFilter、Probability、Amount、Turns。监听 DamagePreparing，抽中时将加值和击晕期限交给当前一击。

### 入口图：CrownHitBleed

- 路径为 `Assets/Resources/Crown/Task/CrownHitBleed.json`，行为树。
- Root → Effect（TaskOnceCrownHitStatus）。Operation 为 Bleed。
- 被动黑板提供 AttackIdFilter、Amount、Turns、MaxLayers。读取 DamageCompleted，并将状态交给回合开始处理。

### 入口图：CrownKillRestoreSp

- 路径为 `Assets/Resources/Crown/Task/CrownKillRestoreSp.json`，行为树。
- Root → Effect（TaskOnceCrownKillReward）。Operation 为 SelfHeal，SelfRestoreSp 读取同名被动黑板字段。
- 整体死亡结算按攻击者和敌方死者筛选，同一死者只计一次。

### 入口图：CrownAttackLifesteal

- 路径为 `Assets/Resources/Crown/Task/CrownAttackLifesteal.json`，行为树。
- Root → Heal（TaskOnceCrownAttackLifesteal），绑定 TaskContextCrownBuff。
- 吸血蝙蝠被动经 CrownPassiveDamage 监听 DamageCompleted，配置提供 AttackIdFilter 和 RecoveryPercent。
- 节点按正式命中的实际生命与护盾损失恢复自己，使用命中所属攻击者，独立于本次行动发起者。
