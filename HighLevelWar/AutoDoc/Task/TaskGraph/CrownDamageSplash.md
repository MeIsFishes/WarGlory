# 攻击溅射

## 1. Task图集概览

入口图：CrownPassiveDamage

入口配置为`Assets/Resources/Crown/Task/CrownPassiveDamage.json`，绑定`TaskContextCrownPassive`。半猛犸的天生溅射被动沿单位拥有权挂载伤害完成监听；每次有效攻击命中时，以借用的税前伤害调用同步范围伤害图。监听随单位作用域释放，效果图同步成功后回收；无副目标也成功。

## 2. 入口图与关联图

### 入口图：CrownPassiveDamage

- json路径：`Assets/Resources/Crown/Task/CrownPassiveDamage.json`。
- 驱动类型：行为树；BindingContext为`TaskContextCrownPassive`。
- 图内职责：保持单位作用域的伤害事件订阅。
- 节点摘要：Root为`BbxCommon.TaskBtRoot`；Effect为`HighLevelWar.TaskCrownPassiveListener`，Root.Tasks→Effect。
- 字段来源摘要：Effect.Event←Blackboard.Event，Effect.EffectTask←Blackboard.EffectTask。
- Blackboard来源摘要：`CrownSkillCsvData.csv`的`mammoth-splash`行PassiveBlackboard提供DamageCompleted事件、CrownDamageSplash效果键及效果参数；回调独立注入同一技能参数。
- 可能打开的关联图：CrownDamageSplash；其余监听技能复用入口的选择见[CrownPassiveDamage](CrownPassiveDamage.md)。

### 关联图：CrownDamageSplash

- json路径：`Assets/Resources/Crown/Task/CrownDamageSplash.json`。
- 驱动类型：行为树；BindingContext为`TaskContextCrownBuff`。
- 进入条件：被动监听收到DamageCompleted，效果节点进一步检查本单位攻击主体及可溅射税前载荷。
- 图内职责：取主目标占地中离攻击者完整占地最近的单格为中心，按曼哈顿距离筛选副目标；等距按CellAt顺序取首格。复用正式护甲、护盾、生命和延迟死亡结算；主目标、友军与死亡副目标排除，多格目标去重。
- 节点摘要：Root为`BbxCommon.TaskBtRoot`；Effect为`HighLevelWar.TaskOnceCrownDamageSplash`，Root.Tasks→Effect。
- 字段来源摘要：Effect.Radius←Blackboard.Radius，Effect.Multiplier←Blackboard.Multiplier。
- Blackboard来源摘要：技能PassiveBlackboard通过当前回调独立注入；税前值由当前Damage事件借用，不写入长期黑板。
- 后续图：无。伤害准备倍率已经包含在主击基数中，副目标不再抽样伤害或暴击；伤害完成仍可触发既有防御响应。
