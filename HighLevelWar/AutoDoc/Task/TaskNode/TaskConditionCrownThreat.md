## 1. 节点声明

TaskConditionCrownThreat；HighLevelWar.TaskConditionCrownThreat。

## 2. 节点功能

只读当前建筑已经观察到的事实，判断危机条件，不触发扫描、不标记危机。必须存在ThreatBuilding且ThreatObserved为true，否则抛异常，不能依赖条件失败兜底隐藏错误。没有敌军时，零敌我力量不满足严格力量比例条件。整数大数通过decimal交叉乘法比较，避免整数除法截断和long乘法溢出。

## 3. 字段列表

- Condition，ECrownThreatCondition；不可空，默认Invaded；Invaded读取可占领敌军是否踏入建筑，ArrivalWithin为最早到达回合不超过Threshold，HostilePowerAtLeast为敌方生命加护盾总和不低于Threshold，HostileToFriendlyRatioAbove为敌方力量乘100严格大于己方力量乘RatioPercent。
- Threshold，int；可空，默认0，非负；只用于到达或力量下界，负值报错；到达事实int.MaxValue表示观察范围内无法到达，即使Threshold为最大整数也不匹配。
- RatioPercent，int；可空，默认0，非负；比例条件阈值，125表示125%，0表示任何正敌方力量可通过，负值报错。
- Invert，bool；可空，默认false；true反转判断结果，不反转配置错误。
