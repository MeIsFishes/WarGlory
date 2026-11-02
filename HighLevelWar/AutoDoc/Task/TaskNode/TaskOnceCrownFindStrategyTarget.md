## 1. 节点声明

TaskOnceCrownFindStrategyTarget；HighLevelWar.TaskOnceCrownFindStrategyTarget。

## 2. 节点功能

为当前单位准备指定类别的军事目标候选，不修改单位或伙伴的持久任务。前置资格由条件节点判断；无目标时失败，有候选时成功，之后显式应用。搜索开始清空旧候选，候选包含所属单位标识。

## 3. 字段列表

- Branch，ECrownStrategyBranch；不可空，默认Emergency。Emergency取危机基地，Retreat搜安全退却格，ContinueCapture取占领目标，Yield搜腾位格，Guard取基地，Support搜后方支援位置，Keep准备保留任务，Flank搜侧翼和伙伴，Reinforce搜接敌友军，Objective搜可达建筑，Fallback取当前位置，SquadDefense取防守槽位，SquadRally取集结点，SquadGuard取守卫目标，SquadFollow取前排后侧，SquadAdvance取小队目的地。旧SquadAssignment不再执行隐含策略选择。
- Stance，ECrownBattleStance；不可空，默认Hurry；Hurry行进、Cautious谨慎、Hold保持、Aggressive积极。Keep保留原姿态，其余分支包括Fallback和Support均使用配置姿态。
- RouteWaypointSpacing，int；不可空，默认0禁用，负值报错。正值仅用于SquadAdvance，指定所选战线路线航点间的最大路径格间距，并额外保留转角和支点。要求小队FrontId与目标建筑一致，整条路线适合当前单位地形与体型；否则仍准备最终目标而不附加航点。新路线按单位可达成本接入，相同目标和航点序列保留既有WaypointIndex及计时。候选借用Context列表，提交后复制到持久任务；非侧翼航点精确到格完成，最终目标继续使用原占领或攻击半径。
- AnchorRoles，ECrownSquadMemberRole掩码；可空，默认Tank, Assault，仅SquadFollow使用。从同队存活成员中按职责筛选，排除自身，再选距小队目的地最近者作为跟随锚点；平距保留持久Members列表中最先出现者，与SquadMemberShouldFollow采用同一选择规则。空掩码或无匹配成员时失败，未知位报错。不按兵种射程推断职责，后续分支由图配置。
- CandidateTask，string；条件可空，Support/Reinforce/Objective必填，其他忽略；默认null。逐合法单位或非友方建筑候选同步查询资格及评分，失败排除，成功按最高分和稳定ID排序，缺图/不兼容/未同步结束报错。单位候选仅当前己方存活非发起者；子图只可读事实和写本候选分数，不能改发起者、持久任务或其他结果。所有退出路径恢复外层候选作用域。
- ReferenceSource，ECrownTargetReference；条件可空，上述三分支使用，默认Objective；Objective取共同目标锚点，Emergency取危机基地锚点，Self取发起者锚点；对应对象缺失时失败，不隐含换源。该参考格用于子图距离指标，支援落点后排几何仍按原战线方向检查。
- SupportDistance/HealerSupportDistance，int/int；条件可空，仅Support使用，默认2/1；非负，分别限制普通/治疗发起者所搜索的支援落点占地至对象占地的最大距离，不要求发起者当前已在该范围内。零没有相邻合法位置，负数报错。正式可达、可见、占位、危险及后排几何仍需通过；一名候选没有安全落点继续下一名，全部无解失败。
- ArrivalRadius，int；条件可空，仅Reinforce使用，默认2；允许0至8，零精确到格，越界报错；用于可达检查和最终意图到达半径，不替代子图的接近距离资格。

Branch追加：SquadWithdraw取小队支援点并准备撤退，SquadScreen取小队支点并准备守卫，SquadMedical围绕已选医疗对象或支援格寻找安全可达位置，避开本次其他单位已提交的位置；无安全位置时准备原地接应，不重新选择伤员、不结算治疗。


Branch=SquadTemporaryObjective时读取集结队的AssemblyObjective。目标仍为已知中立村庄才成功，准备以建筑锚点为目标、到达半径为零的Capture指派；不改持久主战略点与集结状态。角色成员军事图优先尝试此分支。
