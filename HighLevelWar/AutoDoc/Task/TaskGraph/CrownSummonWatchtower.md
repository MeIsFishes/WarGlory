# 瞭望塔自动攻击

## 1. Task图集概览

入口图：CrownSummonWatchtower

配置Assets/Resources/Crown/Task/CrownSummonWatchtower.json，绑定TaskContextCrownSummon。己方回合开始，从可见合法敌人随机选一个并执行召唤配置当前武器的一组正式攻击；无目标安全成功，同步结束。

## 2. 入口图与关联图

### 入口图：CrownSummonWatchtower

- 驱动类型：行为树；json路径同上。
- 图内职责：统一选择敌人与调用正式攻击，不按武器ID复制分支。
- 节点摘要：Root→Sequence→TaskOnceCrownSummonTarget、TaskOnceCrownSummonAttack，均单入口。
- 字段来源摘要：目标节点不配ExpectedAttackId，State、Unit及当前武器AttackId由宿主提供，目标节点写Target，攻击节点交给正式攻击组。
- Blackboard来源摘要：无图内黑板输入。
- 关联图：无；载荷构建和动作表现沿正式攻击配置各自的Task入口。
