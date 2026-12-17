# TaskContextCrownUnit

## 1. TaskContext声明
TaskContextCrownUnit；HighLevelWar.TaskContextCrownUnit。

## 2. 使用场景
承载一次单单位行动选择。默认图 AiSharedCommonUnitBehavior、扩展图 AiExpansionUnitBehavior 及角色兵种专属图共用此 Context。扩展图在同次决策内先尝试技能，再按需生成常规行动。战略任务直接借用 Unit.Strategy。

## 3. 字段列表

选择角色UnitTask或兵种覆盖图之前，注入该角色CSV的Blackboard。Personality.*可由单位图读取，与Planner评分黑板分开；单单位Context回池时随框架清理，不持久化角色参数副本。
- Planner，TaskContextCrownAi；不可空，默认null；借用本次观察和战局，回收只清引用。
- Unit，CrownUnitState；不可空，默认null；己方活且未行动的当前单位；回收只清引用。
- Candidates，List<CrownUnitActionCandidate>，不可空，默认空集合。保存选定技能或战术候选的行动、优先级、评分与攻击标记。Skill 失败会清空候选，Combat 可随即写入常规行动。原地等待不进入候选，实际移动保留路径。
- SelectedIndex，int；可空，默认-1；非负时为候选索引；树失败为-1。Plan 保留通过正式校验的 B* 行动路径；可达格查询只提供候选集合，不使用其父链冒充最终路径。图只输出分数与站位资格，不能伪造路径。
