# TaskOnceCrownAttackSourceFactors

## 1. 节点声明

类名：`TaskOnceCrownAttackSourceFactors`；全名：`HighLevelWar.TaskOnceCrownAttackSourceFactors`；基类：`TaskOnceBase`。

## 2. 节点功能

读取攻击者有效输出规则和目标有效输入规则，转为相同结构的优势/劣势因素；保存来源ID及可本地化的科技、升级或技能名称键，skill:前缀映射技能名称。不直接结算伤害，不修改属性来源。Data为空失败。

来源声明可含TargetHpBelowPercent，透传至同一攻击因素；0无生命限制，1～100为本次攻击目标当前生命严格低于该百分比。节点不把条件固化为永久结果，实际每击及目标预览使用各自生命事实匹配，未知生命不触发。标签/地形筛选与生命条件分别保留。

## 3. 字段列表

- Data，CrownAttackData，不可空，默认null；借用的攻击数据。
- LocKey，string，默认null；追加来源因素时必填的本地化模板键，来源名称作为参数。
