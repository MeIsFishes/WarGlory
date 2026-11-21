# 地图内容与据点配置

## 1. 核心数据来源

### 1.1 Component

`CrownBattleComponent`保存战斗、表现时钟、地形派生资源和观察者知识；`CrownMapEditorComponent`保存地图草稿及菜单工作副本。阵营外观从现有归属、总部等级和完成阶段推导，不建立另一份建设状态。

活动地图的单元格、移动层和据点导航数据由 `CrownNavigationCache.MapInfo` 分层维护，并在地图加载阶段校验、恢复或生成磁盘缓存。结构、版本与动态状态边界见[地图单元格与寻路缓存](../map-navigation/map-navigation.md)。

### 1.2 Csv和ScriptableObject配置项

`CrownSettlementTemplateCsvData.RecruitmentEnabled`是据点生产资格的布尔配置，安塞列岛全部据点模板启用；生产资格不读取普通据点等级。`CrownMapCatalogData`提供地图、逻辑占地和原有模型尺寸、偏移；建设路线仍由`CrownSettlementTemplateCsvData`和`CrownSettlementVisualCsvData`定义，规范状态及过渡继续使用`CrownSettlementModelCsvData`、`CrownSettlementTransitionCsvData`。

`CrownSettlementLayoutCsvData`仅保存`Id/MapId/TemplateId/JsonKey`索引，精确地图映射优先于`*`。林岭与安塞当前摆放建筑均映射完整阵营模型；安塞四类加成据点和四向村庄使用四阵营的完整状态和施工图。北境村庄的东向布局通过MirrorX复用西向模型与施工帧。出生土堡统一使用中立与四阵营模型，总部使用对应阵营等级图，中央营地的北境归属复用帝国十字图。JSON由`CrownSettlementLayoutDocument`读取，版本为`Version=2`：

| 字段 | 语义 |
| --- | --- |
| LayoutId / Placeholder | 配置身份及占位模式 |
| Models | 按`Faction/State`选择完整图片；普通状态是排序后的完成VisualId集合，空置为`empty`，总部为`tier-等级` |
| Models.ModelSpriteKey | 完整模型资源键 |
| UnoccupiedModels | 独立未占领完整外观；按TemplateId精确匹配，未匹配时读取`*`项，复用完整外观的尺寸与偏移字段，不继承功能建设状态 |
| UseSharedTransitions | 共享组合读取原Model/Transition图中的施工转场，不因缺少专属逐帧动画而取消演出 |
| Models.TintRegions / TintPalette / SolidAccents | 玩家色区域与原图红、蓝绿、哥布林绿或局部材质染色；屋顶保持原色 |
| Models.ConstructionTintPalette | 可选施工染色底色；0沿用静态模型，1红、2蓝绿、3哥布林绿。兼容共和国原总部施工红旗，不改图案或陶瓦 |
| Models.ConstructionAnimationId | 可选正式建设逐帧动画键；留空直接完成 |
| Models.DemolitionAnimationId / CancelAnimationId | 可选专属拆除/取消动画；缺省保持旧主体转场规则 |
| Models.MirrorX | 完整模型与施工一起镜像；静态、动画及玩家色共用同一UV翻转 |
| Models.ConstructionRegion | 建设发生区域，按整图归一化UV注册；实际施工帧只替换该区域，已有画面保持固定 |
| ContentBounds | 模板单元内有效Alpha轮廓矩形，坐标向右、向下；用于整组脚线、顶部和真实外缘约束 |
| DrawSize / DrawOffset | 可选完整画布覆盖值；未配置沿用地图模板；占位图可按阵营保存原画布范围 |
| ConstructionFullFrame | 可选false；true表示全UV配准完整施工画布替换源图，透明处不透出旧建筑。安塞专属施工为true，既有局部施工缺省false保留overlay；ValidateLayout验证Region全幅、clip无Body、帧全UV/Scale1/Offset0 |
| SharedGrassEdges | 离线导出时读取完整模型及施工帧各自保存的地表标注并烘焙Alpha；不是运行时草地采样、通用铺地或植株生成配置 |
| RoadWidth / RoadNodes / RoadLinks / RoadPaths | 道路宽度、节点图和矢量线 |

`RoadNodes.Position`使用锚点相对格坐标，X向右、Y向下；只有`ConnectExternal=true`的节点允许外接。`RoadLinks`显式引用节点名。`RoadPaths`以`Start/Commands/Closed/Width`描述矢量线，`L/Q/C`为直线、二次和三次贝塞尔；矢量线自身不创建出口，零出口合法。节点与曲线共同进入既有道路纹理，配置不改变逻辑占地或寻路。

`CrownBuildingRoadLayout`将所有建筑逻辑占地标记为无地图道路，不依赖模型是否配置内部道路；规则地图保持原值。外部道路查询与`Crown_RoadField.cginc`的密度、宽路和末端计算共同排除这些格子，建筑地面材质也绑定相同派生纹理；占地内只按布局节点与矢量路径绘制道路，不在路面融合后隐藏原地图道路。

既有`_BuildingRoads`派生纹理的R保存原覆盖场，G保存占地，B保存以格为单位的有符号边缘距离带，A保存院内到地图道路的样式权重。接入段的半径与样式权重共用按路径长度计算的平滑插值，并在外部道路覆盖段内完成匹配；目标路宽既可宽于也可窄于院门，短连接限制变化斜率。内部链接与矢量线使用院内样式，桥头使用地图样式。交汇处在距离带上执行原闭运算并同步原覆盖场，保留可供路肩起伏的范围，不增加纹理或序列化配置。

