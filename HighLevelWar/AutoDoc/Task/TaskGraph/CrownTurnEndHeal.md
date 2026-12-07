# CrownTurnEndHeal

## 1. Task图集概览

入口图：CrownTurnEndHeal

配置位于 Assets/Resources/Crown/Task/CrownTurnEndHeal.json，绑定 TaskContextCrownBuff。沙漠之舟在所属回合结束时给固定范围内的友军与自身恢复生命，同一事件去重。

## 2. 入口图与关联图

### 入口图：CrownTurnEndHeal

- json 路径 `Assets/Resources/Crown/Task/CrownTurnEndHeal.json`。
- 驱动类型为行为树。
- 节点摘要为 Root → TaskOnceCrownTechnologyEffect。
- 字段来源为 Operation 为 TurnEndHeal。
- 运行输入由下列配置提供。Amount、Range 来自技能 CSV，来源和回合事件由 CrownPassiveDamage 提供。
- 同步结束，无关联图。
