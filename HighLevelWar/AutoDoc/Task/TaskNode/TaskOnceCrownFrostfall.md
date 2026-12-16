# TaskOnceCrownFrostfall

## 1. 节点声明

HighLevelWar.TaskOnceCrownFrostfall，TaskOnceBase。

## 2. 节点功能

TaskOnceCrownFrostfall。读取数量区间、冰冻概率、效果黑板 FreezeOwnTurns 指定的正整数冻结回合数、追加伤害与升级权限，逐根写入战斗事件。角度、外形和目标足迹随事件保留。伤害、护盾和冰冻走正式战斗结算。

## 3. 字段列表

EffectBlackboard 提供 CountMin、CountMax、ExtraMin、ExtraMax、FreezeChance、FreezeBonus、FreezeOwnTurns 及英雄升级修正键。逐根判定并在战斗事件记录命中结果。
