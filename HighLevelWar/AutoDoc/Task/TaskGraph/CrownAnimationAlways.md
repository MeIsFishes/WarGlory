# 无条件候选动画筛选

## 1. Task图集概览

入口图：CrownAnimationAlways

配置位于 `Assets/Resources/Crown/Task/CrownAnimationAlways.json`，绑定 `TaskContextCrownAnimation`。判断候选是否适合无条件候选，立即返回成功或失败；不播放动画、不抽取随机数、不打开关联图。

## 2. 入口图与关联图

### 入口图：CrownAnimationAlways

- json路径：`Assets/Resources/Crown/Task/CrownAnimationAlways.json`。
- 驱动类型：行为树。
- 图内职责：无条件候选候选的资格判断。
- 节点摘要：TaskBtRoot驱动空TaskNodeSequence并成功。
- 字段来源摘要：无可配置输入。
- Blackboard来源摘要：未读取Blackboard。
- 可能打开的关联图：无。
