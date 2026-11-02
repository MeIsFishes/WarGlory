## 1. Task图集概览

入口图：CrownAttributeSourceSet

配置：`Assets/Resources/Crown/Task/CrownAttributeSourceSet.json`。绑定 `HighLevelWar.TaskContextCrownAttributeSourceSet`。表达一名玩家的限定来源范围原子替换或撤回，校验通过后按最终属性投影更新现存单位，且不补即时生命、护盾或行动次数。没有关联分支，完成一次替换即结束；错误输入抛出异常且不提交来源修改。

该配置已存在并通过即时运行开发检查；当前未接入建筑完成、升级或拆除的正式游戏调用入口，不代表建筑玩法已完成。

## 2. 入口图与关联图

### 入口图：CrownAttributeSourceSet

- json 路径：`Assets/Resources/Crown/Task/CrownAttributeSourceSet.json`
- 驱动类型：行为树。
- 图内职责：原子替换限定前缀下的持续属性来源集，保留范围外来源。
- 节点摘要：`Root`（`TaskBtRoot`）驱动唯一子节点；`Replace`（`HighLevelWar.TaskOnceCrownAttributeSourceSet`）执行最终来源集替换。
- 字段来源摘要：节点无可配置字段；业务输入借用绑定 Context 的 `State`、`Player`、`SourcePrefix`、`Sources`，由外部运行输入提供。
- Blackboard来源摘要：未读取 Blackboard。
- 可能打开的关联图：无。
