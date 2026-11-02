# 整体击杀回复图集

## 1. Task图集概览

入口图：CrownKillRecovery

路径Assets/Resources/Crown/Task/CrownKillRecovery.json，绑定HighLevelWar.TaskContextCrownBuff。对整体死亡结算后仍存活的击杀主体，每个真实非中立敌方死者回复配置生命，截断上限、保留护盾。无合格死者结束成功，不改已经确定的死亡。

## 2. 入口图与关联图

### 入口图：CrownKillRecovery

- json路径：Assets/Resources/Crown/Task/CrownKillRecovery.json。
- 驱动类型：行为树。
- 图内职责：执行整体本人击杀固定回复。
- 节点摘要：Root，BbxCommon.TaskBtRoot，唯一连接Reward；Reward，HighLevelWar.TaskOnceCrownKillReward，一次回复结算。
- 字段来源摘要：Operation←Value.SelfHeal；SelfHeal←Blackboard.SelfHeal。
- Blackboard来源摘要：CrownHeroUpgradeCsvData.csv中ELLIOTT-BATTLE_VIGOR的TaskBlackboard，SelfHeal:Int10。
- 可能打开的关联图：无。
