# 兵种标签效果

## 1. Task图集概览

入口图：CrownTagFlying。

配置位于 `Assets/Resources/Crown/Task/CrownTagFlying.json`，绑定 `TaskContextCrownTagEffect`。图为单位标签投影附加无视地形能力，立即成功结束；不持有单位、状态或跨帧订阅。全部标签图成功后，能力集合发布到单位属性投影 `TagFlags`。

## 2. 入口图与关联图

### 入口图：CrownTagFlying

- json路径：`Assets/Resources/Crown/Task/CrownTagFlying.json`。
- 驱动类型：行为树。
- 图内职责：附加 `IgnoreTerrain`。
- 节点摘要：Root驱动ApplyFlag，分别为TaskBtRoot和TaskOnceCrownUnitFlag。
- 字段来源摘要：Flags为固定值IgnoreTerrain。
- Blackboard来源摘要：不使用Blackboard。
- 可能打开的关联图：无。
