# 轻攻击或轻治疗动画筛选

## 1. Task图集概览

入口图：CrownAnimationLightAttack

配置位于 `Assets/Resources/Crown/Task/CrownAnimationLightAttack.json`，绑定 `TaskContextCrownAnimation`。判断候选是否适合轻攻击或轻治疗，立即返回成功或失败；不播放动画、不抽取随机数、不打开关联图。

## 2. 入口图与关联图

### 入口图：CrownAnimationLightAttack

- json路径：`Assets/Resources/Crown/Task/CrownAnimationLightAttack.json`。
- 驱动类型：行为树。
- 图内职责：轻攻击或轻治疗候选的资格判断。
- 节点摘要：TaskBtRoot驱动TaskNodeSelector，带TaskConditionCompare进入条件的TaskNodeSequence成功即允许该候选；条件不符则Selector失败。
- 字段来源摘要：LeftValue为Blackboard的Crown.Animation.HeavyAttack，CompareType为固定Equal，RightValue为固定0。
- Blackboard来源摘要：Crown.Animation.HeavyAttack由TaskContextCrownAnimation.SetEvent根据当前表现事件状态写入0或1。
- 可能打开的关联图：无。
