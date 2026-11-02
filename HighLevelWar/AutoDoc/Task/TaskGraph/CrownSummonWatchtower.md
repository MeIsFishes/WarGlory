# CrownSummonWatchtower

## 1. Task图集概览

入口图：CrownSummonWatchtower

入口配置：`Assets/Resources/Crown/Task/CrownSummonWatchtower.json`。绑定 `HighLevelWar.TaskContextCrownSummon`。在己方回合开始，从合法可见敌人随机选一个并执行一组正式攻击；无目标安全成功。 根流程同步结束，不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownSummonWatchtower

- json 路径：`Assets/Resources/Crown/Task/CrownSummonWatchtower.json`
- 驱动类型：行为树
- 图内职责：在己方回合开始，从合法可见敌人随机选一个并执行一组正式攻击；无目标安全成功。
- 节点摘要：
  - `Root`：`BbxCommon.TaskBtRoot`；Tasks -> ChooseAttack。
  - `ChooseAttack`：`BbxCommon.TaskNodeSelector`；Tasks -> Arrow, Musket, GreekFire。
  - 三支各为独立`BbxCommon.TaskNodeSequence`，先SelectArrow/SelectMusket/SelectGreekFire（HighLevelWar.TaskOnceCrownSummonTarget），再AttackArrow/AttackMusket/AttackGreekFire（HighLevelWar.TaskOnceCrownSummonAttack）。
- 字段来源摘要：三个Select的ExpectedAttackId分别来自Value.Republic_Will_Watchtower_ArrowShot、Value.Republic_Will_Watchtower_MusketShot、Value.Republic_Will_Watchtower_GreekFireShot。单位与AttackId由宿主读取召唤配置及继承升级映射，不由分支切换；不匹配失败进入下一支，匹配且无目标在本支成功，不尝试其他武器。
- Blackboard来源摘要：未读取 Blackboard；State、Unit、AttackId 来自 CrownSummonRules.OwnTurnStarted，各Select节点写入Target。
- 可能打开的关联图：无。
