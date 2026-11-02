## 1. 节点声明

TaskOnceCrownMilitaryObjective；HighLevelWar.TaskOnceCrownMilitaryObjective。

## 2. 节点功能

从指定来源选取本次军队共同目标。每次先清空旧目标；选定战线无有效目标或最近据点不可达时失败，可由选择器继续其它分支；Clear清空后成功。仅使用观察到的据点归属，不读取隐藏敌军。最近目标以角色初始步兵从基地（无基地则首个友军）出发的地形成本比较，平分按据点ID。

## 3. 字段列表

- Source，ECrownMilitaryObjective；不可空，默认SelectedFront；SelectedFront取已选战线的目标且排除已知友方归属，NearestHostile选最近可达的非已知友方据点，Clear显式无目标；非法枚举报错。
- FrontIndex，int；条件可空，默认0；SelectedFront中为零基战线索引，越界失败；其它来源忽略。负值报错。