`Crown_RoadField.cginc.roadEdgeSettings`统一地图路与据点路的地图坐标粗噪声、细噪声和羽化参数；`buildingRoadCoverage`从距离带恢复边缘场，并按样式权重逐渐匹配地图路的起伏与软边。地图路与据点路仍沿各自几何生成路面，再在共同边缘规则下合成；不将已经裁成窄带的旧Alpha遮罩直接作为接入边缘。

`CrownBuildingRoadLayout`把建筑旁连续道路按接触面分组，每组只生成一次外接。对角相邻的两个接触格，仅在所有建筑占地外存在连接两者的道路或桥梁拐角格时合并；拐角是平地或被建筑占用时仍分开，避免连续支路绕村庄重复接入。

外接出口应落在实际院门或其外侧延长线上，院内链接穿过门洞；安塞征募所按前侧右门开口接出。`CrownBuildingRoadLayout`从相邻连续路面推导局部横截面，多格路沿入口投向路面中心线，单格和多格道路的连接半径均从门口原宽平滑过渡到收边后的路宽。外接段先沿院内链接的出口方向伸出，再避开本建筑主体，靠边保留窄通道以适配临岸入口；落脚处沿可用外部道路向前延伸，再将接头作为内部折点用二次贝塞尔曲线倒角，逐渐转入外部道路方向。延伸段须全部位于建筑占地外的道路或桥梁，空间不足时保留原接入；倒角沿可通行地面采样，空间不足时缩小弧线，不改变规则地形。

地表与建筑地面共用`Crown_RoadField.cginc`。普通单格路沿既有密度阈值；仅有两个垂直方向道路邻居的单格转角采用四分之一圆弧，横截面使用与直路相同的平滑核、阈值、噪声与羽化，保持接头宽度连续。`wideRoadAmount`遍历平滑核能够覆盖当前位置的所有相邻完整道路块，不以当前位置所属格是否为道路或宽路作为裁剪条件，连续推导宽路强度并提高边缘阈值，使多格道路的外缘约收至边界单元格内40%，保留地图空间噪声。不同宽度通过同一密度场渐变，不按单元格矩形裁边；桥面几何仍沿原分支。

道路场在地图边界外通过钳制采样延续最靠边的有效道路；密度、宽路与末端判断共用这份虚拟延伸，边缘道路铺满至边界并视为通往地图外，不在那里收尖。虚拟道路仅影响渲染，不创建地图外通行格。`roadEndTaper`沿用既有道路与建筑派生遮罩判断地图内部真实末端；已有外接道路覆盖的落脚格不再作为断头路收尖。内部普通末端和孤立路格仍变细收口，收尖影响在局部范围边缘平滑回到原道路场，避免裁掉相邻转角或支路；不修改逻辑道路、通行规则或配置格式。

`CrownBuildingRoadLayout`也在同一派生道路场内处理桥头：按连续桥梁端面分组，从桥面完整宽度出发，推导相邻道路的中心线及收边后宽度，再以平滑半径和中心位移连接陆地路面。桥两端及横纵方向共用流程，不改变桥面、护栏或规则地形；没有建筑但存在桥梁的地图同样生成该派生纹理，仍由原TerrainLayout释放。

建筑摆放、重复围栏、挂件和通用地表/种植物配置已移除。作物、灌木与适量旗布直接画入完整模型，状态旗仍使用原独立UI。`CrownAnimationData.Sequence`是帧键、UV、Scale/Offset、逐帧时间和事件的唯一动画配置源；总部通过`CrownHeadquartersCsvData`路由原有模型键与升级动画键。帝国总部静态及施工图采用共同透明画布，地图模板的`ModelSize/ModelOffset`统一配准，逻辑Footprint保持原值；两段正式Sequence的完整帧采用统一Scale与Offset，首末帧直接引用静态模型键。

建筑模板的`ClothBrightness`保存染色布料的局部亮度校正，未配置时沿用原亮度；配置校验拒绝非有限值及合法范围外的值。`CrownPlayerColors.ConfigureVillage`将其绑定到原建筑材质，地图、施工及生产头像沿原视图继承；`CrownMapPreview.RenderBuilding`同样读取该模板字段。Shader在原染色遮罩内、Gamma空间中校正染色结果，保留源图褶皱与非染色材质，不改变玩家色定义或单位材质。帝国总部三个模板使用相同校正，其余建筑维持原值。

`CrownFactionCsvData.TerrainJsonKey`将每个阵营关联到`Data/FactionTerrain/`下的独立JSON，`CrownFactionTerrainDocument`经ResourceApi读取并校验身份、版本、类型唯一性和资源键。`CrownFactionTerrain_Neutral`的`Textures`必须覆盖完整地形枚举；阵营`Textures`只列出专属覆盖，`ResolveTexture`对省略项返回同地形的中立配置，包含其采样密度。已配置但缺失的资源报错。地形类型和移动规则保持原值。

帝国Plain显式引用原Quiet绿色草地，默认材质的_GroundTex引用中立草地；共和国与哥布林各有专属草地。森林不再经Textures映射单棵树图集，改由Forest配置整格树林模板。所有贴图经ResourceApi读取并导入为单Sprite，原图、运行图及导出记录由现有CrownAnimationResolutionAssets维护。

