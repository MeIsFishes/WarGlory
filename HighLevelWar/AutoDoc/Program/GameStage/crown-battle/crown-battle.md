# CrownBattleStage

## 1. 该GameStage所代表的逻辑含义

一局方格策略对局的状态、规则调度与战场UI生命周期。CrownBattleComponent 持有对局聚合状态、全局玩家疆域与玩家 Entity 索引，各玩家的分组数据由对应组件共享持有。

## 2. 系统中与哪些GameStage组合

与CrownBaseStage共同启用；Base提供Crown配置组、前端状态、音乐和页面输入。框架的Game Engine Stage自动保留。

## 3. 在何时加载、卸载

HighLevelWarGameEngine.EnterBattleStageGroup接收CrownBattleStageStartupData，预检结构与地图，创筑新的BattleStage后调用一次StageWrapper.SetActiveGameStage声明完整组合。工厂保存独立快照。

EnterInitialStageGroup卸载对局、保留Base并加载Menu。预检失败保留原组合；加载异常通过引擎OnStageLoadingFailed/OnStageLoadingCompleted回调恢复菜单并显示重试/返回页。RetryLastLoad使用请求快照重新进入。

Editor 的 `Assets/Resources/Editor/UnitAnimationTest.asset` 显示为“帝国vs共和国”，与其他战斗入口使用相同 `CrownBattleStageEntryAsset`、StartupData 和正式战斗组合。它仅通过配置选择地图、控制方式、阵营、队伍、颜色、资源、筑筑等级、单位和科技，没有测试标记或专用初始化分支。当前资产配置双方本地玩家，帝国与共和国在地图下侧平地相邻对阵。双方各部署阵营名册中的全部普通单位与英雄，共享兵种在双方各部署一个。英雄的单位 ID、位置、初始经验和已选升级项均由该列表配置。每个英雄可单独设置 `HeroLevel`，此入口中的英雄开局均为满级，并保留可分配的升级点。编成沿用 `CrownStages.InitializeBattle.InitializeConfiguredUnits` 和 `CrownHeroRules.ApplyStartup` 初始化。

Editor 的 `Assets/Resources/Editor/GoblinVsNorthern.asset` 显示为“哥布林vs北境之民”，复用 `CrownBattleStageEntryAsset` 与正式 `EnterBattleStageGroup`。该入口在 forest-ridges 地图配置双方本地玩家、独立队伍与颜色，关闭迷雾、AI 和地图默认单位及守军，开启 Full Technology，沿用动画测试入口的资源和建筑等级预设。显式单位覆盖哥布林当前兵种与北境之民当前兵种，包含北境仪式单位，并重复配置哥布林大祭司；北境一侧还配置哥布林大祭司作为靠近接触线的敌方单位，单位归属由玩家列表决定。其他兵种各保留独立初始项。所有单位在地图下侧分侧部署，使用正式配置的完整占地避开建筑与其他单位。单位列表仅保存启动输入，由通用初始化流程消费。

战斗入口使用框架 `GameStageWindow` 的 Entries 页编辑。`DrawEntries` 根据窗口高度扣除工具栏与布局间距，为左右面板设置明确的可用高度；入口列表和配置字段分别滚动，右侧标题与 Play/Delete 操作保留在字段滚动区域之外，切换入口时字段滚动位置归零。字段继续复用框架 Inspector 绘制器。

入口启动参数中的 `Faction`、`LastLocalFaction` 和 `LeftFaction` 在启用 Odin 的编辑器中通过 `DrawWithUnity` 使用 Unity 原生枚举下拉，避免调用 Odin 带搜索栏的阵营选择弹窗；字段类型、序列化路径与运行时启动快照保持一致。

## 4. LoadItem项

早期 LoadItem `AllocateBattle` 先创建稳定的对局容器，随后由 Stage 挂载疆域与单位索引 listeners。`InitializeBattle` 完成原有玩家、单位及首次回合初始化后，通过 `CrownPlayerEntities.Initialize` 为每个启用槽位创建独立 Entity，分挂基础信息、经济、成长科技、AI、情报、单位列表与疆域组件；组件与 `CrownArmyState.Info/Economy/Progression/Ai` 引用同一份记录。初始化事件同步生成 `State.Territory` 和个人疆域，再继续准备显示。详见[玩家实体与疆域](../../Gameplay/player-territory/player-territory.md)。

