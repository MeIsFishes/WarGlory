# 冰封禁制

## 1. Task图集概览

入口图：CrownSkillFrostfall

由技能表 EffectTask 同步调用，绑定 TaskContextCrownSkill。

## 2. 入口图与关联图

### 入口图：CrownSkillFrostfall

行为树 `Assets/Resources/Crown/Task/CrownSkillFrostfall.json` 由 TaskBtRoot 执行 TaskOnceCrownFrostfall，无关联图。EffectBlackboard 提供 CountMin、CountMax、ExtraMin、ExtraMax、FreezeChance、FreezeBonus、FreezeOwnTurns 及英雄升级修正键。逐根判定并在战斗事件记录命中结果。
