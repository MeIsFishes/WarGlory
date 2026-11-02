# TaskOnceCrownAttackExplanation

## 1. 节点声明

类名：`TaskOnceCrownAttackExplanation`；全名：`HighLevelWar.TaskOnceCrownAttackExplanation`。

## 2. 节点功能

向攻击数据追加本地化说明及提示颜色。只注册说明，不修改攻击数值、护甲策略、优势劣势或目标状态。Data为空、LocKey为空白或Tone非法时失败，否则成功。攻击详情与预览读取同一说明集合。

## 3. 字段列表

- Data，CrownAttackData，不可空，默认null；接收说明的攻击数据。
- LocKey，string，不可空，默认null；完整说明的本地化键，不接受数值效果或格式参数。
- Tone，ECrownAttackExplanationTone，可空，默认Bonus；Bonus为绿色加成说明，Penalty为红色减成说明，Neutral为白色中性说明。
