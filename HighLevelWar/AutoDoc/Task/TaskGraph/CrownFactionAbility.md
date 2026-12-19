# 阵营全局技能与月圆之夜

## 1. Task图集概览

入口图：CrownFactionCastCells

全局技能先以 TaskContextCrownFactionCells 运行 Assets/Resources/Crown/Task/CrownFactionCastCells.json。正式命令复核归属、冷却与目标后，以 TaskContextCrownFactionAbility 执行效果。月圆直接施放，触发狼人形态，暂停据点收入，切换到月夜地表。持续期届满后先施加全军疲劳，再恢复形态、产出及地表。三个阶段分别由技能规则启动，同步结束，图内无跨图调用。

## 2. 入口图与关联图

### 入口图：CrownFactionCastCells

- Assets/Resources/Crown/Task/CrownFactionCastCells.json，行为树。
- Root（TaskBtRoot）调用 Cells（TaskOnceCrownFactionCells）只读查询施放模式与可选目标。
- TargetType 读 CastCellBlackboard 的同名整数。Instant 为 0，Enemy 为 1，Friendly 为 2，Cell 为 3。月圆使用 Instant。

### 关联图：CrownFullMoonStart

- Assets/Resources/Crown/Task/CrownFullMoonStart.json，行为树。月圆施放成功时进入。
- Root（TaskBtRoot）经 Sequence（TaskNodeSequence）依次运行 Model（TaskOnceCrownFactionModelState）、Production（TaskOnceCrownFactionSettlementIncome）和 Terrain（TaskOnceCrownFactionTerrain）。
- Model.StateKey 读 EffectBlackboard 的 ModelState，当前为 Wolf。Suppressed 固定为 true，Terrain.StateKey 固定为 FullMoon，Terrain.LockUnitOrdersDuringTransition 固定为 true。该来源的扩散与收缩期间暂停单位操作，地图可滑动。成功命令另由战斗系统执行[狼嚎提示音](CrownPresentationAudio.md)。

### 关联图：CrownFullMoonEnd

- Assets/Resources/Crown/Task/CrownFullMoonEnd.json，行为树。己方回合开始达到结束回合时进入。
- 同样的根和顺序节点依次运行 Fatigue（TaskOnceCrownFactionFatigue）、Cleanup（TaskOnceCrownFactionCleanUnitSources）、Model、Production、Terrain。Model、Production 和 Terrain 类型同起图。
- Model.StateKey 和 Terrain.StateKey 固定为空，Suppressed 固定为 false。EndBlackboard 提供 CleanupSourceIds 和 BypassFatigueImmunity，分别控制撤销来源和疲劳免疫处理。棋盘沿用退出前的来源设置，按当前己方疆域和全部己方存活单位的占格重新计算半径，月色从最远受影响格收回大本营。结束后冷却按原施放回合继续计算。
