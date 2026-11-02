## 1. 节点声明

TaskOnceCrownFrontScore；HighLevelWar.TaskOnceCrownFrontScore。

## 2. 节点功能

对每个战线候选累加一个事实指标乘配置权重的分数。只评分，不应用目标；无候选仍成功。

## 3. 字段列表

- Metric，ECrownFrontMetric；不可空，默认Food。Food/Gold为据点收入价值，Headquarters为主城标志，Distance为地形移动路程，EnemyPower/FriendlyPower为观察敌军与己方支援生命护盾量，Defense为林地或丘陵支点，NarrowPassage为通路狭窄程度，Unknown为未确认归属，Contested为双方均可影响目标。
- Weight，double；不可空，默认0；正值偏好，负值惩罚，0不改变评分。
