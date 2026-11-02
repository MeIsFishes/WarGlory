## 1. 节点声明

类名：TaskOnceCrownMilitaryPlanning。全名：HighLevelWar.TaskOnceCrownMilitaryPlanning。

## 2. 节点功能

执行一个显式军事阶段，不隐含执行其它阶段。Observe开始本次观察；Refresh维护已有任务；Squads保留编成和小队命令组合调用，FormSquads只编成，SquadOrders只下令；SquadTactics在小队命令完成后按命令CSV运行姿态评分，缓存本己方回合的迎战/避战/消极避战；Members逐单位调度军事指派。Refresh、Squads、Members要求对应前置阶段完成，并拒绝本次观察中重复执行；前置缺失返回失败，非法操作、缺少必要图键或子图失败抛异常。成员调度后恢复当前对象作用域。

## 3. 字段列表

- Operation，ECrownMilitaryPlanning；不可空，默认Invalid并报错；Observe重置本次阶段状态和军事观察，Refresh刷新旧任务，Squads更新编成并运行小队命令，Members运行单位军事指派；FormSquads执行编成，SquadOrders要求编成与DispatchFronts均完成且未下令；SquadTactics要求SquadOrders已完成且本观察尚未执行姿态阶段。
- TaskKey，string；条件可空，默认null；Refresh为逐单位旧任务刷新图，Members为成员军事图，这两种模式不可空；Squads/FormSquads维护现有编成，不再读取选择图键；Observe、SquadOrders和SquadTactics不使用。Refresh按单位ID稳定排序，结束恢复作用域并清除临时距离事实。

Squads或独立SquadOrders逐队调用各自持久化的BehaviorTask；节点不再提供SecondaryTaskKey统一覆盖所有小队。成员图通过当前队的CommandTask调用成员模板，两个键来自编成配置并在创建时写入。


AssemblyObjectives要求SquadOrders完成，TaskKey必须指定逐小队执行的临时目标子图；结束恢复StrategySquad作用域，并按临时目标重新分配专项预算。该阶段安排在SquadTactics之前，使姿态和成员调度读取同一临时目标。
