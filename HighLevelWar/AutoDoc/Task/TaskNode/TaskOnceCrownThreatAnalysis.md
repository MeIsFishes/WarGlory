## 1. 节点声明

TaskOnceCrownThreatAnalysis；HighLevelWar.TaskOnceCrownThreatAnalysis。

## 2. 节点功能

执行建筑危机分析的单个阶段，不在节点内选择“是否危机”。Scan遍历当前拥有的建筑并同步调用指定子图；Observe收集当前建筑事实；Mark提交图选定的优先级；SelectHome从标记的大本营中选择一个响应目标。无匹配目标时清空旧目标并成功。节点只改本次Context，不改资源、编成或持久单位任务。

Scan不自动Observe/Mark/SelectHome。开始清空结果、名单及建筑通行/安全缓存；逐建筑清理事实；所有子图成功后ThreatsReady=true。空建筑集合正常成功。子图失败或异常会清除部分结果，并在finally清理当前建筑和事实。禁止嵌套扫描。SelectHome要求军事观察和扫描完成，按最大Priority、建筑ID字典序稳定平局选择，忽略村庄标记，但不删除它们。

Observe只读取可见敌军和己方活军。Invaded表示具有占领能力的已观察敌军占地与建筑任一单元格相交；每敌军只计一次。Arrival复用建筑施工风险查询的地形到达回合（当前到达记为至少1回合，观察范围沿用现有施工查询）；不采用其supported布尔结论。双方力量为配置几何范围内的当前生命加护盾总和，非战斗胜负预测。Mark要求事实有效，同建筑重复标记保留最高优先级。

## 3. 字段列表

- Operation，ECrownThreatAnalysis；不可空，默认Invalid并报错；Scan/Observe/Mark/SelectHome语义如上。
- TaskKey，string；条件可空，默认null；Scan必需的当前建筑评估图，其它阶段忽略。
- Turns，int；可空，默认0，允许非负；Observe调用现有建筑到达查询的评估回合参数，其它阶段忽略；负值报错。
- EnemyReachBonus，int；可空，默认0，非负；Observe敌军占地到建筑锚点距离最多为敌军移动力加此值时计入敌方力量。
- FriendlyReachBonus，int；可空，默认0，非负；Observe己方单位锚点到建筑锚点距离最多为移动力加此值时计入己方力量。
- Priority，int；可空，默认0，非负；Mark提交的危机优先级，0仍是有效标记，负值报错。
