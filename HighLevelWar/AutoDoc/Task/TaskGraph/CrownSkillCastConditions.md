# 技能施放条件

## 1. Task图集概览

入口图：CrownSkillRequireWounded、CrownSkillRequireSpentAction、CrownSkillFindUnits。

技能表的 CastConditionTask 启动对应行为树，绑定 TaskContextCrownSkill。当前用于判定卡尔的受伤、行动消耗及风车剑舞附近有无可见敌军。任务同步返回资格，范围预览独立读取施放格图。

## 2. 入口图与关联图

### 入口图：CrownSkillRequireWounded

- JSON 路径为 `Assets/Resources/Crown/Task/CrownSkillRequireWounded.json`。
- 采用行为树，根节点的 Tasks 连接 `HighLevelWar.TaskOnceCrownRequireWounded`。
- 检查施法者存活且当前生命值低于有效上限，满足时成功，其余情况失败。
- 节点使用当前施法者，未读取黑板。
- 无关联图。

### 入口图：CrownSkillRequireSpentAction

- JSON 路径为 `Assets/Resources/Crown/Task/CrownSkillRequireSpentAction.json`。
- 采用行为树，根节点的 Tasks 连接 `HighLevelWar.TaskOnceCrownRequireSpentAction`。
- 检查施法者本回合是否已经移动、消耗移动点或使用攻击行动，满足任一条件即成功。
- 节点使用当前施法者，未读取黑板。
- 无关联图。

### 入口图：CrownSkillFindUnits

- JSON 路径为 `Assets/Resources/Crown/Task/CrownSkillFindUnits.json`。
- 采用行为树，根节点的 Tasks 连接 `HighLevelWar.TaskOnceCrownFindUnits`。
- 检索欧氏半径内的存活单位，按候选占地离中心最近的单元格计算距离。半径 1 包含四个正交相邻格，半径 1.5 另外包含四个对角格。匹配数量达到门槛时成功，否则返回无有效目标。每个单位只计一次。
- 节点字段从同名黑板键绑定，施放条件入口由 CastConditionBlackboard 注入。
- 无关联图。