无阵营边界同样读取`CrownFactionTerrain_Neutral`；阵营省略边界纹理时使用中立边界及其样式。`CrownFactionTerrainLayout.BuildPalette/Bind`把完整解析后的地形映射与边界加入既有纹理数组，并显式绑定阵营映射、采样密度、玩家阵营及中立图层数组。森林由完整树群模板提供UV和对应阵营Atlas；中立树群Atlas读取中立地形表，阵营省略Forest模板时使用该中立模板。配置中的阵营Forest纹理若与自身模板不符则校验失败，避免只替换图集却丢失模板UV。中立仍是四阵营权重之外的余量，不新增阵营枚举或玩法归属状态。

`CrownTerrainLayout.BindRocks`在复制地形材质后显式调用原`Factions.Bind`上传数组，再启用独立地貌分支；战场初次绘制、数据刷新和疆域渐变均使用此入口。SpriteRenderer路径不依赖材质复制隐式传递数组。`factionObject`先按地形读取中立图层，再应用对应阵营图层，山丘与山地保留各自图集UV。

当前完整对照如下；相同资源键表示共享中立版本，北境道路是显式复用帝国浅土路。山丘、山地分别取岩体图集下排、上排，森林使用完整模板图集。

| 地形 | Neutral | Empire | Republic | Goblin | Northern |
| --- | --- | --- | --- | --- | --- |
| Plain | Crown_Terrain_Neutral_Grass | Crown_Terrain_Plain_Quiet | Crown_Terrain_Faction_Republic_Grass | Crown_Terrain_Faction_Goblin_Grass | Crown_Terrain_Faction_Northern_Snow |
| Road | Crown_Terrain_Road | Crown_Terrain_Faction_Empire_RoadLight | Crown_Terrain_Faction_Republic_RoadBrick | Crown_Terrain_Faction_Goblin_RoadDark | Crown_Terrain_Faction_Empire_RoadLight |
| Forest | Crown_ForestTemplates_Neutral | Crown_ForestTemplates_Empire | Crown_ForestTemplates_Republic | Crown_ForestTemplates_Goblin | Crown_ForestTemplates_Northern |
| Hill | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas |
| Mountain | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas | Crown_Terrain_RockAtlas |
| Shoal | Crown_Terrain_Shoal | Crown_Terrain_Shoal | Crown_Terrain_Shoal | Crown_Terrain_Shoal | Crown_Terrain_Shoal |
| Water | Crown_Terrain_Water | Crown_Terrain_Water | Crown_Terrain_Water | Crown_Terrain_Water | Crown_Terrain_Water |
| Bridge | Crown_Terrain_Bridge | Crown_Terrain_Bridge | Crown_Terrain_Bridge | Crown_Terrain_Bridge | Crown_Terrain_Bridge |

| 阵营地表字段 | 语义 |
| --- | --- |
| Version / Faction | JSON格式版本及阵营身份 |
| BorderSpriteKey / BorderWidth / BorderOpacity | 本阵营独立边界纹理键、地图空间边缘宽度及混合强度；阵营省略纹理时使用中立边界及样式 |
| SnowCover | 雪地起伏与路肩、岸边积雪的表现强度 |
| Meadow / MeadowTemplates | 可选草地上层模板集合，复用树林模板数据格式；省略或空集合时使用中立草地模板 |
| Forest.EmptyProbability / Meadow.EmptyProbability | 模板层的空位概率，空位在约束求解前固定，不参与重抽 |
| Forest | 完整树林模板集合；省略或空集合时使用中立模板 |
| Textures.Terrain / SpriteKey | 连续地表覆盖类型与唯一资源键 |
| Textures.FieldScale | 地图坐标采样密度，校验有限值和安全范围；图集类型保持默认密度 |

Forest由CrownForestTemplateDocument校验，阵营和中立各有独立模板图集；中立读取CrownForestTemplates_Neutral。模板数至少八个，上限由选择器位集容量限定，AtlasSpriteKey为集合的图集资源键，OutlinePixels控制合成时黑色外轮廓宽度；轮廓范围计入ContentBounds。SourceUv明确指定单元，选择器不假设树种或图片行列。中立模板按实际树群边界分别配置SourceUv，并同步换算ContentBounds、DrawSize与DrawOffset，保持树群比例及脚点，避免等分取样切入相邻树群。

| 模板字段 | 语义 |
| --- | --- |
| Id | 稳定模板身份，集合内唯一；跨阵营同ID也参与共边排重 |
| Weight | 条件满足时的相对选择权重；零停用 |
| SourceUv | 图集归一化取样矩形，必须完整落在图片内 |
| ContentBounds | 模板单元内有效Alpha轮廓矩形，坐标向右、向下；用于整组脚线、顶部和真实外缘约束 |
| DrawSize / DrawOffset | 整张树群相对来源格的绘制尺寸与偏移；X向右、Y向下，校验少量外伸范围 |
| AllowBoundary | 暴露任一非森林邻格或地图外缘时是否可选 |
| RequiredCells | 指定Offset处必须匹配Terrain；所有条件同时成立，越界视为不满足 |

大橡树组合模板以AllowBoundary=false限定在林地内部；RequiredCells可表达其他邻格地形条件。树的数量、大小、果实、灌木和根部错落已经画入模板，不保留逐树尺寸、间距、脚点禁区、配对规则或生成组件配置。
### 北境阵营配置

CrownFaction.Northern稳定序号3，阵营CSV关联独立地表JSON及AI角色；总部CSV有三级专属模板/模型/升级动画，SettlementLayout索引显式提供三条hq-northern通配映射。普通据点布局包含Northern状态；林岭的forest_village_north、forest_village_south及forest_farm分别引用独立北境完成模型和建设动画，其余普通布局仍可复用Empire公共资产。Village调色盘4只针对蓝旗布，保留圆顶本色；完整升级端点按各自模型appearance与SourceUV配置。

