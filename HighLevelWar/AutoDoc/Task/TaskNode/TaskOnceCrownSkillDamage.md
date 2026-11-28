# TaskOnceCrownSkillDamage

## 1. 节点声明

TaskOnceCrownSkillDamage；HighLevelWar.TaskOnceCrownSkillDamage。

## 2. 节点功能

验证或提交一个攻击载荷命中、只抽样载荷、固定效果伤害；复用SkillImpact、RollDamage和ApplyEffectDamage，不内置冲锋、地形或反伤条件。将本次结果写入可选浮点黑板键，供算术节点继续计算。Validate不改状态，其余模式拒绝预览Context；实际命中或固定伤害作用于存活目标时设置Resolved，费用与最终死亡回收仍由技能入口统一处理。

## 3. 字段列表

- Mode，ECrownSkillDamageMode，可空，默认Validate。Validate只校验输入及攻击引用；Impact执行指定攻击载荷；Roll仅抽样施放者载荷、乘Scale并向下取整，不命中单位；Fixed提交向下取整后的固定伤害。无效枚举报错。
- AttackId，string，施放者拥有的攻击载荷；条件可空，Fixed不使用，其他模式须可构建当前攻击档案，默认null。
- TargetId，double，目标ID；可空，默认-1表示施放者；其他值须int32整数，Impact/Fixed目标不存在失败，已死亡目标不重复出伤。
- SourceId，double，Fixed来源单位ID；可空，默认-1表示无来源，非负整数时读取来源所属玩家；只用于Fixed归属，不替换Impact施放者。
- Scale，double，载荷倍率；可空，默认1，非负有限，零有效，负数报错；Fixed不使用倍率但仍校验参数。
- Amount，double，Fixed固定伤害；可空，默认0，非负有限，零有效，负数报错；Validate亦校验，允许在提交前验证后续计算用参数。
- OutputKey，string，伤害结果输出键；可空，默认null不输出，非空写double。Impact为共享载荷的已结算伤害，Roll为抽样倍率结果，Fixed为提交量；Validate不写输出。
- `HitType`，`CrownHitType`，命中时的受击表现。可空，默认 `Inherit`，在 Impact 沿用攻击载荷，在 Fixed 使用物理受击。Validate 和 Roll 不播放受击。`Physical` 使用物理受击，`FireLight` 和 `FireHeavy` 为火焰轻重击，`FrostLight` 和 `FrostHeavy` 为冰霜轻重击，`LightningLight` 和 `LightningHeavy` 为闪电轻重击。
