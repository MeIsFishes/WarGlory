# TaskOnceCrownDamageSplash

## 1. 节点声明

TaskOnceCrownDamageSplash；HighLevelWar.TaskOnceCrownDamageSplash。

## 2. 节点功能

在所属单位完成一次攻击命中后，以主目标占地中距攻击者完整占地最近的单格为中心，对曼哈顿范围内其他单位施加本击税前伤害的指定比例，各自计算护甲及来源减伤。等距按占地 CellAt 顺序取首格。副目标任一占格进入范围即命中，每个单位每击只结算一次。主目标、攻击者和已死亡单位不作为副目标。默认选择敌军，连环爆炸模式同时选择友军。UseAttackArea 模式按本击借用的方向矩形筛选副目标，逐单位结算近战格挡。附带伤害沿用主击伤害与暴击结果，不递归。连环爆炸即使没有副目标也登记传播中心。

实际受击副目标归入原始攻击轮次；同组连击的多次溅射及主副目标交叉覆盖按单位去重，整轮结束后统一累计疲劳。没有原攻击组关联的独立效果不因此创建攻击轮次；附带伤害仍按既有比例结算，不单独重新抽样。

## 3. 字段列表

- Radius，int，围绕选定中心格的曼哈顿距离上限；不可空，默认0，允许非负数，0只涵盖占据中心格的其他单位，负数拒绝。
- Multiplier，double，主目标本击税前伤害的比例；不可空，默认0无效，必须为有限正数，零、负数、非数及无穷拒绝。
- `HitType`，`CrownHitType`，命中时的受击表现。可空，默认 `Inherit`，沿用主目标命中类型。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。
- `ChainBlast`，技能黑板可选布尔键，默认为 false。开启时纳入友军并登记主击爆炸中心、受阻方向和副目标延迟表现。
- `UseAttackArea`，bool，可选，默认false。开启时读取本击方向矩形，无方向攻击载荷时跳过结算。
- `AttackId`，技能黑板可选字符串，默认空，指定时仅响应相同攻击。
- `BehindPrimary`，技能黑板可选布尔键，默认 false。按攻击者到接触格的主轴选择主目标完整占地后方一格，横纵等距时取横向。
- `FanBehindPrimary`，技能黑板可选布尔键，默认 false。将后方一格向两侧各扩一格，同时开启两种后方模式时取三格。