`InitializeBattle` 在活动地图快照确定后、初始单位部署前调用 `CrownNavigationCache.Prepare`，按逻辑版本和内容指纹恢复或生成单元格、移动层、最近可用锚点与据点 G 数据。后续日常查询不触发磁盘读写。`PrepareFrontTopology` 使用同一地图目录中的静态战略连接快照；只有缓存缺失、损坏或失效时才分批生成全有向据点图。加载结束保存生成结果，逆序卸载时保存新增静态层后清除本局引用；单位位置、预留格、当前归属与行军备选不写入文件。

`InitializeConfiguredPlayers` 在每个启用玩家的完整科技预设应用后调用 `CrownSetupRules.ApplyAiCheat`，按角色 CSV 的可选 CheatTask/CheatBlackboard 为 RoleAi 执行一次开局效果；普通玩家跳过。该步骤早于地图及显式单位生成和首次 BeginTurn，日常决策与回合开始不重复调用；标记和永久来源由军队状态保存，重新开始在新状态重新应用。

`InitializeConfiguredPlayers` 为启用槽生成 `CrownArmyState.Info.Identity` 入口快照。本地名称头像来自个人设置，空名称使用本地化玩家槽位名称，缺失头像由 UI 纯黑填充，AI 使用角色配置。身份包含队伍与独立玩家色，不跟随表现帧重建。`PrepareBattleRendering` 同时验证正式横幅 Controller 已由 Battle UI 创建。

Base配置组包含CrownHeroCsvData与CrownHeroUpgradeCsvData，加载后校验英雄单位/攻击/阵营/名册、初级资源和升级预览引用。Battle通过共用CrownEconomyRules.AddUnit创建英雄，不另设英雄生成Stage或ECS生命周期；英雄初始状态和回收清理在原池化实体链完成。战斗UI正式导出数据包含CrownHeroPreview和动态Roster/Upgrade卡的预加载关系。

首个LateLoadItem为CrownStages.InitializeBattle。DataApi配置可用后，从StageData读取工厂快照并验证地图。新局按Players槽位初始化独立控制、阵营、颜色、队伍、资源和Intel；活动地图投影剔除关闭槽的筑筑与单位并保留中立内容，随后在同一个InitializeBattle.Load中调用CrownTerrainAdapter.Build，并将布局保存在CrownBattleComponent.Terrain，适配器同时按村庄和大本营模板路径点生成内部及邻格连接道路，再初始化筑筑、守军和初始单位，再执行一次BeginTurn。对局统一校验启动配置，控制方式、迷雾与AI参数来自启动快照。

所有战斗使用相同的配置初始化流程。`Startup.SpawnMapUnits` 决定是否包含地图原始单位与守军；每个 `Players` 元素的 `Units` List 额外声明该玩家单位。每项 `CrownUnitStartupData` 包含 `UnitId`、左下占格坐标 `X/Y`（地图 Y 向下递增，占地向右与向上延伸）、初始 `Hp/Shield`。列表允许重复兵种或为空，按声明顺序精确生成，不自动选兵种、替换阵营或寻找站位。属性由 DataApi 按 ID 解析。结构校验拒绝缺失 ID、负坐标、非法生命护盾及关闭玩家携带单位；数据就绪后检查 ID、地图边界、地形、完整单位占地与筑筑占用，并指出列表索引。当前测试入口为飞龙和飞马预留互不重叠的横向占地，坐标仍保存左下锚格。通过 `CrownEconomyRules.AddUnit` 创筑池化单位；生命和护盾的负哨兵值表示正式属性上限，显式值按上限钳制。之后执行正式 `BeginTurn`，当前玩家的护盾、回复、资源结算与动作状态按正常回合规则结算。

玩家的 `InitialFood/InitialGold` 覆盖规则配置的初始资源；`BuildingTier` 覆盖该玩家拥有筑筑的等级。负哨兵值表示保留标准资源或地图筑筑等级。控制方式、迷雾和AI沿用启动配置，本地玩家自动切换控制权。`CrownBattleState.InitialPlayers` 仅保存独立的初始化来源快照；重新开始通过 `PlayersFromState` 复制初始列表及资源、筑筑覆盖项，不把战场移动、损失或当前资源反向写进入口。

