# TaskOnceCrownAiBranch

## 1. 节点声明
TaskOnceCrownAiBranch；HighLevelWar.TaskOnceCrownAiBranch。

## 2. 节点功能
尝试一种战棋策略并输出候选命令；可用时成功，否则失败让选择器继续。只规划，不结算或预抽随机数。敌方依据通用属性/能力，标签可为空且不参与评分。

## 3. 字段列表
- Branch，CrownAiBranch；不可空，默认Deploy。Deploy部署已完成订单；Command使用指挥能力；Tactical评估攻击/治疗/占领/散射；Construction评估升级/生产；Movement选择带路径的移动；EndTurn结束回合。未定义枚举值失败。
