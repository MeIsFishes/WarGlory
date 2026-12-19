# 攻击溅射

## 1. Task图集概览

入口图：CrownPassiveDamage

入口配置为`Assets/Resources/Crown/Task/CrownPassiveDamage.json`，绑定`TaskContextCrownPassive`。半猛犸与持剑军士的横扫、持矛军士的贯穿、火枪军士的霰弹扩散和格里兹克融合部队的爆破被动沿单位拥有权挂载伤害完成监听；每次有效攻击命中时，以借用的税前伤害调用同步范围伤害图。监听随单位作用域释放，效果图同步成功后回收；无副目标也成功。

## 2. 入口图与关联图

### 入口图：CrownPassiveDamage

- json路径：`Assets/Resources/Crown/Task/CrownPassiveDamage.json`。
- 驱动类型：行为树；BindingContext为`TaskContextCrownPassive`。
- 图内职责：保持单位作用域的伤害事件订阅。
- 节点摘要：Root为`BbxCommon.TaskBtRoot`；Effect为`HighLevelWar.TaskCrownPassiveListener`，Root.Tasks→Effect。
- 字段来源摘要：Effect.Event←Blackboard.Event，Effect.EffectTask←Blackboard.EffectTask。
- Blackboard来源摘要：`CrownSkillCsvData.csv`的 `blake-pierce`、`werewolf-pierce`、`werewolf-shotgun-spread`、`mammoth-splash`（半猛犸和持剑军士共用）、`grizzik-chain-blast` 和 `grizzik-ranged-splash` 的 PassiveBlackboard提供DamageCompleted事件、CrownDamageSplash效果键及效果参数；回调独立注入同一技能参数。
- 可能打开的关联图：CrownDamageSplash；其余监听技能复用入口的选择见[CrownPassiveDamage](CrownPassiveDamage.md)。

### 关联图：CrownDamageSplash

- json路径：`Assets/Resources/Crown/Task/CrownDamageSplash.json`。
- 驱动类型：行为树；BindingContext为`TaskContextCrownBuff`。
- 进入条件：被动监听收到DamageCompleted，效果节点检查本单位攻击主体、可溅射税前载荷和技能黑板的攻击标签筛选。
- 图内职责：取主目标占地中离攻击者完整占地最近的单格为中心，按曼哈顿距离筛选副目标；等距按CellAt顺序取首格。复用正式护甲、护盾、生命和延迟死亡结算；排除主目标、攻击者和死亡副目标，对多格目标去重。连环爆炸模式涵盖友军。UseAttackArea 改用攻击构建图提供的方向矩形，半猛犸与持剑军士共用 [CrownAttackMammothSweep](CrownAttackMammothSweep.md) 提供矩形，倍率为1。横扫把本击副目标的结果归入主攻击事件，与主目标同时显示伤害。
- 节点摘要：Root为`BbxCommon.TaskBtRoot`；Effect为`HighLevelWar.TaskOnceCrownDamageSplash`，Root.Tasks→Effect。
- 字段来源摘要：Effect.Radius←Blackboard.Radius，Effect.Multiplier←Blackboard.Multiplier，Effect.UseAttackArea←Blackboard.UseAttackArea。
- Blackboard来源摘要：技能PassiveBlackboard通过当前回调独立注入。可选AttackAllTags、AttackAnyTags和AttackExcludedTags沿用共享攻击筛选。哥布林爆破手与爆破弓手使用配置远程标签的`grizzik-ranged-splash`。贯穿用 `BehindPrimary` 选取主目标身后一格。巨弓重箭用 `AttackId` 限定狼形猎弓，`BehindTargetFacing` 选择目标受击前背向的紧邻格，`IncludeAllies` 允许命中友方。霰弹扩散用 `AttackId` 限定霰弹射击，再用 `FanBehindPrimary` 选取主目标身后三格。开启 `ChainBlast` 时登记爆炸中心与受阻方向。税前值由当前 Damage 事件借用。
- 后续图：无。伤害准备倍率已经包含在主击基数中，副目标不再抽样伤害或暴击；伤害完成仍可触发既有防御响应。副目标的表现记录由主击登记为同批结果，普通溅射沿主击时钟播放。连环爆炸的副目标反馈在主击之后独立触发。
