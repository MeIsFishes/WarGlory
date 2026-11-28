# TaskOnceCrownAttack

## 1. 节点声明

类名：`TaskOnceCrownAttack`；全名：`HighLevelWar.TaskOnceCrownAttack`。

## 2. 节点功能

验证并调度主动、反击或散射攻击组。攻击前事件完成后，按攻击CSV的BuildTask构建CrownAttackData；纯构建节点使用独立TaskContextCrownAttackBuild，实际逐击结算由数据Process执行。无效输入失败；有效组按攻击前、逐击及死亡、攻击后顺序执行。每击按实际武器和目标身份累计有效来源的优势/劣势，相同抽一次，优势多抽两次取高，劣势多抽两次取低；先抽原始伤害再加成/护甲/减伤，不改变攻击次数和反击资格。散射各实际目标分别判断。技能输入已经提供 SelectedCells 时直接使用既定格子，不再抽样；该模式的施放距离由外部施放格查询确定，其余主体资格、装填和可见性仍按公共规则处理，随机散射不限制敌友。普通攻击与召唤物输入继续使用原距离与散射抽样规则。每组前后各一次，不递归反击；死亡结果保存值快照。

## 3. 字段列表

- `HitType`，`CrownHitType`，命中时的受击表现。可空，默认 `Inherit`，沿用攻击载荷。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。

随机区域散射对存活且可见的落点占用者结算伤害，无视敌我；空格与多格重复目标记录落空。带PoseSteps的定向姿态序列仍跳过友军。各模式均复用原伤害、护盾、死亡和投射物表现流程。
