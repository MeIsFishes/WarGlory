## 1. 节点声明

类名：TaskOnceCrownArmyPosture。全名：HighLevelWar.TaskOnceCrownArmyPosture。

## 2. 节点功能

将外部条件和评分分支已经选定的全军态势写入军队规划状态，不在节点内部判断应当进攻还是防守。有效 AI 上下文中返回成功。

## 3. 字段列表

- `Posture`，`ECrownArmyPosture`，全军态势；不可空，默认 Expansion；Expansion 扩张、Offensive 攻势、Defensive 守势、Emergency 紧急状态。