入口提供英文 `Full Technology`（`FullTechnology`）勾选，当前动画测试资产默认开启。构筑回调将选择复制到启动快照；运行状态与重新开始保留此选择。开启时，每个启用玩家在生成单位前通过 `CrownTechnologyRules.InitializeCompletedTechnology` 登记自身阵营的全部非占位科技。该方法与正式研发完成共用配置校验、Task 响应、永久属性、已完成科技列表与缓存刷新；正常研发仍检查阵营。新单位按已完成科技 ID 应用生成响应。统一的 CrownRulesVerification.Run 在 Edit Mode 读取此入口，复用配置初始化公开方法执行正向规则烟测；只使用入口显式单位，研发场景单独关闭预先完成科技。结果按场景记录 PASS 或 SKIP，不进行重开快照往返或固定兵种数量断言。

第二个 LateLoadItem 为 `CrownStages.PrepareFrontTopology`。它复用正式导航，优先读取通过版本和内容校验的静态连接；缓存未命中时，以活动地图完整占地分批构建各战略移动配置的全有向据点对和派生邻接关系，全部完成后才继续。规则模拟调用同一拓扑初始化，并与 Stage 共用地图兵员初始化入口。失败或卸载清除本局结果，归属变化刷新观察者前线及其派生行军路线缓存，静态据点拓扑保持复用。第三个 LateLoadItem 为 CrownStages.PrepareBattleRendering。它通过 UiApi 取得正式 CrownBoardController，调用 PrepareForStageLoad 完成棋格/筑筑创筑、资源加载、材质与纹理绑定、初始外观和 Canvas 网格刷新。CrownBoardRenderPreparation 将实际 Graphic 的 CanvasRenderer 网格、materialForRendering 与纹理绘制到临时 RenderTexture，并同步回读等待 GPU 完成后才返回。Editor 期间临时关闭异步 Shader 编译并在 finally 恢复；临时纹理与渲染状态同样成对清理。缺少 Board、地形、有效绘制网格或可用 Shader 会使加载失败，进入既有失败处理。框架在加载项完成并跨帧之后才关闭 loading，首次 UI Update 不再承担开局构筑。

CrownBattleSystem、CrownAiSystem 和 CrownProjectileSystem 在 StageGroupReady 前休眠，避免加载项之间推进战局；Board 在此期间也不推进逐帧表现。加载就绪后的页面重新显示继续使用既有 UI 生命周期。

PrepareBattleRendering 实现 IStageAsyncLoad：完成地图构筑后等待单位待机动画和 PrepareSettlementResourcesForStageLoad。聚落辅助层收集地图据点模板、施工/拆除及升级轨道，并通过 FrameAnimationResourceScope 持有底层已准备动画；通用层预载 Sprite、事件 Task 和节点字段引用的固定/随机音效，业务只补完整模型等特有依赖。CrownSettlementRenderPreparation 临时复用正式 CrownSettlementPart 条目，将实际材质与纹理交给 CrownBoardRenderPreparation 同步提交并回读，Close 条目并释放准备作用域。空资源集合不创建预热条目。

GameStage 的早期和晚期加载列表均优先 await IStageAsyncLoad.LoadAsync；普通 IStageLoad 继续调用同步 Load，未改动原注册接口、加载项名称和逆序 Unload。异步期间仍处于同一个具名加载项，完成后才记录该项耗时并进入原 NextFrame。CrownMapEditorStage 的 PrepareMapEditorRendering 也采用此接口，收集当前可用目录模板并使用同一资源与部件预热流程。

Unload 先逆序退出晚期加载项，再解绑 listeners 和 UI，最后由 `AllocateBattle.Unload` 通过 EcsApi 移除 CrownBattleComponent；OnSingletonCollect 使通知失效、销毁玩家 Entity、清空个人索引，释放 Terrain 拓扑纹理及其持有的筑筑道路纹理，再清理命令、临时日志、池化单位与表现快照。适配完成后才发布Changed；Board在Terrain未就绪时不构筑地表。

新局初始化各玩家探索、筑筑观察修订及占领者情报，由正式 BoardRules 筑立共享视野。

