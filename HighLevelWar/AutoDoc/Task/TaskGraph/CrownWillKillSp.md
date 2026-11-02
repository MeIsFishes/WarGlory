# CrownWillKillSp

## 1. Task图集概览

入口图：CrownWillKillSp

入口配置为 `Assets/Resources/Crown/Task/CrownWillKillSp.json`。绑定 TaskContextCrownBuff，由飞锤效果图的局部死亡监听调用。选择器先检查事件主体是否具备 HeroHammerKillSp 标签，符合时复用 TaskOnceCrownKillReward 按本人真实敌方击杀恢复SP；不符合时通过空序列成功跳过。升级只授予标签，本图不再由升级 DeathsSettled 响应直接调用。无关联图。

## 2. 入口图与关联图

### 入口图：CrownWillKillSp

- json 路径：`Assets/Resources/Crown/Task/CrownWillKillSp.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownBuff。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Choose（BbxCommon.TaskNodeSelector）；Reward（HighLevelWar.TaskOnceCrownKillReward）；Tag（HighLevelWar.TaskConditionCrownUnitTags）；Skip（BbxCommon.TaskNodeSequence）。
- 字段来源摘要：Reward.Operation <- Value.SelfHeal；Reward.SelfRestoreSp <- Blackboard.SelfRestoreSp；Tag.Unit <- Context.Unit；Tag.Tags <- Value.HeroHammerKillSp；Tag.Match <- Value.All。
- Blackboard 来源摘要：SelfRestoreSp 由当前阶段对应的 CSV 黑板注入；回调图由监听节点转发。
