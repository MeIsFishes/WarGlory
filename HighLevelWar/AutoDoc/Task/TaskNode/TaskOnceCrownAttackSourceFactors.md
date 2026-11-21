# TaskOnceCrownAttackSourceFactors

## 1. 节点声明

类名：`TaskOnceCrownAttackSourceFactors`；全名：`HighLevelWar.TaskOnceCrownAttackSourceFactors`；基类：`TaskOnceBase`。

## 2. 节点功能

读取攻击者有效输出规则和目标有效输入规则，转为相同结构的优势/劣势因素；保存来源ID及可本地化的科技、升级或技能名称键，skill:前缀映射技能名称。不直接结算伤害，不修改属性来源。Data为空失败。

来源声明可含TargetHpBelowPercent，透传至同一攻击因素；0无生命限制，1～100为本次攻击目标当前生命严格低于该百分比。节点不把条件固化为永久结果，实际每击及目标预览使用各自生命事实匹配，未知生命不触发。标签/地形筛选与生命条件分别保留。TargetFromBehind 同样作为条件透传，不在节点中读取战局或提前固化；具体目标按攻击数据的背后事实匹配，未知位置不触发。

非治疗攻击还从目标投影读取DodgeAttackRounds及受攻击组计数，处于配置次数窗口内时追加一层可本地化劣势。节点不消费次数；计数在完整攻击组结束后更新，所属回合开始清空。观察快照沿同一条件投射受击规则。

近战/远程首次优势读取攻击者FirstMeleeAdvantage/FirstRangedAdvantage及实例UsedFirstAttackModes；窗口内添加标准优势因素。此节点不消费，真实攻击组完成后独立消费对应机会，预览与治疗不消费；状态不随回合刷新。

## 3. 字段列表

- Data，CrownAttackData，不可空，默认null；借用的攻击数据。
- LocKey，string，默认null；追加来源因素时必填的本地化模板键，来源名称作为参数。
