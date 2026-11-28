# TaskOnceCrownGroundImpactPlacement

## 1. 节点声明

`HighLevelWar.TaskOnceCrownGroundImpactPlacement` 继承 TaskOnceBase，绑定 TaskContextCrownAnimationEvent。

## 2. 节点功能

在命中动画中同步读取战斗事件格和攻击者朝向，向 PresentationStyle.GroundImpact 提交锚点、格内偏移与水平镜像。朝向优先取事件快照。缺少攻击者、调用者不是命中动画、偏移越界或重复提交时拒绝执行。

## 3. 字段列表

| 字段 | 类型 | 作用 |
| --- | --- | --- |
| HorizontalCells | float | 朝射击方向的格内偏移，单位为格。 |
| DownCells | float | 朝画面下方的格内偏移，单位为格。 |
