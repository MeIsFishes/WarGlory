## 1. 节点声明

TaskOnceCrownSummonAttack；HighLevelWar.TaskOnceCrownSummonAttack。

## 2. 节点功能

对行为树选中的目标执行召唤物配置攻击，普通或散射均交给正式攻击组。不重复实现伤害、死亡或表现结算；无目标时安全成功。

## 3. 字段列表

- `HitType`，`CrownHitType`，召唤物攻击的受击表现。可空，默认 `Inherit`，沿用攻击载荷。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。