CrownFactionTerrainLayout以RGBA分别保存四阵营权重，中立为四通道余量；shader对四通道归一化并保留中立贡献。玩家疆域仍使用玩家数，与阵营影响区分。该状态纹理为派生展示数据，不能据此改写地形、归属或随机数。

## 2. 逻辑驱动

### 2.1 System

没有新增地图专属玩法System。既有建设、经济及表现系统继续结算订单、效果来源、收入和观察者快照。

#### 2.1.1 重要的System顺序依赖

`CrownSettlementConstructionRules.Start` 在提交时完成扣费、阶段替换、建设额度和效果来源结算，不创建施工订单；完成记录经 `CrownBattleLog.Add(present:false)` 写入观察者日志，不进入聚焦播放队列。显示只读取观察者已知状态及可见事件；失去据点继续清除功能建筑、订单、额度与原拥有者效果，演出不另行结算玩法。

### 2.2 StageListener

`CrownTerritoryListener` 事件驱动刷新玩家疆域及观察者阵营外观投影，详见[玩家实体与疆域](../player-territory/player-territory.md)。

### 2.3 关联Task启动入口

属性效果沿`CrownSettlementEffectRules`及已有属性来源Context执行，动画事件沿`TaskContextCrownAnimationEvent`执行正式Sequence中的Task键。整体外观不增加地图专属Task链。

### 2.4 调用链路梳理

本机地图文件与遭遇战缩略图共用 `CrownUserFiles.Root`，Windows路径由 `Environment.SpecialFolder.LocalApplicationData` 取得并追加 `BbxStudio/Crown`；该系统目录为空时使用Unity持久数据目录作为父目录。`CrownCustomMapStorage`默认把草稿与发布版分别保存为 `CustomMaps/Drafts/*.json`、`CustomMaps/Published/*.json`；自定义传入目录仍保持隔离。首次使用新目录时从原 `Application.persistentDataPath/CustomMaps` 按文件复制到新目录，不覆盖已有目标、不删除源文件，成功后写入 `legacy-imported` 标记，后续不再重复导入；失败保留已复制内容并允许重试。缩略图使用 `Cache/SetupPreviews`，可删除后重建，具体规则见[遭遇战配置UI](../../UI/crown-setup/crown-setup.md)。设置和语言继续使用PlayerPrefs；当前没有整场对局的保存与继续入口。

观察者知识及可见事件经`CrownWholeSettlementRules`选择完整模型，归属决定使用阵营完成状态或`UnoccupiedModels`中的中立外观，未知建筑也不借用某个阵营的模型；`CrownBoardController.DrawSettlementParts`交给池化`CrownVillageController`显示。据点建设提交后直接显示完成模型；原施工资源保留供预览与拆除等转场使用；总部完整帧沿原UV、Scale/Offset和目标模型宽度取景。

未占领图沿同一地表标注、母版和导出入口处理。通用Plan同时扫描完整模型JSON依赖，包含仅被布局引用的静态及未占领图片，不新增运行时遮罩或资源加载器。通用十字集落的Model/Transition配置继续提供整体组合与原转场；出生点沿用稳定ID village-spawn-4，基础SpriteKey指向Crown_Settlement_Unoccupied_Fort；唯一通配布局为CrownSettlementLayout_unoccupied_fort。该布局Models配置四阵营土堡，UnoccupiedModels配置无旗布中立图，DrawSize/DrawOffset与正面门洞共同配准，道路节点及连接复用一级总部接点。移除原出生院落两份地图布局与三套图片。

北境二升三沿原`CrownAnimation_HQUpgrade_Northern_2_3`正式资产播放八帧，首尾键为`Crown_HQ_Northern_2/3`，六个中间帧为`Crown_HQ_Northern_2_3_Build_01..06`，保留原升级总时长与事件管线。三本ModelSize/ModelOffset及布局DrawSize/DrawOffset与二本一致，基址共用；所有帧使用完整UV、Scale=1和Offset=0，不通过逐帧缩放/偏移掩盖配准问题。三本只配置门前及塔身两处旗布遮罩，保护新圆顶和宫殿玻璃原色；`WholeFrame`对首帧正式二本仍读取其原三旗布配置，中间帧沿三本外观及施工色板显示。无额外播放分支或第二套作者参数。

`CrownSpriteAtlasComponents.Extract`仅对每帧的整体平移量取整一次，再逐像素应用同一整数位移，保留图集原有邻接关系；源列中心落在半像素时也不逐像素四舍五入。完整母版、独立地表标注及导出输出继续沿同一源版本绑定，不从缩小运行图恢复原图。

`CrownTerrainLayout`持有道路纹理；地表边缘由`CrownAnimationResolutionAssets`在正式导出中读取逐图标注并写入运行PNG的Alpha，`Crown/VillageForeground`直接透明叠加到实际地图地表，草地与道路均可从边缘透出。运行时已移除草色判定、草地纹理重着色和对应材质绑定；原有底色残留清理仍使用独立的`_MatteFeatherUv`，不承担草地混色。`CrownMapPreview`复用同一运行图及染色，菜单与放置虚影使用相同画布范围。

