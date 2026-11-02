# 玩家实体与疆域

## 1. 核心数据来源

### 1.1 Component

`CrownBattleComponent` 是对局级 singleton，`Players` 以玩家槽位 ID 索引独立 ECS Entity；`State.Territory` 保存全局逐格玩家归属。`CrownTerritoryState.CellOwners` 按地图行排列，`OwnerAt` 查询坐标；非负值是玩家槽位，负值表示中立或没有影响覆盖。疆域按玩家计算，同阵营及同队玩家也不合并。

每个启用槽位拥有以下组件；关闭槽不创建 Entity，败退玩家保留身份与结果数据直到退出对局。

| Component | 当前数据职责 |
| --- | --- |
| CrownPlayerInfoComponent | 玩家槽位、身份、角色配置 ID、控制方式、阵营、队伍、颜色、己方回合与统计 |
| CrownPlayerEconomyComponent | 库存、收入、据点收益来源及已提交资源通知 |
| CrownPlayerProgressionComponent | 永久属性来源、单位加成容量、已完成科技、研究与属性缓存 |
| CrownPlayerAiComponent | 开局作弊标记、发展计划、军事行动、编制和独立规划随机状态 |
| CrownPlayerIntelComponent | 该玩家已有的观察者情报 |
| CrownPlayerUnitsComponent | 该玩家存活单位的只读索引，引用正式池化单位 |
| CrownPlayerTerritoryComponent | 该玩家疆域单元格的只读列表与 Changed 通知 |

`CrownArmyState` 按 `Info/Economy/Progression/Ai` 聚合规则数据；组件的 `Data` 引用同一份记录。规则、AI 和 UI 使用这些分组，独立规则模拟与表现快照可以保留相同的数据结构而不创建 Entity。组件和聚合记录之间没有字段拷贝同步，也没有旧字段转发层。单位列表、全局疆域和个人疆域是从正式单位、据点状态维护的索引及派生结果。

`CrownBattleState.SettlementChanges` 发布属权与繁荣度语义事件，`TerritoryInitialized` 发布首次完整初始化。`UnitChanges` 沿原通知提供出生、死亡、撤离和视野更新。

### 1.2 Csv和ScriptableObject配置项

活动地图来自 `CrownMapCatalogData`，据点的锚点、成员格和总部标记参与范围计算。玩家角色、控制、阵营和队伍来自正式 StartupData；本模块不增加配置表。

`CrownFactionCsvData` 的地表配置只参与外观。按阵营求和的 `CrownFactionInfluence` 与玩家疆域分别保存，沿用既有地表与森林的视觉语义。

## 2. 逻辑驱动

### 2.1 System

沿用 `CrownBattleSystem` 与现有规则推进据点结算和单位生命周期。没有逐帧疆域 System。

#### 2.1.1 重要的System顺序依赖

Stage 先分配对局容器，再挂载 listeners，随后完成地图与角色初始化。规则提交属权和繁荣度之后同步派发事件，listener 在通知消费者之前完成全局格子与所有玩家列表更新；疆域计算不读取或推进战斗随机数。

### 2.2 StageListener

`CrownTerritoryListener` 监听初始化与据点变化，调用共享影响范围计算并维护玩家疆域。影响贡献由范围与最近占地距离决定；同玩家据点叠加，同分比较最近据点，完全相同时按玩家槽位稳定排序。中立据点独立参与竞争，未知情报不参与。

视野通知只刷新阵营外观的观察者投影；未发生已知属权、繁荣度或阵营输入变化时复用结果。该投影不修改全局实际玩家疆域。

`CrownPlayerUnitsListener` 监听原有出生、死亡和移除通知。出生在正式集合加入后索引，死亡与撤离在回池前移除引用；初始单位由实体初始化时一次建立索引。

### 2.3 关联Task启动入口

当前无。玩家已有 AI、科技与技能 Task 继续使用原入口，只迁移其读取的数据分组。

### 2.4 调用链路梳理

据点结算经 `CrownSettlementChanges.Set` 一次提交属权与繁荣度，再由 `CrownTerritoryListener` 调用 `CrownTerritoryRules` 更新全局与各玩家索引。所有运行时属权和繁荣度写入走该入口；无变化不派发事件。

表现帧在 `CrownPresentation.KnowledgeFrame.Read` 复制当时的疆域与外观投影，后续实际属权变化不污染既有帧。`CrownFactionTerrainLayout.Update` 只消费已计算外观；静态地图预览在构建时计算。没有 Stage 的隔离 Editor 检查在修改输入后显式调用同一个计算入口。

退出时 Stage 先解绑监听和 UI，再移除对局 singleton。组件回收使疆域、资源和对局通知失效，通过 `EcsApi` 销毁所有玩家 Entity，个人索引清空，随后释放正式池化单位与表现资源。框架的 StageListener 卸载同时归还其池化消息监听对象，清除捕获引用。

## 3. 所属GameStage

`CrownBattleStage` 通过 `AllocateBattle` 提前创建稳定容器；`InitializeBattle` 仍在晚期加载完成原有地图、配置、单位与首次回合初始化，再创建玩家 Entity 并发布初始化事件，之后才准备地图显示。对局重开重新创建实体和派生数据，退出按 Stage 生命周期清理。当前没有战斗存档继续入口。
