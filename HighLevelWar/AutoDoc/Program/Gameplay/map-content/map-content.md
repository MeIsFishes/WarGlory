# 地图内容与据点配置

## 1. 核心数据来源

### 1.1 Component

`CrownBattleComponent`保存战斗、表现时钟、地形派生资源和观察者知识；`CrownMapEditorComponent`保存地图草稿及菜单工作副本。阵营外观从现有归属、总部等级和完成阶段推导，不建立另一份建设状态。

活动地图的单元格、移动层和据点导航数据由 `CrownNavigationCache.MapInfo` 分层维护，并在地图加载阶段校验、恢复或生成磁盘缓存。结构、版本与动态状态边界见[地图单元格与寻路缓存](../map-navigation/map-navigation.md)。

### 1.2 Csv和ScriptableObject配置项

`CrownSettlementTemplateCsvData.RecruitmentEnabled`是据点生产资格的布尔配置，安塞列岛全部据点模板启用；生产资格不读取普通据点等级。`CrownMapCatalogData`提供地图、逻辑占地和原有模型尺寸、偏移；建设路线仍由`CrownSettlementTemplateCsvData`和`CrownSettlementVisualCsvData`定义，规范状态及过渡继续使用`CrownSettlementModelCsvData`、`CrownSettlementTransitionCsvData`。

`CrownSettlementLayoutCsvData`仅保存`Id/MapId/TemplateId/JsonKey`索引，精确地图映射优先于`*`。林岭与安塞当前摆放建筑均映射完整阵营模型；安塞四类加成据点和四向村庄使用专属状态/施工图，出生院落与总部复用现有模型，中央营地使用独立十字图。JSON由`CrownSettlementLayoutDocument`读取，版本为`Version=2`：

| 字段 | 语义 |
| --- | --- |
| LayoutId / Placeholder | 配置身份及占位模式 |
| Models | 按`Faction/State`选择完整图片；普通状态是排序后的完成VisualId集合，空置为`empty`，总部为`tier-等级` |
| Models.ModelSpriteKey | 完整模型资源键 |
| UnoccupiedModels | 独立未占领完整外观；按TemplateId精确匹配，未匹配时读取`*`项，复用完整外观的尺寸与偏移字段，不继承功能建设状态 |
| UseSharedTransitions | 通用院落组合继续读取原Model/Transition图中的施工转场，不因缺少专属逐帧动画而取消演出 |
| Models.TintRegions / TintPalette / SolidAccents | 玩家色区域与原图红、蓝绿、哥布林绿或局部材质染色；屋顶保持原色 |
| Models.ConstructionTintPalette | 可选施工染色底色；0沿用静态模型，1红、2蓝绿、3哥布林绿。兼容共和国原总部施工红旗，不改图案或陶瓦 |
| Models.ConstructionAnimationId | 可选正式建设逐帧动画键；留空直接完成 |
| Models.DemolitionAnimationId / CancelAnimationId | 可选专属拆除/取消动画；缺省保持旧主体转场规则 |
| Models.MirrorX | 完整模型与施工一起镜像；静态、动画及玩家色共用同一UV翻转 |
| Models.ConstructionRegion | 建设发生区域，按整图归一化UV注册；实际施工帧只替换该区域，已有画面保持固定 |
| DrawSize / DrawOffset | 可选完整画布覆盖值；未配置沿用地图模板；占位图可按阵营保存原画布范围 |
| ConstructionFullFrame | 可选false；true表示全UV配准完整施工画布替换源图，透明处不透出旧建筑。安塞专属施工为true，既有局部施工缺省false保留overlay；ValidateLayout验证Region全幅、clip无Body、帧全UV/Scale1/Offset0 |
| SharedGrassEdges | 离线导出时读取完整模型及施工帧各自保存的地表标注并烘焙Alpha；不是运行时草地采样、通用铺地或植株生成配置 |
| RoadWidth / RoadNodes / RoadLinks / RoadPaths | 道路宽度、节点图和矢量线 |

