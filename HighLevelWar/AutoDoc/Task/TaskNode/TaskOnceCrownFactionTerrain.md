# TaskOnceCrownFactionTerrain

## 1. 节点声明

TaskOnceCrownFactionTerrain，HighLevelWar.TaskOnceCrownFactionTerrain。

## 2. 节点功能

设置施放玩家当前全局技能的阵营地形变体。设置后立即成功，棋盘独立播放扩散。多项效果共存时显示最近施放且仍有地形效果的来源，清除只撤销当前来源。操作不改变地格归属与通行规则。

## 3. 字段列表

- StateKey，string，可空，默认 null。空值清除本来源，非空时必须匹配施放阵营的 Variants.Key 且技能有持续期。未知键或缺少持续期会报配置错误。
- LockUnitOrdersDuringTransition，bool，可空，默认 false。设为 true 时，该来源切入与撤销的传播期间暂停单位操作，允许滑动地图。传播结束或跳过时解除。