`CrownAnimationResolutionAssets.GenerateSettlementGroundAnnotations/Start/Continue`从正式布局索引、`SharedGrassEdges`、实际DrawSize和施工Sequence推导图片与UV单元，生成可编辑标注后，正式导出只读取标注烘焙Alpha，再沿既有预乘Alpha降采样。临时读取布局表后恢复DataApi原有记录；初稿生成按图集单元隔离采样，导出不再重新识别草色。施工图集的建筑和工具主体保持黑色保护；林岭十字农庄施工图集残留的草皮薄边单独使用灰度过渡，不擦除主体。该过程不新增运行时遮罩、资源加载器或动画作者参数。

标注PNG位于`ArtSources/Animations/GroundAnnotations/`，路径镜像Resources相对路径；它是完整母版同尺寸的不透明灰度图，黑色保留、白色清除、灰色按比例降低Alpha。配套同名JSON的`Version/SpriteKey/SourceHash/Width/Height/RecipeHash`绑定版本、资源身份、原图、完整画布和UV/羽化需求。生成入口默认保留已有有效标注，显式overwrite仅重建指定图片初稿；像素校正直接保存PNG。Start在写输出前拒绝缺失、过期或画布不符的标注，烘焙时拒绝彩色或透明标注；manifest的`OutputGrassHash`同时绑定处理需求指纹和标注PNG的hash，因此修改标注会使缓存失效。原图查找限定`Originals/`，同名标注不会遮蔽母版；关闭SharedGrassEdges后重新导出可从完整母版恢复。当前提供像素标注输入，没有新增矢量绘制界面；标注范围和制作要求统一见[据点美术制作](../../../../.codex/project-files/skills/edit-settlement/art-pipeline.md#逐图地表标注与前处理)。

林岭帝国、共和国与哥布林普通建设图集只保存透明的施工主体及贴身工具，`ConstructionRegion`可覆盖完整画布，固定村落由当前完整底图提供。北境四条建设路线保留完整村落母版，目标外观沿基础外观的`ConstructionRegion`配置`ConstructionFullFrame=false`，由既有区域施工分支固定井、田圃和其他背景，正式Sequence为九帧，首尾引用基础/目标模型，中间引用独立地基、墙身、屋架、铺顶、安装及收尾画面；帧时序和音效事件与其他阵营同路线对齐，完整UV、同比例、零偏移。北境田地及全部施工整图包含土豆、甘蓝、叶缘霜雪与垄间薄雪，作物仍为完整图内绘内容；南北长形村庄共用Sprite与动画，锚点和道路仍分别读取各自布局。整段Scale/Offset在正式Sequence中维护，未增加建筑槽位或围栏摆放生命周期；最终收尾直接显示目标完整模型。

共和国总部的正式升级Sequence首尾直接引用对应等级静态SpriteKey，中间使用各自3×2完整建筑施工图集；所有帧Scale=1、Offset/GroundMotion为零，保留原时序及现有资源准备/释放合同。施工画面对应主厅上层/三拱廊或双前阁楼的增建；准备与撤架/收梯画面复用正式主体。完整图和图集各自保存绑定母版的全黑地表标注，总部SharedGrassEdges仍关闭。动画参数直接维护正式资产，未添加生成参数的Editor脚本或运行时施工分支。

`CrownVillageController.WholeAppearance`将`ConstructionTintPalette`绑定到独立的`_ConstructionAccentPalette`。`Crown/VillageForeground`对已配准施工帧按该色板识别布料，使用完整施工单元，不套用静态建筑的TintRegions或SolidAccents；静态底图继续使用自己的染色区域。总部完整升级帧沿相同施工色板，三阵营当前使用青蓝源布料。

`WholeModel`与`WholeTransition`修改材质后同步到控件实际渲染材质，保证遮罩派生材质使用当前状态。完整图转场在起止时直接选择源/目标静态图，结束后不再从旧源图取边缘Alpha；建设、取消与拆除预览的端点因此与对应静态图一致。

资源沿`ResourceApi`及`FrameAnimationResourceScope`准备和释放，视图持有正在显示的动画Sprite租约。完整原图保存在Assets外，运行图经`CrownAnimationResolutionAssets.PlanSharedSprites/Start/Continue`按实际最高地图缩放需求导出，沿原manifest记录hash、GUID及尺寸；不额外叠乘精度。核查入口`CrownWholeSettlementVerification.Run`使用隔离编辑场景、实际林岭坐标、地形和池化视图，覆盖完整状态、染色、顶层标记及全部施工/总部帧。

共享PNG的离线需求取所有实际消费者的最大值：除地图模型/正式Frame.Scale外，图集按SourceUv单元反推整图需求，直接加载完整模型的菜单预览按preserveAspect后的实际宽高核对。原图不足时保持原尺寸；导出后的PNG还需由Unity同步导入并验证实际纹理尺寸，不能以文件尺寸替代Importer验证。[据点Skill](../../../../.codex/project-files/skills/edit-settlement/SKILL.md)维护制作与归档操作，[据点总览](../../../Project/Settlements/index.md)维护空间/玩法身份、路线及覆盖，不建立另一套配置源。

彩色地表的Editor导入统一调用`CrownTerrainAssets.ConfigureTerrainSampling`：完整Kaiser Mipmap、Trilinear、零Mip Bias、sRGB、Clamp、非二次幂尺寸保持与不可读CPU副本。`CrownUiEditor.ImportArt`在UI默认设置前分流地表，`CrownAnimationResolutionAssets`的图片导入和导出后配置共用该入口；旧地形库构建不再关闭草地／水面Mip，也不重置已量测的尺寸上限或压缩。该规则限定地表图片目录，不用于UI、单位模型或运行时生成的地形状态／遮罩。资源仍按原ResourceApi共享和释放。

该验证入口可传入输出目录和`footprintGuides`，按实际模板足迹叠加诊断边线，上格采用不同颜色，并导出普通倍率全景及模型细节以核对草地和道路接触处。`detailPixels`控制固定取景范围的模型及施工帧像素边长；1200对应地图6倍显示，默认600保留原验收精度，未占领完整图也按相同取景输出。验证对象和相机放在独立PreviewScene中，结束时关闭该预览场景，不要求保存未命名场景或切换当前活动场景；切换截图尺寸前先解除活动RenderTexture绑定，再释放旧目标。边线仅用于编辑态原位核对，不参与正式模型、围栏生成或战场渲染；美术轮廓保留俯视透视压缩，不要求逐边贴格线。

`Run`另外以透明底图隔离普通施工主体，逐帧比较红/蓝玩家色，避免固定村落旗布造成假通过；共享院落的建设、取消和拆除使用战场相同的完整图分支核对源/目标像素端点及过程中染色。`MeasureLayoutGeometry`按实际DrawSize/DrawOffset测量Alpha包围与逻辑占地的侧向、前缘及顶部外伸，输出CSV和绿色占地、蓝色矢量道路诊断图；顶部外伸单列，不直接解释为地面越界。

实际疆域由对局 singleton 的 `State.Territory` 按玩家槽位记录，并同步到各玩家 Entity 的疆域组件，同阵营玩家独立。阵营地表是独立外观投影：阵营JSON提供覆盖纹理，`CrownTerritoryListener` 在据点变化时标记最大影响范围，播放列表完成后经 `CrownTerritoryRules.FlushDirty` 局部提交阵营影响，`CrownFactionTerrainLayout.Update/Bind` 消费已提交数据，沿原地形Shader的阵营权重播放外扩渐变；传播统一读取CrownPresentation.TerritorySecondsPerCell，正式配置、默认值和无配置回退保持一致。旧序列化字段TerritoryTransitionSeconds通过FormerlySerializedAs迁移。Update先将实际变化单元格标记到复用缓冲，再确定来源中心并计算各标记格的距离；未标记格保持原样。TickTransition累计实际秒数，以格中心到源据点中心的欧氏距离乘每格耗时作为到达延迟，再在一个格距离的波前宽度内对各格阵营权重做SmoothStep混合；不按本批最远距离归一化，因此范围不同仍保持固定格速。TransitionRemainingSeconds按实际未完成格计算剩余耗时。占领旗帜落地后先让棋盘消费疆域更新，再等待Factions.IsTransitioning结束；等待不向后续事件积累时间，跳过仍直接完成。战场整图的 `MapTerrain` 使用 Controller 持有的运行时地形材质，整图渐变开始时保留旧缓存并生成目标缓存，动画期间只按动态权重推导的进度混合两端，保留原地面纹理，结束后直接使用目标缓存。临时源缓存沿RenderTexture池分配/归还；带作者装饰的逐格地图沿原直接采样路径。占领时旗帜落地即提交传入据点的周边范围并清除对应脏标记，入口及快照规则见[玩家实体与疆域](../player-territory/player-territory.md)。单据点贡献由扩散半径减最近占地距离再加单位贡献组成，普通据点范围随繁荣扩大并含满繁荣奖励；总部不依赖繁荣即使用完整范围。地表先按玩家独立竞争，再将获胜玩家映射到阵营纹理；仅同一玩家的据点贡献叠加，同阵营玩家不合并，总分同分时比较最近贡献据点，仍相同时按玩家槽位稳定顺序。中立村庄以固定基础范围作为中立竞争项参与计算，胜出时显示默认地表；未知据点独立编码并排除，不与中立混同，不消耗战斗随机数。

战场更新使用表现帧保存的外观投影或当前已提交的观察者投影，视野更新事件沿观察者Intel中的归属/繁荣刷新输入，迷雾外的未知变化不会进入派生贴图。预览和地图编辑器使用已配置归属，并按同拥有者总部模板推导阵营。道路、拓扑、地形规则及建筑权威状态没有第二份副本。

疆域竞争同时生成各玩家独立影响强度，按当前观察者已提交知识保存于PlayerWeights；八个玩家与中立强度分组打包到线性浮点纹理。Shader在格内连续插值，比较最强两方定位等影响轮廓，以差值梯度推导边界距离、转向与各侧占比，不再沿单元格边描线。地表在分界处按像素足迹抗锯齿，不以噪声扰动疆域形状。CrownFactionTerrainLayout持有当前、渐变来源和目标影响场，边界变化也触发原地表版本；同阵营占领只改变边界时仍沿同一外扩节奏渐变。Shader沿边界横截面与稳定地图坐标采样各阵营独立纹理，用平移补丁衔接纵向重复，并避让道路、水面和桥面。北境雪脊横截面内厚外薄，道路密度决定雪肩截面及朝向，地图空间光向保持固定。专用纹理经原ResourceApi和调色板加载，共用既有采样器，不生成逐格装饰对象。

派生归属贴图、覆盖Texture2DArray和GPU地表缓存由原CrownTerrainLayout持有并Dispose；ResourceApi加载唯一资源键，调色板统一采样格式及Mipmaps，归属与阵营纹理共用采样器控制材质预算。`Crown_FactionTerrain.cginc`沿原paintedField的地图坐标平移补丁实现跨格连续，统一平滑边界混合阵营与默认材质。纹理梯度/Mipmap等级从连续地图坐标计算，在补丁/相位切换前固定，避免隐式导数将UV跳变显示为细网格接缝。整格树林独立合成预乘Alpha缓存，接收格不裁断树冠。道路或阵营/繁荣版本变化才重烘焙缓存，缓存沿既有地图美术预算生成并受纹理边长上限约束。

连续地表的`Textures.FieldScale`由`CrownFactionTerrainLayout.Bind`传入`_FactionFieldScales`，原`factionField`以各阵营密度缩放地图坐标及连续梯度，再选择Mip和混合材质。共和国Road配置更密的采样，道路与院落统一显示更小石砖；其他阵营沿原密度。此配置不改变道路几何、桥面或图集UV。

森林沿原CrownForestLayout.Generate/Prepare选择整格模板、绘制透明缓存，再由CrownBoardController.Refresh交给战场独立森林层。地图拓扑建立时记录真实共边外缘；按观察者已知阵营选择集合，以稳定地图哈希和权重排序候选，通过迭代回溯满足共边模板ID不重复及各模板条件。对角不排重；没有可满足的组合或超出搜索预算时明确报错，不以重复或破坏条件降级。

DrawingRect以ContentBounds约束整个树群，必要时等比适配，脚线不越下框、顶部仅少量外伸；左右收束仅用于对应真实外缘，内部格线不参与。每格只生成一个绘制四边形，按行列顺序保留树群前后覆盖，连续相同图集及描边参数形成子网格批次，材质缓存以图集与描边参数共同索引；描边取样限定在该模板UV内，不读取邻模板。没有逐树候选、跨树间距搜索或逐树GameObject。临时网格列表与派生材质字典复用SimplePool；网格、材质、CommandBuffer和缓存随地图Dispose。绘制命令显式设置目标、视口及投影，恢复原RenderTexture.active；GPU表面丢失时重新创建与绘制。

战场以 _ForestOpacity、_RockOpacity 关闭地表内的树林和岩体贡献，沿现有 Tiles 列表池化显示完整树群及透明岩体，与据点和单位共用 CrownSpriteOrder.Cell 格深度：下格覆盖上格，同排右格覆盖左格；同格单位位于静态主体上方。据点取占地左下脚点。树林复用原图集、模板 UV、轮廓描边与材质缓存，模板变化才重绑条目；岩体使用原地表 Shader 的独立透明分支，沿原阵营材质权重更新。Ghost、Fog 与交互前景仍位于其上；地图预览保留地形合成路径。归属/繁荣版本未变时复用派生模板，变更时重新选择和烘焙；地形编辑重建时重新判断边缘和 RequiredCells，不另建玩法状态或消耗战斗随机数。

CrownForestCompositionVerification.Run覆盖各集合模板数量、ResourceApi加载、每森林格唯一树群、共边排重、内部模板、通用邻格条件、孤格/窄带/孔洞/地图边缘、确定性、无变化缓存复用、归属变化刷新、GPU表面重建及实际地图，并读取实际合成像素和导出预览。
`CrownFactionTerrainVerification.Run`覆盖半径、占地距离、叠加、同分、回退、易主/繁荣、迷雾和缓存复用，检查旧JSON的默认采样密度、非法密度及图集限制，并核对材质实际绑定；同时导出普通与最高倍率的实际材质交界图。据点全状态与施工帧沿原CrownWholeSettlementVerification验证，背景同步为相应阵营地表。

安塞列岛地图与加成据点：

`CrownAnseIslandsAssets.Build` 是本图作者入口，沿既有Clone、验证与Unity序列化管线更新本图。地图重建保留实例ID、建设数据及经济字段，按作者布局迁移实例，并从正式模板重建成员格；缺失模板才补建。普通村庄保留历史空间ID `anse-village-l-3`，Footprint为完整方形，玩法模板的ShapeTag为Square，已占领模型、布局索引及施工资源不变。地图作者将村庄支路按完整对称轨道写入Terrain；布局`CrownSettlementLayout_anse_village.json`单独引用`Crown_Settlement_Unoccupied_AnseVillage`，其绘制范围按完整村落配置，院内节点连接南北开口，矢量支线通向主屋、附屋和井边。`CrownSettlementMenuDefinition.BonusKind` 明确标记四种来源，沿[单位加成规则](../unit-bonus.md)接入原建设/属性管线。

四角主岛的普通村庄位于大本营向外角及向地图中央的两个对角岛缘，布局按四岛镜像配置。`Map`提供相应的两侧初始部署位置；`RelocateContent`按拥有者及该拥有者的单位列表顺序应用布局坐标，保留原单位身份、拥有者、生命与护盾，数量与作者布局不符时拒绝重建，避免遗漏或覆盖额外单位。

四个模板各有empty/一阶/二阶模型、两条Build、两条Cancel、四条Demolish（包括施工中易主）。正式Body动画和独立绘制施工clip分离；布局Models非空，Build走WholeConstruction，取消/拆除沿当前整图BodyPose。每类布局同时配置中立UnoccupiedModels。静态和施工结束共用Frame_01/05/09，不通过重复文件模拟衔接。

新资源使用现有CrownAnimationResolutionAssets原图、逐图标注和导出管线；通用CrownSpriteAtlasComponents.Register只按显式像素landmark平移图像，不修改动画参数。基础产出沿实例配置读取，升级不增加基础产出，建设与升阶在提交当回合立即完成，升阶不检查总部等级。

地形由等大的外围岛形、双格桥路、四方岛中段单格道路和Forest组成。四方岛功能据点紧邻道路，据点之间由树林分隔；桥头保留开放落脚区，中央T形支路保留双格。植被以整组镜像及旋转位置写入Terrain；任一对应位置与保护区冲突时跳过整组，从而同时保护现有据点、部署位置与地形对称。单位占地的Y方向与建筑成员不同，验证导航时沿公开FootprintCost读取，不自行假设锚点朝向。

`CrownAnseIslandsAssets.VerifyLayout`在原隔离配置Scope内检查地形对称、据点陆地与正式目录校验，核对两人/四人各启用位置及阵营的总部模板与部署，导出公开导航成本、正式编辑态地图/配置页预览及普通村庄各阵营的空置、农田、商站和未占领表现。验证同时核对每处村庄只有一个连续道路接触面且没有断接，移除拐角道路的对照地图须恢复两个接触面；结果写入`village-road-connections.csv`，并输出出生岛细节及林岭地图回归预览。导航、地形防护和隐蔽仍走原规则，预览使用原CrownMapPreview及CrownSetupMapPreview，没有本图专属寻路或渲染生命周期。

草地上层由 `CrownTerrainLayout.Meadows` 持有，复用 `CrownForestLayout` 的草地模式及现有模板数据、选取和合成入口；正式集合来自阵营 JSON 的 Meadow，中立回退读取 CrownMeadowTemplates_Neutral。地图中的 Plain 格排除建筑锚点及成员格后参与，按稳定坐标散列先决定空位，再按各模板 JSON Weight 相对权重选择非空模板并执行共边排重；Weight 控制非空集合内的相对频率，模板在全部可铺设格中的目标频率还需乘以非空概率，实际有限地图受共边排重约束影响；回溯跳过已固定空位，不消耗战斗随机数。源图通过 ResourceApi 读取，复用既有预乘Alpha材质合成为 _MeadowSurface，在道路、地貌及建筑之前叠加到原地表。观察者地表版本变化时重建，稳定状态复用；材质字典、命令缓冲、网格和缓存沿原 Dispose 释放，不生成逐格对象。旧随机草簇/碎石状态编码、草石/岸石采样循环、GrassDetailOpacity及其材质绑定已移除；显式山地/丘陵与作者地形不受此清理影响。
`Crown/据点模型预览`提供只读Editor窗口：左上切换按阵营或按据点查看。据点分类、模型卡片和详情同时显示中文与英文名称，搜索兼容英文；按阵营分类另列“中立 / Unoccupied”，按据点查看同时列出正式阵营与未占领外观；中立卡片不提供建设动画；名称通过现有本地化表解析，旧模型的字面中文名称回查其玩法模板或同名译文。按阵营列出该阵营总部各等级及据点全部完成状态，总部固定排在最前并按等级升序展示；按据点比较各阵营；相同地图映射去重，不同布局保留独立条目。玩法模板通过`VariantModelIds`关联的朝向合并为同一分类及卡片，点选后在详情上方用双语页签切换同阵营、同建设状态的朝向。切换朝向释放旧预览与动画引用，回到新朝向的完成模型，并展示其正式建造与升级路线；未由配置关联的独立模板保持独立。动画支持播放、暂停、重播、循环、速度与时间定位，并可返回前页恢复列表位置。共享外观仍按正式阵营路由展示，不生成新模型。

链路：`CrownSettlementModelsWindow`在隔离配置Scope中读取阵营、空间模型、玩法模板允许的模型变体、布局状态及过渡表，使用`CrownWholeSettlementRules.TransitionClip`解析实际动画；`CrownSettlementModelPreview`在独立预览场景复用`CrownVillageController.WholeAppearance/WholeFrame/WholeConstruction/WholeTransition`，动画资源由`FrameAnimationResourceScope`持有。浏览器不写回正式配置，不在窗口重绘时重复解析CSV或分配缩略图；只绘制可见卡片，缩略图有缓存上限。切换详情、返回、刷新、进入Play和关闭/重载时清理预览与动画引用，视图先关闭销毁，再释放资源Scope。缩略图和详情按生产SpriteRenderer刷新后的实际世界边界居中自适应取景，并保留安全边距；建造动画在切换路线时汇总完成模型与整段正式帧的边界，整段共用固定镜头，避免逐帧缩放或偏移。这里只调整Editor相机，不改变游戏内布局与模型尺寸。该工具只在Edit Mode播放，不启动对局。
## 3. 所属GameStage

沿用Setup、CrownBattle和CrownMapEditor。Crown数据组加载索引、模型与动画配置；战场LoadItem准备资源Scope，关闭先清空显示引用、回收池化条目，再释放Scope。没有新增Stage或独立建筑拼装生命周期。

`CrownSettlementTemplateCsvData.ModelId`保留默认空间模型，选填`VariantModelIds`以分号收录其他空间模型；`AllowsModel`同时参与目录、实例及编辑校验。安塞小村庄登记南、北、西、东四个模型，玩法ID仍为`anse-village`。`CrownMapEditingRules.SetSettlementVariant`沿原事务更新空间模板，恢复玩法身份，撤销/重做与克隆保存沿原地图链路。四份布局JSON分别维护出口与内部矢量道路，东向读取西向图片/动画并启用MirrorX，节点及曲线坐标同步镜像。

安塞村庄正式54个`CrownAnimationData`资产覆盖三原画朝向、三阵营、两路线的建设/拆除/取消；东向共用西向。建设与拆除均为8个不同全幅资源键，建设每帧0.45秒，与大本营施工节奏一致；拆除每帧0.22秒，取消为5帧回退。商站帧只引用独立`Trade_Build`图，农田帧只引用`Farm_Build`图；两者共用基础端点，各自衔接完成状态。正式Sequence是唯一运行配置。