`RoadNodes.Position`使用锚点相对格坐标，X向右、Y向下；只有`ConnectExternal=true`的节点允许外接。`RoadLinks`显式引用节点名。`RoadPaths`以`Start/Commands/Closed/Width`描述矢量线，`L/Q/C`为直线、二次和三次贝塞尔；矢量线自身不创建出口，零出口合法。节点与曲线共同进入既有道路纹理，配置不改变逻辑占地或寻路。

`CrownBuildingRoadLayout`把建筑旁连续道路按接触面分组，每组只生成一次外接。对角相邻的两个接触格，仅在占地外存在连接两者的道路或桥梁拐角格时合并；拐角是平地或被建筑占用时仍分开，避免连续支路绕村庄重复接入。

外接出口应落在实际院门或其外侧延长线上，院内链接穿过门洞；安塞征募所按前侧右门开口接出。`CrownBuildingRoadLayout`从相邻连续路面推导局部横截面，多格路沿入口投向路面中心线，连接半径从门口原宽平滑增加到收边后的路宽，两侧共同汇聚；单格路保留原连接宽度。外接段先沿院内链接的出口方向伸出，再避开本建筑主体，靠边保留窄通道以适配临岸入口；转角沿可通行地面采样圆弧，空间不足时缩小弧线，不改变规则地形。

地表与建筑地面共用`Crown_RoadField.cginc`。单格路沿既有密度阈值；存在并行车道组成的相邻完整块时，以连续核推导宽路强度并提高边缘阈值，使多格道路的外缘约收至边界单元格内40%，保留地图空间噪声。不同宽度通过同一密度场渐变，不按单元格矩形裁边；桥面几何仍沿原分支。

`CrownBuildingRoadLayout`也在同一派生道路场内处理桥头：按连续桥梁端面分组，从桥面完整宽度出发，推导相邻道路的中心线及收边后宽度，再以平滑半径和中心位移连接陆地路面。桥两端及横纵方向共用流程，不改变桥面、护栏或规则地形；没有建筑但存在桥梁的地图同样生成该派生纹理，仍由原TerrainLayout释放。

建筑摆放、重复围栏、挂件和通用地表/种植物配置已移除。作物、灌木与适量旗布直接画入完整模型，状态旗仍使用原独立UI。`CrownAnimationData.Sequence`是帧键、UV、Scale/Offset、逐帧时间和事件的唯一动画配置源；总部通过`CrownHeadquartersCsvData`路由原有模型键与升级动画键。帝国总部静态及施工图采用共同透明画布，地图模板的`ModelSize/ModelOffset`统一配准，逻辑Footprint保持原值；两段正式Sequence的完整帧采用统一Scale与Offset，首末帧直接引用静态模型键。

建筑模板的`ClothBrightness`保存染色布料的局部亮度校正，未配置时沿用原亮度；配置校验拒绝非有限值及合法范围外的值。`CrownPlayerColors.ConfigureVillage`将其绑定到原建筑材质，地图、施工及生产头像沿原视图继承；`CrownMapPreview.RenderBuilding`同样读取该模板字段。Shader在原染色遮罩内、Gamma空间中校正染色结果，保留源图褶皱与非染色材质，不改变玩家色定义或单位材质。帝国总部三个模板使用相同校正，其余建筑维持原值。

`CrownFactionCsvData.TerrainJsonKey`将每个阵营关联到`Data/FactionTerrain/`下的独立JSON，`CrownFactionTerrainDocument`经ResourceApi读取并校验身份、版本、类型唯一性和资源键。`Textures`只列出覆盖类型，省略项使用当前默认材质；已配置但缺失的资源报错。中立不读取阵营覆盖，地形类型和移动规则保持原值。

帝国JSON显式覆盖Plain与Forest，引用原`Crown_Terrain_Plain_Quiet`及`Crown_Terrain_ForestAtlas`。默认材质的`_GroundTex/_ForestTex`分别引用`Crown_Terrain_Neutral_Grass`及`Crown_Terrain_Neutral_ForestAtlas`，`CrownBoardUiBuilder`沿同样绑定重建材质；原Quiet资源继续作为完整底图绘制载体，不决定实际默认草地采样。共和国Plain显式引用`Crown_Terrain_Faction_Republic_Grass`，其余未覆盖类型继续回退默认。