单位初态还有HeroLevel、HeroExperience、HeroUpgradeIds，默认1/0/空集合，结构/数据校验检查等级、经验、重复、预算、前置。Startup复制和PlayersFromState深拷贝已学集合；创建沿正式英雄初始化和属性来源，不改基础单位ID。CrownBase原Crown组加载HeroProgression SO及升级CSV并校验关联；没有增加Stage、System注册或进入组合。

## 5. 逻辑项

### 5.1 System列表和简要功能概述

- CrownBattleSystem：推进表现快照、通过正式规则消费命令并发送Changed通知。Presenting阶段丢弃重复排队动作；电脑回合有UiBlockers时等待页面关闭，人类生产确认仍可执行。State未就绪时休眠。
- CrownAiSystem：在正式调度窗口、允许电脑控制、无页面阻挡且没有待执行全局命令时规划并排队；结算期间只比较可安排的单位动作，不重复回合与经济规划；不直接执行规则或修改对方单位。

引擎统一登记InputSystem、CrownAudioSystem、CrownPageInputSystem、CrownBattleSystem、CrownAiSystem、TaskSystem的执行顺序。

### 5.2 StageListener列表和简要功能概述

- `CrownTerritoryListener`：监听初始化、据点属权、繁荣度和观察者情报变化，按玩家角色维护全局与个人疆域，并独立维护原有阵营外观投影。
- `CrownPlayerUnitsListener`：消费出生、死亡和撤离通知，维护各玩家 Entity 的存活单位索引。

### 5.3 可能启用的Task流程和简要功能概述

角色配置 AiFiveLayerDecision，规划独立战略支点和岛间通路，再选择合法发展/生产及单位行动；详见[AI 决策](../../Gameplay/ai-decision/ai-decision.md)。

CrownAiPlanner.Next 通过 TaskApi.RunImmediate 运行角色入口。Context 由 TaskApi 创筑并在完成后回收；结果作为普通命令进入 ECS 队列。配置源为 Assets/Resources/Crown/Task/AiFiveLayerDecision.task.setting。

## 6. 关联UI

回合身份提示使用 [CrownTurnBannerController](../../UI/crown-turn-banner/crown-turn-banner.md)，在现有 Modal 组默认启用。首回合与每次换人均先在固定位置以噪声渐显整条横幅，停留后渐隐，再按原队列播放占领、升本等回合事件；头像与名称保持原位，放大头像由笔刷轮廓裁切，完成后恢复行动。`TurnBannerPending` 在横幅开始前也阻止新指令与 AI 规划，播放期间由UiBlockers保留指令限制，并用TurnBannerUiBlockers单独标记横幅份额；地图导航仅排除这份阻挡，允许拖拽、缩放和平移，其他模态窗口照常阻挡。

Stage使用Crown/UI/CrownBattleUI导出资产及CrownUiScene，包含棋盘、生产、升本、筑筑与单位详情、暂停、设置、确认与结算。页面通过UiBlockers协调战场输入与AI；换回合自然切换，没有接手遮罩或确认按钮。全局加载页由引擎登记。

UI编辑源为Assets/Scenes/UI/CrownBattleUI.unity，由UiSceneExporter导出。页面静态结构由对应View Prefab/UiBuilder维护，Controller处理交互和表现，重复棋格/村庄/卡片由UiList复用。使用默认16:9布局。

## 7. 读取的配置数据

`Assets/Resources/Editor/GoblinVsNorthern.asset`是哥布林与北境之民的测试入口；哥布林大祭司声明在哥布林玩家的Units中，并位于哥布林队伍侧。入口数据先复制为启动快照，阵营归属取承载该单位的玩家槽位；不在初始化后通过运行时补丁纠正单位所属。

通过CrownBaseStage的Crown数据组和DataApi读取CrownRulesData、CrownMapCatalogData、CrownUnitCsvData及CrownPresentationData。Stage保存的StartupData只包含入口选择，不复制完整配置。单位图像、地形、音频等资源通过既有ResourceApi和AudioApi消费；UiScene资产按UI导出规范使用精确Resources路径加载。


AI从角色CSV索引载入JSON策略与战术，读取正式兵种/科技配置；单位默认树与覆盖、评分日志和支点指派记忆由既有规划入口管理。
