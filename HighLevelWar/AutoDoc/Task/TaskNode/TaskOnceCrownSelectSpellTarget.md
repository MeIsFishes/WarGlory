# TaskOnceCrownSelectSpellTarget

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSelectSpellTarget`，TaskOnceBase。

## 2. 节点功能

首重取原目标。后续按策略沿用原目标，或以选中格为中心搜寻方形范围内的存活单位。按单位抽样。敌方方形每重有放回，友方方形从本次被选次数最低的候选中随机抽样，原目标计入次数。命中的单位写入 SpellTarget。

## 3. 字段列表

- `CastIndex`，int，零基施法序号。
- `Radius`，int，由 RepeatRadius 提供，非负，零表示仅中心格。最大边长为半径的两倍加中心格。
- `TargetMode`，ECrownSpellTargetMode，由 RepeatTargetMode 指定。Same 沿用原目标，EnemySquare 选敌军，FriendlySquare 选友军。
