# TaskOnceCrownSelectSpellTarget

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSelectSpellTarget`，TaskOnceBase。

## 2. 节点功能

首重取原目标。后续按策略沿用原目标，或以选中格为中心搜寻方形范围内可见的存活单位。按单位抽样。敌方方形每重有放回，友方方形从本次被选次数最低的候选中随机抽样，原目标计入次数。命中的单位写入 SpellTarget。

## 3. 字段列表

- `CastIndex`，int，零基施法序号。
- `Radius`，int，方形边长的一半，中心格另计。
- `TargetMode`，ECrownSpellTargetMode，Same、EnemySquare 或 FriendlySquare。