阵营覆盖的`SpriteKey`经`ResourceApi.LoadSprite`读取，运行图片必须导入为单 Sprite；只有 Texture2D 而没有 Sprite 子资产时不能完成地表绑定。帝国森林沿既有`CrownAnimationResolutionAssets.ImportSprite`入口导入，保留运行图尺寸、GUID和完整 Mip 链；`CrownFactionTerrainVerification.Run`检查每个已配置资源键可加载，再验证阵营混合与缓存刷新。

| 阵营地表字段 | 语义 |
| --- | --- |
| Version / Faction | JSON格式版本及阵营身份 |
| ForestScale | 单株尺寸范围的阵营整体乘数；省略时保持作者尺寸，不改变地形占地 |
| GrassDetailOpacity | 独立草簇层的不透明度；共和国关闭该层，碎石不受影响 |
| Forest | 八株基础树及可选附加组件的作者配置；旧JSON省略或没有单株项时回退中立配置 |
| Textures.Terrain | 现有CrownTerrain的英文类型名称 |
| Textures.SpriteKey | 唯一覆盖资源键；Forest为4×2透明单株图集，按上排到下排、每排从左到右对应Forest.Trees前八项；其他类型沿对应默认采样合同 |
| Textures.FieldScale | 连续地表的地图坐标采样密度；省略时保持原密度，增大时纹理细节变小；校验有限值与安全范围，Forest/Hill/Mountain图集不允许设置非默认密度 |

`Forest`由`CrownForestProfileDocument`校验，每阵营保留八株基础树，哥布林另有四种低频灌木；中立读取`CrownForestProfiles_Neutral`。基础项按原4×2树图集顺序，附加项必须提供独立SpriteKey与SourceUv。单株与灌木共用下列组件字段；条件解释器不按阵营、树种或形状分支。

| 单株字段 | 语义 |
| --- | --- |
| Id | 稳定的树种/变体身份；同配置内唯一 |
| Weight | 满足全部条件后参与选择的相对权重；零表示停用 |
| MinSize / MaxSize | 完整单株正方形画布的尺寸范围，以地图格为单位，再乘ForestScale |
| MinSpacing | 没有任何显式配对规则时使用的脚点间距；成对取双方较大值，树冠仍可重叠 |
| SpacingRules | 按OtherId指定Distance，单位为格；同一侧精确ID优先于通配符`*`，任一侧显式规则替代双方MinSpacing，双方均显式时取较大值；显式零允许贴近 |
| SpriteKey / SourceUv | 可选独立组件图片及归一化UV，附加组件必填；基础树省略时沿原阵营图集，独立图片不混用其他阵营同槽树纹理 |
| Priority | 中心候选按较高优先级先尝试，同优先级按稳定种子及坐标决定；已放置的边缘树不会被中心候选替换 |
| AnchorOffset | 相对候选脚点的地图坐标偏移，X向右、Y向下，参与跨格间距检查 |
| RequiredCells | 所有指定偏移格的地形条件；每项Offset与Terrain必须匹配，越界视为不满足 |

共和国巨橡的低权重、较大尺寸、较高优先级及完整方块林地要求均在JSON维护。修改条件为其他偏移或其他地形仍由同一解释器执行，不存在共和国、巨树或方块形状的专用代码。

灌木使用通配零间距及四种灌木ID的精确正间距，因此彼此分隔而不被树的默认间距排除。巨橡对自身组件ID配置较长间距，与小树仍使用其他适用规则。间距搜索范围由实际候选组件的全部配对要求及偏移推导，覆盖跨多格的长距离限制，不只检查相邻格。

## 2. 逻辑驱动

### 2.1 System

没有新增地图专属玩法System。既有建设、经济及表现系统继续结算订单、效果来源、收入和观察者快照。

#### 2.1.1 重要的System顺序依赖

建设规则先完成扣费、订单和阶段结算，再发布表现快照。显示只读取观察者已知状态及可见事件；失去据点继续清除功能建筑、订单、额度与原拥有者效果，演出不另行结算玩法。

