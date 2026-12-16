# TaskOnceCrownSkillKnighthood

## 1. 节点声明

TaskOnceCrownSkillKnighthood，HighLevelWar.TaskOnceCrownSkillKnighthood。

## 2. 节点功能

为同队、符合指定类别且尚未授勋的目标登记持续属性来源。目标获得基础属性和施法者已学授勋强化。成功时按技能设置为受勋单位排入叠层表现。合法效果设置 Resolved 并同步成功，非法目标同步失败。

## 3. 字段列表

TargetUnitId 来自 CastEffectBlackboard。效果黑板 Changes 指定基础变化，UpgradePrefix 指定升级表参数前缀。相同属性累加固定值和倍率增量。ShareRollRules 和 ShareDefense 为真时分别共享升级的攻击和受击规则，ArmMagic 为真时为双方登记下次魔法攻击。开关省略或为假时不启用。
