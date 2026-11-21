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

活动地图来自 `CrownMapCatalogData`，据点的锚点、成员格和总部标记参与范围计算。玩家角色、控制、阵营和队伍来自正式 StartupData；本模块不增加配置表。`CrownPresentationData` 提供疆域转化时长、占领旗下落时长、高度及落地音效资源键。

`CrownFactionCsvData` 的地表配置只参与外观。`CrownFactionInfluence.PlayerCells` 复用疆域竞争规则，按实际状态或观察者已知据点按玩家独立计算；`Cells` 由获胜玩家映射到阵营，仅负责选择共享素材。同阵营玩家不合并贡献。派生投影保存据点玩家身份、繁荣度、逐格玩家归属、玩家影响强度与阵营映射，随已提交知识帧复制。

## 2. 逻辑驱动

### 2.1 System

沿用 `CrownBattleSystem` 与现有规则推进据点结算和单位生命周期。没有逐帧疆域 System。

#### 2.1.1 重要的System顺序依赖

Stage 先分配对局容器，再挂载 listeners，随后完成地图与角色初始化。规则提交属权和繁荣度之后同步派发事件，listener 先合并据点最大影响范围内的脏格。播放列表全部结束时，先结算脏格和玩家索引，再通知消费者；疆域计算不读取或推进战斗随机数。

### 2.2 StageListener

`CrownTerritoryListener` 在初始化时全量计算；据点归属与繁荣度变化时只标记按最近占地距离计算的最大影响范围，重叠格去重。它额外监听 `CrownBattleComponent.PresentationCompleted`，在全部播放轨道结束后批量结算脏格，并仅增删发生归属变化的玩家疆域格。影响贡献由范围与最近占地距离决定；同玩家据点叠加，同分比较最近据点，完全相同时按玩家槽位稳定排序。中立据点独立参与竞争，未知情报不参与。

视野通知只处理阵营外观的观察者投影；存在未提交的据点变化时先累积观察者脏格，纯视野变化可直接局部刷新。未发生已知属权、繁荣度或阵营输入变化时复用结果。该投影不修改全局实际玩家疆域。

`CrownPlayerUnitsListener` 监听原有出生、死亡和移除通知。出生在正式集合加入后索引，死亡与撤离在回池前移除引用；初始单位由实体初始化时一次建立索引。

### 2.3 关联Task启动入口

当前无。玩家已有 AI、科技与技能 Task 继续使用原入口，只迁移其读取的数据分组。

### 2.4 调用链路梳理

`CrownTerritoryRules.ResolveEndTurnHazards` 在非伤害来源阵营的回合末，先按实际疆域收集受害单位：单位必须与该格疆域拥有者满足 `CrownTeamRules.IsEnemy`，且所属玩家阵营不同于伤害来源阵营。占地任一格满足即可，同一来源每单位仅结算一次；先固定受害集合，再通过 `CrownCombatRules.ApplyLifeLoss` 和原资源批处理统一提交、回收死亡单位。疆域生命流失绕过护盾，不触发普通受击反应。

`CrownPresentation` 将连续疆域伤害及其死亡日志视为同一批，在同次表现推进中应用所有生命快照，共享反馈时钟并在批末回收。`CrownBoardController` 同时绘制各可见受害者；`CrownUnitController.Animate` 沿已有 HitFlash 和 UnitDye 的白色轮廓 shader 通道乘蓝色，结束或复用时清除，不创建单位专用材质或额外表现轨道。致死单位沿重受击配置同步渐隐；跳过仍只消费已提交事件。

据点结算经 `CrownSettlementChanges.Set` 发布变化，由 `CrownTerritoryListener` 标记待结算区域；播放结束经 `CrownTerritoryRules.FlushDirty` 只重算选中的单元格，每格仍统计所有据点的贡献与原有平局规则。所有运行时属权和繁荣度写入走原入口；无变化不派发事件。

占领演出在旗帜落地时调用 `CrownTerritoryListener.Flush(battle, settlement)`，立即结算传入据点的最大影响范围，并移除该区域已有脏标记，保留其他待结算区域。表现快照同时局部提交对应范围。正常播放只发布一次 `CaptureFlagLanded`；跳过播放直接提交终态并抑制落地音效。

表现帧在 `CrownPresentation.KnowledgeFrame.Read` 复制已提交的疆域与外观投影，切换知识帧时延续当前已播放疆域，避免旧帧覆盖已发生的占领转化。`CrownFactionTerrainLayout.Update` 比较已提交外观，普通转化按新拥有者最近据点中心向外渐变，占领转化使用被占领据点中心。距离按CrownPresentation.TerritoryStepCells划分半格圈层，圈序取距离除圈宽的向下取整；同圈共享起点并在TerritoryStepSeconds内整体渐显，再开始下一圈。TerritoryStepSeconds由原TerritorySecondsPerCell乘圈宽得到，TransitionRemainingSeconds使用同一圈序及圈时长计算，避免占领队列提前推进。中途再次变化从当前显示权重衔接；观察者迷雾切换直接显示其已知结果。战场整图地表的原生 SpriteRenderer 由 `CrownBoardController` 绑定到同一份运行时地形材质。整图渐变开始时保留当前显示的地表缓存，并一次生成目标地表；玩家交界由独立影响力连续插值，地表布局持有分组浮点影响场，在格内形成分明、可转向的轮廓；动画期间同时按单元格阵营权重及边界权重推导外扩进度，只混合两端缓存，未到达进度的位置保留原纹理。中途再次变化先保存当前混合画面，再生成新目标，避免回退到默认地表。结束或跳过后直接使用已生成的目标缓存，并归还临时源缓存；树林仍随已提交外观更新模板。静态预览不播放转化。没有 Stage 的隔离 Editor 检查继续显式调用全量计算入口。

退出时 Stage 先解绑监听和 UI，再移除对局 singleton。组件回收使疆域、资源和对局通知失效，通过 `EcsApi` 销毁所有玩家 Entity，个人索引清空，随后释放正式池化单位与表现资源。框架的 StageListener 卸载同时归还其池化消息监听对象，清除捕获引用。

## 3. 所属GameStage

`CrownBattleStage` 通过 `AllocateBattle` 提前创建稳定容器；`InitializeBattle` 仍在晚期加载完成原有地图、配置、单位与首次回合初始化，再创建玩家 Entity 并发布初始化事件，之后才准备地图显示。对局重开重新创建实体和派生数据，退出按 Stage 生命周期清理。每场对局按新局配置初始化。