### 2.2 StageListener

`CrownTerritoryListener` 事件驱动刷新玩家疆域及观察者阵营外观投影，详见[玩家实体与疆域](../player-territory/player-territory.md)。

### 2.3 关联Task启动入口

属性效果沿`CrownSettlementEffectRules`及已有属性来源Context执行，动画事件沿`TaskContextCrownAnimationEvent`执行正式Sequence中的Task键。整体外观不增加地图专属Task链。

### 2.4 调用链路梳理

本机地图文件与遭遇战缩略图共用 `CrownUserFiles.Root`，Windows路径由 `Environment.SpecialFolder.LocalApplicationData` 取得并追加 `BbxStudio/Crown`；该系统目录为空时使用Unity持久数据目录作为父目录。`CrownCustomMapStorage`默认把草稿与发布版分别保存为 `CustomMaps/Drafts/*.json`、`CustomMaps/Published/*.json`；自定义传入目录仍保持隔离。首次使用新目录时从原 `Application.persistentDataPath/CustomMaps` 按文件复制到新目录，不覆盖已有目标、不删除源文件，成功后写入 `legacy-imported` 标记，后续不再重复导入；失败保留已复制内容并允许重试。缩略图使用 `Cache/SetupPreviews`，可删除后重建，具体规则见[遭遇战配置UI](../../UI/crown-setup/crown-setup.md)。设置和语言继续使用PlayerPrefs；当前没有整场对局的保存与继续入口。

观察者知识及可见事件经`CrownWholeSettlementRules`选择完整模型，归属决定使用阵营完成状态或`UnoccupiedModels`中的破败外观，未知建筑也不借用某个阵营的模型；`CrownBoardController.DrawSettlementParts`交给池化`CrownVillageController`显示。建设使用已准备的真实施工帧，收尾显示静态成品；总部完整帧沿原UV、Scale/Offset和目标模型宽度取景。

未占领图沿同一地表标注、母版和导出入口处理。通用Plan同时扫描完整模型JSON依赖，包含仅被布局引用的静态及未占领图片，不新增运行时遮罩或资源加载器。通用方形院落的共享完成图使用明确青色布料，`UseSharedTransitions`保持原组合转场。

`CrownSpriteAtlasComponents.Extract`仅对每帧的整体平移量取整一次，再逐像素应用同一整数位移，保留图集原有邻接关系；源列中心落在半像素时也不逐像素四舍五入。完整母版、独立地表标注及导出输出继续沿同一源版本绑定，不从缩小运行图恢复原图。

`CrownTerrainLayout`持有道路纹理；地表边缘由`CrownAnimationResolutionAssets`在正式导出中读取逐图标注并写入运行PNG的Alpha，`Crown/VillageForeground`直接透明叠加到实际地图地表，草地与道路均可从边缘透出。运行时已移除草色判定、草地纹理重着色和对应材质绑定；原有底色残留清理仍使用独立的`_MatteFeatherUv`，不承担草地混色。`CrownMapPreview`复用同一运行图及染色，菜单与放置虚影使用相同画布范围。

`CrownAnimationResolutionAssets.GenerateSettlementGroundAnnotations/Start/Continue`从正式布局索引、`SharedGrassEdges`、实际DrawSize和施工Sequence推导图片与UV单元，生成可编辑标注后，正式导出只读取标注烘焙Alpha，再沿既有预乘Alpha降采样。临时读取布局表后恢复DataApi原有记录；初稿生成按图集单元隔离采样，导出不再重新识别草色。当前施工图集的全黑标注明确保留建筑/工具主体。该过程不新增运行时遮罩、资源加载器或动画作者参数。

