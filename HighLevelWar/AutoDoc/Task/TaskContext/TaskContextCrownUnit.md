# TaskContextCrownUnit

## 1. TaskContext声明
TaskContextCrownUnit；HighLevelWar.TaskContextCrownUnit。

## 2. 使用场景
一次单单位行动选择，由CrownAiSystem创建并finally回池；默认AiSharedCommonUnitBehavior及角色＋兵种专属图绑定本Context。没有配置字段，战略任务直接借用Unit.Strategy，不另存副本。

## 3. 字段列表

选择角色UnitTask或兵种覆盖图之前，注入该角色CSV的Blackboard。Personality.*可由单位图读取，与Planner评分黑板分开；单单位Context回池时随框架清理，不持久化角色参数副本。
- Planner，TaskContextCrownAi；不可空，默认null；借用本次观察和战局，回收只清引用。
- Unit，CrownUnitState；不可空，默认null；己方活且未行动的当前单位；回收只清引用。
- Candidates，List<CrownUnitActionCandidate>；可空集合，默认空；Plan保存逐目标和逐站位评分完成的Action、Priority、Score和UsefulAttack，包含正式可达路径。UsefulAttack标记普通攻击或散射。
- SelectedIndex，int；可空，默认-1；非负时为候选索引；树失败为-1。Plan 保留通过正式校验的 B* 行动路径；可达格查询只提供候选集合，不使用其父链冒充最终路径。图只输出分数与站位资格，不能伪造路径。