标注PNG位于`ArtSources/Animations/GroundAnnotations/`，路径镜像Resources相对路径；它是完整母版同尺寸的不透明灰度图，黑色保留、白色清除、灰色按比例降低Alpha。配套同名JSON的`Version/SpriteKey/SourceHash/Width/Height/RecipeHash`绑定版本、资源身份、原图、完整画布和UV/羽化需求。生成入口默认保留已有有效标注，显式overwrite仅重建指定图片初稿；像素校正直接保存PNG。Start在写输出前拒绝缺失、过期或画布不符的标注，烘焙时拒绝彩色或透明标注；manifest的`OutputGrassHash`同时绑定处理需求指纹和标注PNG的hash，因此修改标注会使缓存失效。原图查找限定`Originals/`，同名标注不会遮蔽母版；关闭SharedGrassEdges后重新导出可从完整母版恢复。当前提供像素标注输入，没有新增矢量绘制界面；标注范围和制作要求统一见[据点美术制作](../../../../.codex/project-files/skills/edit-settlement/art-pipeline.md#逐图地表标注与前处理)。

林岭普通建设图集只保存透明的施工主体及贴身工具，`ConstructionRegion`可覆盖完整画布，固定村落仍由当前完整底图提供。整段Scale/Offset在正式Sequence中维护，未增加建筑槽位或围栏摆放生命周期；最终收尾直接显示目标完整模型。

共和国总部的正式升级Sequence首尾直接引用对应等级静态SpriteKey，中间使用各自3×2完整建筑施工图集；所有帧Scale=1、Offset/GroundMotion为零，保留原时序及现有资源准备/释放合同。施工画面对应主厅上层/三拱廊或双前阁楼的增建；准备与撤架/收梯画面复用正式主体。完整图和图集各自保存绑定母版的全黑地表标注，总部SharedGrassEdges仍关闭。动画参数直接维护正式资产，未添加生成参数的Editor脚本或运行时施工分支。

`CrownVillageController.WholeAppearance`将`ConstructionTintPalette`绑定到独立的`_ConstructionAccentPalette`。`Crown/VillageForeground`对已配准施工帧按该色板识别布料，使用完整施工单元，不套用静态建筑的TintRegions或SolidAccents；静态底图继续使用自己的染色区域。总部完整升级帧沿相同施工色板，三阵营当前使用青蓝源布料。

`WholeModel`与`WholeTransition`修改材质后同步到控件实际渲染材质，保证遮罩派生材质使用当前状态。完整图转场在起止时直接选择源/目标静态图，结束后不再从旧源图取边缘Alpha；建设、取消与拆除预览的端点因此与对应静态图一致。

资源沿`ResourceApi`及`FrameAnimationResourceScope`准备和释放，视图持有正在显示的动画Sprite租约。完整原图保存在Assets外，运行图经`CrownAnimationResolutionAssets.PlanSharedSprites/Start/Continue`按实际最高地图缩放需求导出，沿原manifest记录hash、GUID及尺寸；不额外叠乘精度。核查入口`CrownWholeSettlementVerification.Run`使用隔离编辑场景、实际林岭坐标、地形和池化视图，覆盖完整状态、染色、顶层标记及全部施工/总部帧。

共享PNG的离线需求取所有实际消费者的最大值：除地图模型/正式Frame.Scale外，图集按SourceUv单元反推整图需求，直接加载完整模型的菜单预览按preserveAspect后的实际宽高核对。原图不足时保持原尺寸；导出后的PNG还需由Unity同步导入并验证实际纹理尺寸，不能以文件尺寸替代Importer验证。[据点Skill](../../../../.codex/project-files/skills/edit-settlement/SKILL.md)维护制作与归档操作，[据点总览](../../../Project/Settlements/index.md)维护空间/玩法身份、路线及覆盖，不建立另一套配置源。

彩色地表的Editor导入统一调用`CrownTerrainAssets.ConfigureTerrainSampling`：完整Kaiser Mipmap、Trilinear、零Mip Bias、sRGB、Clamp、非二次幂尺寸保持与不可读CPU副本。`CrownUiEditor.ImportArt`在UI默认设置前分流地表，`CrownAnimationResolutionAssets`的图片导入和导出后配置共用该入口；旧地形库构建不再关闭草地／水面Mip，也不重置已量测的尺寸上限或压缩。该规则限定地表图片目录，不用于UI、单位模型或运行时生成的地形状态／遮罩。资源仍按原ResourceApi共享和释放。

该验证入口可传入输出目录和`footprintGuides`，按实际模板足迹叠加诊断边线，上格采用不同颜色，并导出普通与最高地图倍率的全图截图以核对草地及道路接触处。边线仅用于编辑态原位核对，不参与正式模型、围栏生成或战场渲染；美术轮廓保留俯视透视压缩，不要求逐边贴格线。

`Run`另外以透明底图隔离普通施工主体，逐帧比较红/蓝玩家色，避免固定村落旗布造成假通过；共享院落的建设、取消和拆除使用战场相同的完整图分支核对源/目标像素端点及过程中染色。`MeasureLayoutGeometry`按实际DrawSize/DrawOffset测量Alpha包围与逻辑占地的侧向、前缘及顶部外伸，输出CSV和绿色占地、蓝色矢量道路诊断图；顶部外伸单列，不直接解释为地面越界。

实际疆域由对局 singleton 的 `State.Territory` 按玩家槽位记录，并同步到各玩家 Entity 的疆域组件，同阵营玩家独立。阵营地表是独立外观投影：阵营JSON提供覆盖纹理，`CrownTerritoryListener` 在据点变化与情报更新时经 `CrownFactionTerrainRules.Fill` 计算阵营影响，`CrownFactionTerrainLayout.Update/Bind` 只消费已计算数据并交给原地形Shader显示。单据点贡献由扩散半径减最近占地距离再加单位贡献组成，普通据点范围随繁荣扩大并含满繁荣奖励；总部不依赖繁荣即使用完整范围。外观继续同阵营求和，总分同分时比较最近贡献据点，仍相同时按稳定顺序。中立村庄以固定基础范围作为中立竞争项参与计算，胜出时显示默认地表；未知据点独立编码并排除，不与中立混同，不消耗战斗随机数。

战场更新使用表现帧保存的外观投影或当前已提交的观察者投影，视野更新事件沿观察者Intel中的归属/繁荣刷新输入，迷雾外的未知变化不会进入派生贴图。预览和地图编辑器使用已配置归属，并按同拥有者总部模板推导阵营。道路、拓扑、地形规则及建筑权威状态没有第二份副本。

派生归属贴图、覆盖Texture2DArray和GPU地表缓存由原CrownTerrainLayout持有并Dispose；ResourceApi加载唯一资源键，调色板统一采样格式及Mipmaps，归属与阵营纹理共用采样器控制材质预算。`Crown_FactionTerrain.cginc`沿原paintedField的地图坐标平移补丁实现跨格连续，统一平滑边界混合阵营与默认材质。纹理梯度/Mipmap等级从连续地图坐标计算，在补丁/相位切换前固定，避免隐式导数将UV跳变显示为细网格接缝。单株在来源锚点上整体预乘Alpha混合，接收格不裁断树冠。道路或阵营/繁荣版本变化才重烘焙缓存，缓存沿既有地图美术预算生成并受纹理边长上限约束。

连续地表的`Textures.FieldScale`由`CrownFactionTerrainLayout.Bind`传入`_FactionFieldScales`，原`factionField`以各阵营密度缩放地图坐标及连续梯度，再选择Mip和混合材质。共和国Road配置更密的采样，道路与院落统一显示更小石砖；其他阵营沿原密度。此配置不改变道路几何、桥面或图集UV。

森林链路为阵营JSON提供单株与地形条件，`CrownForestLayout.Generate/Prepare`以固定种子选择符合条件的树、尺寸和脚点，跨格处理间距后按脚点前后排序，`Crown/ForestComposition`将单株网格画入透明缓存。`CrownTerrainLayout.Bind/Dispose`持有并释放该缓存，原地表Shader在岩石之后合成森林。邻格接收同一连续森林图，不逐格裁冠；不创建逐树GameObject，也不在每帧重新拼林。

`CrownForestLayout.WeightedCellPosition`在中心候选脚点上反解分段线性密度：格中心为基准，上缘降低、左右边缘轻降、下缘略增。该分布由同一生成逻辑统一应用于所有阵营及中立树林，不读取阵营专属位置权重，不剔除边缘格或裁切树冠。间距检查按最终脚点建立空间桶，以候选和已放树木的最大配对距离查询，包含作者AnchorOffset。哥布林苹果树的间距与灌木相对选择权重继续来自原组件配置。

`CrownForestLayout.PopulateTrees`先识别林地与非林地或地图外部相接的边，在本格边缘带内按固定种子随机选择合法基础树、尺寸和脚点。拐角优先预留两条暴露边缘带的交汇区域，灌木不计作边缘树，邻格远处的树不替代本格外缘覆盖。边缘放置完成后记录BoundaryTreeCount，中心候选按Priority和稳定Rank依序尝试，只与已接受树木检查配对距离，不删除、挤走或重新竞争边缘树。边缘与中心都沿Weight、RequiredCells、尺寸和SpacingRules约束，并在作者偏移后经过ConstrainFootpoint避开顶部禁区；无合法位置时不破坏地形或最小间距规则。临时空间桶及候选排序列表复用SimplePool，仅在原布局重建时执行，最终共用脚点排序、网格与缓存。CrownForestTreePlacement.Boundary标记首轮边缘树，供验证锁定和边缘覆盖。

基础树与独立组件保持同一脚点排序；网格按连续相同SpriteKey拆分子网格，绘制时依序切换原合成材质与组件材质，避免按资源合批破坏前后遮挡。独立Sprite通过ResourceApi读取，每张资源只创建一份地图拥有的派生材质；列表和材质索引复用SimplePool，材质、网格及缓存随地图释放。

单株布局及森林缓存按观察者已知的阵营归属版本失效，同版本反复绑定直接复用；地形编辑沿原地图重建链路重新生成布局，并重新核对受影响格的条件。单株条件只读取地图地形，不新增地形转化玩法、权威状态或随机数来源。草地、森林缓存与地图缩放沿原预算；阵营GPU调色板边长取实际覆盖纹理的最大边，不再固定压低八株图集精度。

`CrownForestCompositionVerification.Run`检查八株配置、尺寸范围、跨格间距、固定种子重现、巨树及其他地形条件、孤立/窄林带排除、地形重建与缓存复用，并导出单株拼林真实材质图。普通及最高倍率的阵营地表、迷雾和缓存回归仍由`CrownFactionTerrainVerification.Run`覆盖。

该树林验证同时检查各阵营和中立树林均具有下方偏重的脚点分布，并扣除作者脚点偏移后比较，不将特定树种偏移当作共用分布生效。

脚点验证另按最终地图坐标检查顶部禁区，并要求孤格、窄带、孔洞及地图边缘的每条外缘由本格边缘带内的首轮树覆盖，不能用邻格或后续中心树代替。`CrownForestCompositionVerification.RunBoundaryCases`检查多种稀疏林带的边缘优先、最小间距、确定性及缓存；`RunAuthoredMaps`对目录内实际地图检查三阵营及中立，并输出哥布林地表预览。SVG诊断以红色标记禁区、橙色标记首轮边缘树、浅黄色标记中心树、蓝色标记外缘探针；诊断标记不进入战场显示。

`CrownForestComponentVerification.Run`检查配对规则的默认/通配/精确/显式零/双方冲突语义，验证哥布林四种附加灌木、独立图片UV、低频森林来源、实际配对距离、树的保留半径内允许灌木、固定种子及混合资源缓存。

`CrownFactionTerrainVerification.Run`覆盖半径、占地距离、叠加、同分、回退、易主/繁荣、迷雾和缓存复用，检查旧JSON的默认采样密度、非法密度及图集限制，并核对材质实际绑定；同时导出普通与最高倍率的实际材质交界图。据点全状态与施工帧沿原CrownWholeSettlementVerification验证，背景同步为相应阵营地表。

安塞列岛地图与加成据点：

`CrownAnseIslandsAssets.Build` 是本图作者入口，沿既有Clone、验证与Unity序列化管线更新本图。地图重建保留实例ID、建设数据及经济字段，按作者布局迁移实例，并从正式模板重建成员格；缺失模板才补建。普通村庄保留历史空间ID `anse-village-l-3`，Footprint为完整方形，玩法模板的ShapeTag为Square，已占领模型、布局索引及施工资源不变。地图作者将村庄支路按完整对称轨道写入Terrain；布局`CrownSettlementLayout_anse_village.json`单独引用`Crown_Settlement_Unoccupied_AnseVillage`，其绘制范围按完整村落配置，院内节点连接南北开口，矢量支线通向主屋、附屋和井边。`CrownSettlementMenuDefinition.BonusKind` 明确标记四种来源，沿[单位加成规则](../unit-bonus.md)接入原建设/属性管线。

四角主岛的普通村庄位于大本营向外角及向地图中央的两个对角岛缘，布局按四岛镜像配置。`Map`提供相应的两侧初始部署位置；`RelocateContent`按拥有者及该拥有者的单位列表顺序应用布局坐标，保留原单位身份、拥有者、生命与护盾，数量与作者布局不符时拒绝重建，避免遗漏或覆盖额外单位。

四个模板各有empty/一阶/二阶模型、两条Build、两条Cancel、四条Demolish（包括施工中易主）。正式Body动画和独立绘制施工clip分离；布局Models非空，Build走WholeConstruction，取消/拆除沿当前整图BodyPose。每类布局同时配置中立UnoccupiedModels。静态和施工结束共用Frame_01/05/09，不通过重复文件模拟衔接。

新资源使用现有CrownAnimationResolutionAssets原图、逐图标注和导出管线；通用CrownSpriteAtlasComponents.Register只按显式像素landmark平移图像，不修改动画参数。基础产出沿实例配置读取，升级不增加基础产出，建设时长沿现有订单规则，升阶不检查总部等级。

地形由等大的外围岛形、双格桥路、四方岛中段单格道路和Forest组成。四方岛功能据点紧邻道路，据点之间由树林分隔；桥头保留开放落脚区，中央T形支路保留双格。植被以整组镜像及旋转位置写入Terrain；任一对应位置与保护区冲突时跳过整组，从而同时保护现有据点、部署位置与地形对称。单位占地的Y方向与建筑成员不同，验证导航时沿公开FootprintCost读取，不自行假设锚点朝向。

`CrownAnseIslandsAssets.VerifyLayout`在原隔离配置Scope内检查地形对称、据点陆地与正式目录校验，核对两人/四人各启用位置及阵营的总部模板与部署，导出公开导航成本、正式编辑态地图/配置页预览及普通村庄各阵营的空置、农田、商站和未占领表现。验证同时核对每处村庄只有一个连续道路接触面且没有断接，移除拐角道路的对照地图须恢复两个接触面；结果写入`village-road-connections.csv`，并输出出生岛细节及林岭地图回归预览。导航、地形防护和隐蔽仍走原规则，预览使用原CrownMapPreview及CrownSetupMapPreview，没有本图专属寻路或渲染生命周期。

## 3. 所属GameStage

沿用Setup、CrownBattle和CrownMapEditor。Crown数据组加载索引、模型与动画配置；战场LoadItem准备资源Scope，关闭先清空显示引用、回收池化条目，再释放Scope。没有新增Stage或独立建筑拼装生命周期。

`CrownSettlementTemplateCsvData.ModelId`保留默认空间模型，选填`VariantModelIds`以分号收录其他空间模型；`AllowsModel`同时参与目录、实例及编辑校验。安塞小村庄登记南、北、西、东四个模型，玩法ID仍为`anse-village`。`CrownMapEditingRules.SetSettlementVariant`沿原事务更新空间模板，恢复玩法身份，撤销/重做与克隆保存沿原地图链路。四份布局JSON分别维护出口与内部矢量道路，东向读取西向图片/动画并启用MirrorX，节点及曲线坐标同步镜像。

安塞村庄正式54个`CrownAnimationData`资产覆盖三原画朝向、三阵营、两路线的建设/拆除/取消；东向共用西向。建设与拆除均为8个不同全幅资源键，建设每帧0.45秒，与大本营施工节奏一致；拆除每帧0.22秒，取消为5帧回退。商站帧只引用独立`Trade_Build`图，农田帧只引用`Farm_Build`图；两者共用基础端点，各自衔接完成状态。正式Sequence是唯一运行配置。
