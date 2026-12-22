# 地图内容与据点配置

## 1. 核心数据来源

### 1.1 Component

据点当前城防及上限保存在战斗状态的 `CrownBuildingState`，观察者通过 `CrownSettlementKnowledge` 保留最近观测到的值。

`CrownBuildingState.DefenseDamagedSinceTurnStart` 在城防实际承伤时置位。归属者下一次回合开始时，`CrownSettlementDefenseRules.Recover` 根据该标记决定是否按上限比例恢复并封顶，然后清除标记。旧存档缺少该字段时使用默认值。

`CrownBattleComponent`保存战斗、表现时钟、地形派生资源和观察者知识；`CrownMapEditorComponent`保存地图草稿及菜单工作副本。阵营外观从现有归属、总部等级和完成阶段推导，不建立另一份建设状态。

活动地图的单元格、移动层和据点导航数据由 `CrownNavigationCache.MapInfo` 分层维护，并在地图加载阶段校验、恢复或生成磁盘缓存。结构、版本与动态状态边界见[地图单元格与寻路缓存](../map-navigation/map-navigation.md)。

### 1.2 Csv和ScriptableObject配置项

`CrownHeadquartersCsvData.DefenseByTier` 按本级指定各总部家族的城防上限。普通据点通过 `CrownSettlementTemplateCsvData.MaxDefense` 配置上限，零值表示该模板无城防。

`CrownSettlementTemplateCsvData.RecruitmentEnabled`是据点生产资格的布尔配置，安塞列岛全部据点模板启用；生产资格不读取普通据点等级。`CrownMapCatalogData`提供地图、逻辑占地和原有模型尺寸、偏移；建设路线仍由`CrownSettlementTemplateCsvData`和`CrownSettlementVisualCsvData`定义，规范状态及过渡继续使用`CrownSettlementModelCsvData`、`CrownSettlementTransitionCsvData`。

`CrownSettlementLayoutCsvData`仅保存`Id/MapId/TemplateId/JsonKey`索引，精确地图映射优先于`*`。林岭与安塞当前摆放建筑均映射完整阵营模型；安塞四类加成据点和四向村庄使用六阵营的完整状态图。安塞小村庄的中立图与六阵营各状态均通过 `MirrorX` 复用西向模型生成东向外观。出生土堡统一使用中立与六阵营模型，总部使用对应阵营等级图，中央城镇沿用稳定的地图实例与空间身份，`Models` 登记六阵营各三阶，图集用 `ModelUv` 选取整座城镇，狼人使用各阶段独立整图。通过 `UnoccupiedModels` 绑定中立整图。按 `ShadowKey` 或精灵名查找独立的墙脚、建筑与雕像基座阴影标注。中央城镇的 `RoadNodes` 与 `RoadLinks` 维护四门接入和绕雕像的两侧车道，图集透明区域显示地图道路。林岭左下、右上的长形村庄布局共同登记沙漠游牧民的 `empty`、`granary`、`market` 三张整图，各自沿原模板放置。普通据点使用通用烟雾和锤击效果，在演出中切换整图。JSON由`CrownSettlementLayoutDocument`读取，版本为`Version=2`：

| 字段 | 语义 |
| --- | --- |
| LayoutId / Placeholder | 配置身份及占位模式 |
| Models | 按`Faction/State`选择完整图片；普通状态是排序后的完成VisualId集合，空置为`empty`，总部为`tier-等级` |
| Models.ModelSpriteKey | 完整模型资源键 |
| UnoccupiedModels | 独立未占领完整外观；按TemplateId精确匹配，未匹配时读取`*`项，复用完整外观的尺寸与偏移字段，不继承功能建设状态 |
| UseSharedTransitions | 旧资源的图集预览字段。普通据点战场演出读取状态边与完整模型 |
| Models.TintRegions / TintPalette / SolidAccents | 玩家色区域与原图红、蓝绿、哥布林绿或局部材质染色；屋顶保持原色 |
| Models.ConstructionTintPalette | 可选施工染色底色；0沿用静态模型，1红、2蓝绿、3哥布林绿。兼容共和国原总部施工红旗，不改图案或陶瓦 |
| Models.ConstructionAnimationId | 总部升级动画键。普通据点运行时只使用完整状态图 |
| Models.DemolitionAnimationId / CancelAnimationId | 旧图集引用，普通据点战场和模型窗口统一使用烟雾转场 |
| Models.MirrorX | 完整模型与施工一起镜像；静态、动画及玩家色共用同一UV翻转 |
| Models.ConstructionRegion | 普通据点完整施工使用归一化整幅区域 (0, 0, 1, 1) |
| ContentBounds | 模板单元内有效Alpha轮廓矩形，坐标向右、向下；用于整组脚线、顶部和真实外缘约束 |
| DrawSize / DrawOffset | 可选完整画布覆盖值；未配置沿用地图模板；占位图可按阵营保存原画布范围 |
| ConstructionFullFrame | 普通据点的建设片段使用完整模型画布。帧采样可为独立图或一个图集单元，统一 Scale=1、Offset=0 |
| SharedGrassEdges | 离线导出时读取完整模型及施工帧各自保存的地表标注并烘焙Alpha；不是运行时草地采样、通用铺地或植株生成配置 |
| RoadWidth / RoadNodes / RoadLinks / RoadPaths | 道路宽度、节点图和矢量线 |

林岭 V5、V6 共用 `CrownSettlementLayout_forest_farm`，沙漠游牧民按 `empty`、`mill`、`post` 解析完整农庄图。两处均使用原有的 `village-cross-farm-5` 空间模板、布局道路和 `forest-farm` 互斥建设路线。

`RoadNodes.Position`使用锚点相对格坐标，X向右、Y向下；只有`ConnectExternal=true`的节点允许外接。`RoadLinks`显式引用节点名。`RoadPaths`以`Start/Commands/Closed/Width`描述矢量线，`L/Q/C`为直线、二次和三次贝塞尔；矢量线自身不创建出口，零出口合法。节点与曲线共同进入既有道路纹理，配置不改变逻辑占地或寻路。

`CrownBuildingRoadLayout`在有布局路径的建筑占地内屏蔽格网道路，院内使用节点和矢量线。带地面透出区域且没有布局路径的旧模型可以露出下方的格网道路。建筑地面标注控制透明区域，地形材质绘制该区域内的完整道路。

既有`_BuildingRoads`派生纹理的R保存原覆盖场，G保存占地，B保存以格为单位的有符号边缘距离带，A保存院内到地图道路的样式权重。接入段的半径与样式权重共用按路径长度计算的平滑插值，并在外部道路覆盖段内完成匹配；目标路宽既可宽于也可窄于院门，短连接限制变化斜率。内部链接与矢量线使用院内样式，桥头使用地图样式。交汇处在距离带上执行原闭运算并同步原覆盖场，保留可供路肩起伏的范围，不增加纹理或序列化配置。

`Crown_RoadField.cginc.roadEdgeSettings`统一地图路与据点路的地图坐标粗噪声、细噪声和羽化参数；`buildingRoadCoverage`从距离带恢复边缘场，并按样式权重逐渐匹配地图路的起伏与软边。地图路与据点路仍沿各自几何生成路面，再在共同边缘规则下合成；不将已经裁成窄带的旧Alpha遮罩直接作为接入边缘。

`CrownBuildingRoadLayout`把建筑旁连续道路按接触面分组，每组只生成一次外接。对角相邻的两个接触格，仅在所有建筑占地外存在连接两者的道路或桥梁拐角格时合并；拐角是平地或被建筑占用时仍分开，避免连续支路绕村庄重复接入。

外接出口落在实际院门或其外侧延长线上，院内链接穿过门洞。安塞征募所沿前侧右门接入营房，铸剑所接向炉房，医馆和铸甲匠通过门内节点续接诊疗入口与工棚。四类布局各有 21 张已占领状态图，按各自的 `DrawSize` 和 `DrawOffset` 对齐墙脚。狼人日间与月圆共用各级绘制参数，`TintRegions` 限制旗布染色。院心和入口留透。中立图使用布局的 `RoadNodes` 和 `RoadWidth`。四类已占领外观在 `Models` 内按图覆盖 `inner-gate`、`yard` 和建筑终点，窄门另配 `RoadWidth`。外接点 `gate` 和连接关系 `RoadLinks` 共用。`CrownBuildingRoadLayout`从相邻连续路面推导局部横截面。相邻两车道须共同形成 2×2 路块才计入宽度，避免把穿过路口的单行道路长度算成路宽。多格路沿入口投向路面中心线，单格和多格道路的连接半径均从门口原宽平滑过渡到收边后的路宽。外接段先沿院内链接的出口方向伸出，再避开本建筑主体，靠边保留窄通道以适配临岸入口；落脚处沿可用外部道路向前延伸，再将接头作为内部折点用二次贝塞尔曲线倒角，逐渐转入外部道路方向。延伸段须全部位于建筑占地外的道路或桥梁，空间不足时保留原接入；倒角沿可通行地面采样，空间不足时缩小弧线，不改变规则地形。

地表与建筑地面共用`Crown_RoadField.cginc`。普通单格路沿既有密度阈值；仅有两个垂直方向道路邻居的单格转角在格内平滑混入四分之一圆弧。格边沿用相邻格共享的道路密度，圆弧权重随宽路影响增加而减弱，再统一应用阈值、噪声与羽化。`wideRoadAmount`遍历平滑核能够覆盖当前位置的所有相邻完整道路块，不以当前位置所属格是否为道路或宽路作为裁剪条件，连续推导宽路强度并提高边缘阈值，使多格道路的外缘约收至边界单元格内40%，保留地图空间噪声。不同宽度通过同一密度场渐变，不按单元格矩形裁边；桥面几何仍沿原分支。

道路场在地图边界外通过钳制采样延续最靠边的有效道路；密度、宽路与末端判断共用这份虚拟延伸，边缘道路铺满至边界并视为通往地图外，不在那里收尖。虚拟道路仅影响渲染，不创建地图外通行格。`roadEndTaper`沿用既有道路与建筑派生遮罩判断地图内部真实末端；已有外接道路覆盖的落脚格不再作为断头路收尖。内部普通末端和孤立路格仍变细收口，收尖影响在局部范围边缘平滑回到原道路场，避免裁掉相邻转角或支路；不修改逻辑道路、通行规则或配置格式。

`CrownBuildingRoadLayout`也在同一派生道路场内处理桥头：按连续桥梁端面分组，从桥面完整宽度出发，推导相邻道路的中心线及收边后宽度，再以平滑半径和中心位移连接陆地路面。桥两端及横纵方向共用流程，不改变桥面、护栏或规则地形；没有建筑但存在桥梁的地图同样生成该派生纹理，仍由原TerrainLayout释放。

建筑摆放、重复围栏、挂件和通用地表/种植物配置已移除。作物、灌木与适量旗布直接画入完整模型，状态旗使用独立 SpriteRenderer。`CrownAnimationData.Sequence`是帧键、UV、Scale/Offset、逐帧时间和事件的唯一动画配置源；总部通过`CrownHeadquartersCsvData`路由原有模型键与升级动画键。帝国、共和国、哥布林和北境之民的总部静态图及施工帧按本阵营共用方形绘制范围与锚点。`CrownVillageController.WholeFrame`按正式序列取整帧或图集单元，四个阵营两段升级的 Scale 与 Offset 分别为固定尺度和零偏移，首末帧直接引用静态等级键。

建筑模板的`ClothBrightness`保存染色布料的局部亮度校正，未配置时沿用原亮度；配置校验拒绝非有限值及合法范围外的值。`CrownPlayerColors.ConfigureVillage`将其绑定到原建筑材质，地图、施工及生产头像沿原视图继承；`CrownMapPreview.RenderBuilding`同样读取该模板字段。Shader在原染色遮罩内、Gamma空间中校正染色结果，保留源图褶皱与非染色材质，不改变玩家色定义或单位材质。帝国总部三个模板使用相同校正，其余建筑维持原值。

`CrownFactionCsvData.TerrainJsonKey`将每个阵营关联到`Data/FactionTerrain/`下的独立JSON，`CrownFactionTerrainDocument`经ResourceApi读取并校验身份、版本、类型唯一性和资源键。`CrownFactionTerrain_Neutral`的`Textures`必须覆盖完整地形枚举；阵营`Textures`只列出专属覆盖，`ResolveTexture`对省略项返回同地形的中立配置，包含其采样密度。已配置但缺失的资源报错。地形类型和移动规则保持原值。

帝国使用专属 Plain 与 Road 底纹。`RoadStyle` 沿现有道路场提供轻量地表混合、路肩起伏及跨归属渐变，`BorderSpriteKey` 则提供疆域草沿。地表绑定从中立配置读取 Plain 和 Road，分别用于 `_GroundTex` 和 `_RoadDirtTex`。中立土路使用专属底纹，路肩和跨归属渐变由同一套 `RoadStyle` 控制。共和国与哥布林各有专属草地。森林不再经Textures映射单棵树图集，由 Forest 配置模型与格内固定摆位。所有贴图经ResourceApi读取并导入为单Sprite，原图、运行图及导出记录由现有CrownAnimationResolutionAssets维护。

无阵营边界同样读取`CrownFactionTerrain_Neutral`；阵营省略边界纹理时使用中立边界及其样式。`CrownFactionTerrainLayout.BuildPalette/Bind`仅为阵营 `Textures` 显式列出的地形绑定覆盖图层。省略项保留原地形颜色，交界处仅按已配置阵营的权重混合。中立材质和边界仍使用既有纹理数组，并显式绑定阵营映射、采样密度、玩家阵营及中立图层数组。森林由完整树群模板提供UV和对应阵营Atlas；中立树群Atlas读取中立地形表，阵营省略Forest模板时使用该中立模板。配置中的阵营Forest纹理若与自身模板不符则校验失败，避免只替换图集却丢失模板UV。中立取全部阵营外观权重的余量。

`CrownTerrainLayout.BindRocks`在复制地形材质后显式调用原`Factions.Bind`上传数组，再启用独立地貌分支；战场初次绘制、数据刷新和疆域渐变均使用此入口。SpriteRenderer路径不依赖材质复制隐式传递数组。`factionObject`先按地形读取中立图层，再应用对应阵营图层，战场中的独立岩体仅用于山丘。

表中列出地形配置的资源键。相同键表示共享中立版本，北境道路显式引用原浅土路资源键。山丘取岩体图集下排，森林使用完整模板图集。`Mountain` 保留配置中的图集键，地图上的山形由 `CrownMountainSurface` 生成。

| 地形 | Neutral | Empire | Republic | Goblin | Northern | DesertNomads | Werewolf |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Plain | Crown_Terrain_Neutral_Grass | Crown_Terrain_Faction_Empire_Grass | Crown_Terrain_Faction_Republic_Grass | Crown_Terrain_Faction_Goblin_Meadow | Crown_Terrain_Faction_Northern_Snow | Crown_Terrain_Faction_DesertNomads_Sand | Crown_Terrain_Faction_Werewolf_Grass |
| Road | Crown_Terrain_Faction_Neutral_PackedRoad | Crown_Terrain_Faction_Empire_RoadEarth | Crown_Terrain_Faction_Republic_RoadSetts | Crown_Terrain_Faction_Goblin_RoadGravel | Crown_Terrain_Faction_Northern_RoadGrit | Crown_Terrain_Faction_DesertNomads_RoadSand | Crown_Terrain_Faction_Werewolf_RoadClay |
| Forest | Crown_ForestTemplates_Neutral | Crown_ForestTemplates_Empire | Crown_ForestTemplates_Republic | Crown_ForestTemplates_Goblin | Crown_ForestTemplates_Northern | Crown_ForestTemplates_DesertNomads | Crown_ForestTemplates_Werewolf |
| Hill | Crown_Terrain_RockAtlas | 中立 | 中立 | 中立 | 中立 | 中立 | 中立 |
| Mountain | Crown_Terrain_RockAtlas | 中立 | 中立 | 中立 | 中立 | 中立 | 中立 |
| Shoal | Crown_Terrain_Shoal | 中立 | 中立 | 中立 | 中立 | 中立 | 中立 |
| Water | Crown_Terrain_Water | 中立 | 中立 | 中立 | 中立 | 中立 | 中立 |
| Bridge | Crown_Terrain_Bridge | 中立 | 中立 | 中立 | 中立 | 中立 | 中立 |

| 阵营地表字段 | 语义 |
| --- | --- |
| Version / Faction | JSON格式版本及阵营身份 |
| Variants | 可选地形配色。Key 在阵营内唯一，Tint 为不改变透明度的 RGB 乘色。空键恢复原色 |
| BorderSpriteKey / BorderWidth / BorderOpacity | 本阵营独立边界纹理键、地图空间边缘宽度及混合强度；阵营省略纹理时使用中立边界及样式 |
| SnowCover | 雪地起伏、路肩雪脊、路缘薄雪与岸边积雪的表现强度 |
| Meadow / MeadowTemplates | 可选草地上层模板集合，复用树林数据格式。省略时回退到中立；`Meadow.EmptyProbability = 1` 可只配置留空概率，整块平地省略草饰，道路草沿随该阵营权重衰减 |
| RoadDecorations | 可选的独立道路装饰集合，共用地表模板格式。每个合格路格按 `EmptyProbability` 决定是否留空，再从非空模板选一组。模板 `RoadsideOffset` 控制装饰沿路肩偏移的格距 |
| RoadStyle.MaxWidth / RoadStyle.WideMaxWidth | 普通单格路、并排宽路的可选视觉宽度上限，单位为地图格。零沿用原道路阈值，交叉和桥头保留原拓扑与接入形状 |
| RoadStyle.TransitionLength | 两种道路样式跨疆域的完整过渡距离，单位为地图格。双方取较长的过渡距离并以疆域线为中心。启用道路视觉覆盖时，省略该值使用默认过渡 |
| RoadStyle.SmoothOutline | 启用时，主路和院门接路按确定的路形与柔边绘制，取消轮廓噪声、随机偏移和路肩扰动。按两侧道路样式权重渐变，缺省沿用原样式。 |
| RoadStyle.WheelRuts | 从零到一控制可选的车轮压痕。零关闭压痕，沙漠游牧民窄砂径使用此设置 |
| RoadStyle.GroundCompaction | 可选的压实地表权重，控制道路底纹与 Plain 的混合。帝国和中立土路少量混入相邻地表，沙漠小径以砂面为主，院落可继续使用 Road 底纹 |
| RoadStyle.EdgeWidth / RoadStyle.EdgeDepth | 压实小径单侧坡面的视觉宽度与凹陷深度，均以地图格为单位。较小深度保留砂面软边和磨损变化，同时沿道路覆盖场构成浅坡；坡面在桥头衰减 |
| RoadStyle.EdgeVariation / RoadStyle.SandVerge | 路缘地图空间扰动幅度和断续积沙强度。沙沿取代该阵营的草沿，并随道路材质和宽度在阵营交界渐变 |
| RoadStyle.DirectionalWear | 可选的路面材质顺向拉伸强度。省略或设为零时按原地图坐标采样，启用时随阵营权重混合 |
| RoadStyle.EdgeFeather | 可选的路缘羽化强度。在现有道路覆盖场的基础过渡带上增加断续柔边，省略或设为零时沿用原路缘。地图路面与据点路径共用此项，桥头渐弱 |
| RoadStyle.CenterlineStrength | 可选的单线路中心线成形强度。省略或设为零时沿用原有道路密度轮廓；启用时从共边接点量取中心线距离来形成路面和路肩。据点原有矢量接路在外侧逐渐匹配单线路宽和柔边，并排宽路和桥面沿原路径处理 |
| RoadStyle.SideTrailWidth | 中心线模式中无外部落点的支路相对主路的宽度。省略或设为零时保持原宽度。桥头、地图外缘、据点接路和并排行车道按主路处理 |
| RoadStyle.CurveDrift / SmoothTurnPairs | 中心线模式中的低频位置偏移幅度和转弯平顺强度。平顺覆盖相邻反向弯、隔有短直段的反向弯和有直路接入的独立转角。偏移在据点接点和桥头衰减，曲段两端接回直路 |
| RoadStyle.ShoulderBreakup | 中心线及据点外接段路肩的局部进退强度。大片裸土与较细的地面颗粒沿原覆盖场交替显露，省略或设为零时沿用原路肩扰动 |
| RoadStyle.TextureAlignment / RoadStyle.TextureHeading | 控制阵营专属 Road 底纹在连续地表上的贴合强度和源笔触角。源图角度从向右逆时针量取。贴图沿现有地图道路方向及据点接路的切向采样，在急转、分岔、桥头和水面减弱。未设置贴合强度时继续按原方式采样 |
| RoadStyle.SurfacePaint.CenterStrength / CenterWidth | 路心贴图强度及半宽（地图格）。宽度为零覆盖行车面，有限半宽渐隐到两侧。路心贴图可单独启用，两侧阵营分别采样自己的 Road。 |
| RoadStyle.SurfacePaint.RoadRibbonSpriteKey / RoadRibbonLength / RoadRibbonStrength | 可选的横跨两侧路肩的长条贴图、纵向重复长度（地图格）和叠加权重（0–1）。图像长边沿路，路心位于高度的 1/2，两侧手绘路缘约在 1/4、3/4；剩余部分用于过渡到平地。着色器使用四个固定的地图方向和平行排布的纹理样本。每幅样本按标准路宽取样，道路方向与到路心的距离仅决定样本的混合权重。窄支路裁减可见范围，保持样本的石粒尺寸。支路尽头和交汇中心逐步显露底层路面。院落、桥面及并排宽路收回到原有材质。缺省权重为零。 |
| RoadStyle.SurfacePaint.CenterAlongScale / CenterAcrossScale | 源图以横向作为行进方向。分别调整纵向与横跨路面的采样密度，缺省沿用本阵营 Road 的原生密度。 |
| RoadStyle.SurfacePaint.CenterTint / CenterRelief / CenterChips | 路心贴图的 RGB 倍率、相对局部底色的明暗增强和独立碎屑强度。缺省色为原色。 |
| RoadStyle.SurfacePaint.RoadTextureRetention / FineGravel / CoolCenter | 压实地表中保留 Road 底纹的比例、沿路细砾强度与中心冷色提亮。 |
| RoadStyle.SurfacePaint.TurfShoulderTint / ShoulderScatter | TurfShoulderTint 控制草沿显色。启用道路长条的草沿使用固定在地图上的叶簇；普通草沿读取所属阵营边缘画。ShoulderScatter 控制本地地表颜色向路内散布。沙沿断面采用边缘画，雪沿采用雪地底纹。 |
| RoadStyle.SurfacePaint.SlopeStrength / RoadsideSlope | 分别控制开阔地的手绘风纹和道路外侧堆坡。前者采样当前阵营 Plain，后者由连续道路密度场定位。 |
| RoadStyle.CenterWearStrength | 使用道路中心距离限制压实纹范围，用局部切向拉伸磨损颗粒和底纹。支持默认道路轮廓、中心线成形与并排宽路。路口、桥头和据点接入处使效果减弱，路面覆盖沿用原有逻辑。省略或为零时关闭 |

各阵营在地表 JSON 启用中心线和短支路收窄，并按地表材质调整转弯平顺强度。`CrownTerrainAdapter` 标记相邻的反向弯、隔有短直段的反向弯，以及可向相邻直路展开的独立转角。只有一侧允许展开的转角只延长该侧，另一侧的切线接回原格边。`Crown_RoadField.cginc` 在弯段所经的格子里共用距离场与切向。较长的反向弯以共用三次曲线采样，干燥道路在原动态拓扑纹理中使用低值标记，水域继续读取原湿润阈值。桥头、院落落点和并排宽路沿原接入处理。

阵营路面使用独立的手绘底纹。道路采样由 `Crown_FactionTerrain.cginc` 在每个纹理补丁中先按实际道路切向旋转 UV，然后读取底纹。接近无向切线的角度折返点时平滑合并两侧取样。道路补丁加强主样本的权重再归一化，保留柔和的拼接和可辨的细砾、泥片、砖缝。共和国以单格圆弧和切向采样铺砖，路心压实强度为零。自然路面的压实笔触取自道路中心距，笔触的深浅和断续在地图坐标中采样。帝国、哥布林和北境在路面覆盖范围内混合方向性细砾，北境按离路心的距离混合浅暖赭色。启用中心贴图的阵营以有符号路心距离横跨笔触，沿地图两个固定方向分段采样本阵营的 Road；缺少专属贴图时解析中立地表。砂片及短缝来自同一张底图，通过粗 Mip 估算局部底色，增强可见尺度下的片面明暗。两组采样按局部道路切线衔接，在路口和桥头淡出。砂坡以地图坐标贯穿相邻格，并通过连续道路密度场在路旁形成缓坡。压实底纹与砂面的混合权重单独作用于路面颜色。路面颜色可在绘制时向路缘外扩，外层地表再按路缘距离遮住部分底料。
| Forest、Meadow 与 RoadDecorations 的 EmptyProbability | 模板层的空位概率，空位在约束求解前固定。组内权重只决定非空格使用哪一种装饰 |
| Forest | 完整树林模板集合；省略或空集合时使用中立模板 |
| Textures.Terrain / SpriteKey | 连续地表覆盖类型与唯一资源键 |
| Textures.FieldScale | 地图坐标采样密度，校验有限值和安全范围；图集类型保持默认密度 |

CrownForestTemplateDocument 校验各阵营和中立的 Forest 数据。当前配置使用 Version 2。模型数量由各图集配置决定，乔木、灌木和林间贴地装饰共用模型列表。Models 提供每个模型的 SourceUv、固定 Size 和局部接地 Root。Templates 的 Plants 提供模型索引与格内 Root。可选字段 `Models.NoShadow` 默认为关闭。启用后，该模型仍按落点参与排序，`CrownTileController` 在首次绑定、复用和淡入淡出时都关闭它的投影。Version 1 的整格模板字段继续由原路径读取，草地装饰使用原有配置格式。

树林图集的地表衔接使用据点的灰度标注流程。`CrownAnimationResolutionAssets.Start` 从地形配置识别中立和阵营的森林图集，查找 `ArtSources/Animations/GroundAnnotations/` 下与原图同路径的 PNG 和 JSON。两者都缺省时保留原图。可用 `GenerateSettlementGroundAnnotations` 创建全黑底稿，不对树木自动筛色。提供标注后按源图哈希、尺寸与标注信息校验，按灰度衰减原图 Alpha，再导出。标注哈希参与增量导出，运行时不额外采样遮罩。

| 模板字段 | 语义 |
| --- | --- |
| Id | 稳定模板身份，集合内唯一；跨阵营同ID也参与共边排重 |
| Weight | 条件满足时的相对选择权重；零停用 |
| SourceUv | 图集归一化取样矩形，必须完整落在图片内 |
| ContentBounds | 模板单元内有效Alpha轮廓矩形，坐标向右、向下；用于整组脚线、顶部和真实外缘约束 |
| DrawSize / DrawOffset | 整张树群相对来源格的绘制尺寸与偏移；X向右、Y向下，校验少量外伸范围 |
| AllowBoundary | 暴露任一非森林邻格或地图外缘时是否可选 |
| RequiredCells | 指定Offset处必须匹配Terrain；所有条件同时成立，越界视为不满足 |

大橡树、狼人三株垂柳和沙漠绿洲组合用 `AllowBoundary=false` 限定在林地内部。`RequiredCells` 可表达其他邻格地形条件。绿洲额外要求四个斜角均为森林，合格时按既有权重和共边排重规则与其他模板一起选取。水面使用独立的无投影模型，同组椰枣树照常投影。该格的地形仍为 Forest。单株模板由 `Plants` 决定树木数量和相对位置。狼人的 `Forest.OutlinePixels` 以图集像素指定单株外描边宽度，`CrownForestLayout` 将它传给森林合成材质，预览与战场单株绘制共用该设置。

CrownFactionTerrainLayout 从展示快照的 GlobalSkills 取各玩家最近的非空 TerrainState，按 PlayerCells 的玩家归属确定目标色。变体切换以该玩家大本营的占地中心为原点，按格心直线距离除以固定格速计算延迟。没有大本营时使用首个己方据点。普通占领产生的配色变化随原有占领环推进。截断时以当前显示色续接，跳过表现时直接到达目标。

地表与岩体通过 _TerrainTint 采样格点色，独立树木按所属格设置整株颜色并保留原有透明度。地表缓存及占领过渡的源图保持原色，昼夜切换不重新生成树群或重烘地表。

`CrownMapDefinition.DefaultTeams` 保存选择地图时的队伍预设。折湾港预设西南方先手，西北方与东岸方同队。空数组保留原有选择行为。`CrownSettlementVisualCsvData.ConnectedPortGold` 表示该阶段对每个目的港的累计黄金。固定资源由地图实例的建设阶段配置。

`CrownFoldBayAssets` 生成折湾港地图和据点菜单。`fold-bay-village` 只允许 `bay-port` 路线，模型表和阵营布局只映射 `empty` 与 `bay-port`。苇村、松村和石村复用 `anse-village` 的原有建设配置。

### 北境阵营配置

CrownFaction.Northern稳定序号3，阵营CSV关联独立地表JSON；总部CSV有三级专属模板/模型/升级动画，SettlementLayout索引显式提供三条hq-northern通配映射。普通据点布局包含Northern状态；林岭的forest_village_north、forest_village_south及forest_farm分别引用独立北境完成模型和建设动画，其余普通布局仍可复用Empire公共资产。Village调色盘4只针对蓝旗布，保留圆顶本色；完整升级端点按各自模型appearance与SourceUV配置。

`CrownFactionTerrainLayout` 在原归属纹理 RGBA 保存前四个阵营的物件权重，沙漠游牧民与狼人分别使用影响纹理第三组的 G、B 通道；中立使用阵营权重余量。玩家分值仍独立保存在影响纹理各玩家通道，第三组 R 保留中立分值。

`Crown_RoadField.cginc` 从道路邻接、转角弧线和据点路径法线推导局部轴向，`Crown_FactionTerrain.cginc` 和原道路采样以各自采样补丁为中心沿该轴拉伸已绘纹理，在分岔中心衰减。`CenterlineStrength` 启用时，共边路段在格边中心相接，直路由线段通过格心、弯路由圆弧与邻格切线相接，T 字支路靠近路口时收窄。单线轮廓取距中心线的道路半宽，并叠加相同的路肩扰动和柔边。`CrownBuildingRoadLayout` 继续根据院门和布局节点建立内部及外接矢量路径，节点连线采用 RoadWidth，矢量线各自采用 Width，单位为地图格。派生纹理保存轴向双角、半宽和到中心线的距离。院内、院门、外接段和格网道路使用相同的路面、路心与路肩着色，外接段从布局半宽渐变到地图半宽。建筑显示模型变化会一起更新路径覆盖和方向纹理。并排宽路和桥梁的接入沿用现有合并路径。`CrownFactionTerrainLayout.Bind` 将形状、材质方向和路缘参数按阵营道路权重混合，任一阵营或中立可分别启用。编辑器通过 `_PreviewCell.z` 显示中心线或道路覆盖诊断，普通预览和战场保持关闭。

`CrownTerrainAdapter` 在原地形拓扑纹理的道路空闲色标中保存尽端支路和可配对转弯标记。支路沿路格追踪至分岔，每处分岔保留至少两条主臂；桥头、地图外缘、据点邻路与并排行车道作为受保护的连接。互相匹配的两个反向弯合成一段平顺曲线，短支路在弧形主路处渐入。地表形态由 `CrownFactionTerrainLayout.Bind` 按阵营配置混合，沿原距离覆盖生成路肩。

狼人阵营稳定 ID 为 `Werewolf`，独立地形 JSON 绑定 `Plain`、`Road`、`Forest` 和道路配置。`Meadow.EmptyProbability = 1` 关闭平地草饰及中立回退，路肩从道路覆盖场与地表底纹过渡。狼人专属底纹启用笔触贴合和中央磨纹。`CrownFactionTerrainLayout` 上传阵营路纹方向和磨纹强度，`Crown_TerrainSurface` 使用已有道路方向采样底纹，使用道路中心距离绘制磨纹。两者在道路覆盖求解之后应用。狼人总部使用独立等级、空间模板、日间静态图和升级动画。`CrownFactionAbilityRules.TerrainState` 按所属军队读取当前地形状态。布局按阵营、建设状态和可选的 `TerrainState` 选图，`FullMoon` 使用月夜图和月夜动画。无匹配状态时使用默认图，空置时按 `UnoccupiedModels` 选图。战场地图上的建筑使用这套外观规则。普通据点的建设卡与悬停详情按 `CrownSettlementVisualCsvData.IconKey` 显示跨阵营共用图标，旧表缺少该列时沿用该阶段的 `ModelSpriteKey`。CrownFactionTerrainLayout 在每次变体切换时，从己方大本营中心量到本玩家的疆域格和全部存活单位的占格，取最大直线距离作为本次半径。扩散时按各格距离安排到达时刻，收回时重新计算半径，再减去各格距离。月圆扩散与收缩的速度均为每秒 2.5 格，每格耗时 0.4 秒。据点按占地中心估算到达时刻，使用同一配准下的昼夜贴图渐变，地表着色仍按玩家归属裁切。

`CrownSettlementLayoutCsvData.RoadModel` 优先使用当前外观的 `RoadNodes`。没有逐图覆盖时沿用 `FactionRoads`，再回落到布局节点。变体只能覆盖内节点，宽度以格为单位。`CrownBoardController.DrawSettlementParts` 按当前实际显示的整图同步院路，在建设和拆除换图时切换。`CrownBuildingRoadLayout` 缓存并复用已解析的道路模型，未换图时不重复烘焙。只按阵营配路的村庄继续在归属改变时换路。`AnnotatedGround` 允许同一布局下的独立外观和升级帧参与原图地面标注导出。

### 沙漠游牧民总部配置

`CrownHeadquartersCsvData`将三档沙漠总部模板解析为独立静态模型与两段升级。`CrownSettlementLayout_headquarters`提供三档完整外观和局部旗布染色区，并将施工序列指向目标档外观。地图模板的共同绘制偏移将各级营门、通道和连体门楼对准同一正面道路节点。`CrownVillageController.WholeFrame`按总部时钟采样同画布施工帧，动画首末帧直接引用对应静态模型。

## 2. 逻辑驱动

### 2.1 System

没有新增地图专属玩法System。既有建设、经济及表现系统继续结算订单、效果来源、收入和观察者快照。

#### 2.1.1 重要的System顺序依赖

建设卡、提交校验和 AI 候选筛选共用据点繁荣度门槛，繁荣度耗尽时无法发起新建或升阶。`CrownSettlementConstructionRules.Start` 在提交时完成扣费、阶段替换、建设额度和效果来源结算，不创建施工订单；完成记录经 `CrownBattleLog.Add(present:false)` 写入观察者日志，不进入聚焦播放队列。显示只读取观察者已知状态及可见事件；失去据点继续清除功能建筑、订单、额度与原拥有者效果，演出不另行结算玩法。

### 2.2 StageListener

`CrownTerritoryListener` 事件驱动刷新玩家疆域及观察者阵营外观投影，详见[玩家实体与疆域](../player-territory/player-territory.md)。

### 2.3 关联Task启动入口

属性效果沿`CrownSettlementEffectRules`及已有属性来源Context执行，动画事件沿`TaskContextCrownAnimationEvent`执行正式Sequence中的Task键。整体外观不增加地图专属Task链。

### 2.4 调用链路梳理

己方回合开始时，`CrownSettlementEffectRules.FireBuildingShots` 按地图总部标记和据点当前归属逐座结算。总部通过总部表的 `AttackId` 持有武器，普通据点从当前拥有者已完成科技的 `SettlementAttack` 修正读取攻击 ID。两者均从攻击表取值，并按建筑身份和攻击标签应用拥有者的科技属性来源。目标按双方最近占地格和武器射程筛选，再用战局随机数抽取。攻击复用 `CrownAttackData` 的构建 Task、攻防修正和伤害结算，箭矢使用攻击行指定的投射物。

本机地图文件与遭遇战缩略图共用 `CrownUserFiles.Root`，Windows路径由 `Environment.SpecialFolder.LocalApplicationData` 取得并追加 `BbxStudio/Crown`；该系统目录为空时使用Unity持久数据目录作为父目录。`CrownCustomMapStorage`默认把草稿与发布版分别保存为 `CustomMaps/Drafts/*.json`、`CustomMaps/Published/*.json`；自定义传入目录仍保持隔离。首次使用新目录时从原 `Application.persistentDataPath/CustomMaps` 按文件复制到新目录，不覆盖已有目标、不删除源文件，成功后写入 `legacy-imported` 标记，后续不再重复导入；失败保留已复制内容并允许重试。缩略图使用 `Cache/SetupPreviews`，可删除后重建，具体规则见[遭遇战配置UI](../../UI/crown-setup/crown-setup.md)。设置和语言继续使用PlayerPrefs；当前没有整场对局的保存与继续入口。

观察者知识及可见事件经`CrownWholeSettlementRules`选择完整模型，归属决定使用阵营完成状态或`UnoccupiedModels`中的中立外观，未知建筑也不借用某个阵营的模型；`CrownBoardController.DrawSettlementParts`交给池化`CrownVillageController`显示。普通据点按转场的前后快照选择整张模型。总部完整帧沿原UV、Scale/Offset和目标模型宽度取景。

未占领图沿同一地表标注、母版和导出入口处理。通用Plan同时扫描完整模型JSON依赖，包含仅被布局引用的静态及未占领图片，不新增运行时遮罩或资源加载器。通用十字集落的Model/Transition配置继续提供整体组合、状态边与锤子位置；出生点沿用稳定ID village-spawn-4，基础SpriteKey指向Crown_Settlement_Unoccupied_Fort；唯一通配布局为CrownSettlementLayout_unoccupied_fort。该布局的 `Models` 配置六阵营土堡，UnoccupiedModels配置无旗布中立图，DrawSize/DrawOffset与正面门洞共同配准，道路节点及连接复用一级总部接点。移除原出生院落两份地图布局与三套图片。

北境二升三沿原`CrownAnimation_HQUpgrade_Northern_2_3`正式资产播放八帧，首尾键为`Crown_HQ_Northern_2/3`，六个中间帧为`Crown_HQ_Northern_2_3_Build_01..06`，保留原升级总时长与事件管线。三本ModelSize/ModelOffset及布局DrawSize/DrawOffset与二本一致，基址共用；所有帧使用完整UV、Scale=1和Offset=0，不通过逐帧缩放/偏移掩盖配准问题。三本只配置门前及塔身两处旗布遮罩，保护新圆顶和宫殿玻璃原色；`WholeFrame`对首帧正式二本仍读取其原三旗布配置，中间帧沿三本外观及施工色板显示。无额外播放分支或第二套作者参数。

`CrownSpriteAtlasComponents.Extract`仅对每帧的整体平移量取整一次，再逐像素应用同一整数位移，保留图集原有邻接关系；源列中心落在半像素时也不逐像素四舍五入。完整母版、独立地表标注及导出输出继续沿同一源版本绑定，不从缩小运行图恢复原图。

`CrownTerrainLayout`持有道路纹理；地表边缘由`CrownAnimationResolutionAssets`在正式导出中读取逐图标注并写入运行PNG的Alpha，`Crown/VillageForeground`直接透明叠加到实际地图地表，草地与道路均可从边缘透出。运行时已移除草色判定、草地纹理重着色和对应材质绑定；原有底色残留清理仍使用独立的`_MatteFeatherUv`，不承担草地混色。`CrownMapPreview`复用同一运行图及染色，菜单与放置虚影使用相同画布范围。

`CrownAnimationResolutionAssets.GenerateSettlementGroundAnnotations/Start/Continue`从正式布局索引、`SharedGrassEdges`、实际DrawSize和施工Sequence推导图片与UV单元，生成可编辑标注后，正式导出只读取标注烘焙Alpha，再沿既有预乘Alpha降采样。临时读取布局表后恢复DataApi原有记录；初稿生成按图集单元隔离采样，导出不再重新识别草色。施工图集的建筑和工具主体保持黑色保护；林岭十字农庄施工图集残留的草皮薄边单独使用灰度过渡，不擦除主体。该过程不新增运行时遮罩、资源加载器或动画作者参数。

标注PNG位于`ArtSources/Animations/GroundAnnotations/`，路径镜像Resources相对路径；它是完整母版同尺寸的不透明灰度图，黑色保留、白色清除、灰色按比例降低Alpha。配套同名JSON的`Version/SpriteKey/SourceHash/Width/Height/RecipeHash`绑定版本、资源身份、原图、完整画布和UV/羽化需求。生成入口默认保留已有有效标注，显式overwrite仅重建指定图片初稿；像素校正直接保存PNG。Start在写输出前拒绝缺失、过期或画布不符的标注，烘焙时拒绝彩色或透明标注；manifest的`OutputGrassHash`同时绑定处理需求指纹和标注PNG的hash，因此修改标注会使缓存失效。原图查找限定`Originals/`，同名标注不会遮蔽母版；关闭SharedGrassEdges后重新导出可从完整母版恢复。当前提供像素标注输入，没有新增矢量绘制界面；标注范围和制作要求统一见[据点美术制作](../../../../.codex/project-files/skills/edit-settlement/art-pipeline.md#逐图地表标注与前处理)。

普通据点的建造、取消与拆除共用多点烟雾。`CrownSettlementPresentation`使用同一时间轴控制完整模型切换和烟雾结束，`CrownSettlementPartController.TransitionEffects`通过池化视图按占地布点，并只在建造中播放锤子。碎石声使用单段交叉淡化混音，经`CrownAudio`应用特效音量，演出暂停恢复后按时间轴位置续播。

`CrownBoardController.RenderSettlementDefenseFires` 根据当前表现快照和观察者已知的城防，沿战场表现时钟在可见据点的模型上绘制持续火焰。它复用池化战场表面条目与火焰重受击材质，排序紧跟据点模型。`Crown_ElementalHitSurface.shader` 按对应模型 UV、朝向及据点坐标种子取样，各火点限定在所在列有效轮廓自下而上的 50%～75%。城防低于一半和归零时共用火点、火焰帧序列与火星轨迹，只改变火焰和火星的大小。

共和国总部的正式升级Sequence首尾直接引用对应等级静态SpriteKey，中间使用各自3×2完整建筑施工图集；所有帧Scale=1、Offset/GroundMotion为零，保留原时序及现有资源准备/释放合同。施工画面对应主厅上层/三拱廊或双前阁楼的增建；准备与撤架/收梯画面复用正式主体。完整图和图集各自保存绑定母版的全黑地表标注，总部SharedGrassEdges仍关闭。动画参数直接维护正式资产，未添加生成参数的Editor脚本或运行时施工分支。

`CrownVillageController.WholeAppearance`将`ConstructionTintPalette`绑定到独立的`_ConstructionAccentPalette`。`Crown/VillageForeground`对已配准施工帧按该色板识别布料，使用完整施工单元，不套用静态建筑的TintRegions或SolidAccents；静态底图继续使用自己的染色区域。总部完整升级帧沿相同施工色板，三阵营当前使用青蓝源布料。

`CrownVillageController.WholeModel`直接使用源或目标完整图和对应地表、染色参数。编辑器的据点模型窗口调用与战场相同的烟团视图，保持前后状态和普通据点转场一致。

资源沿`ResourceApi`及`FrameAnimationResourceScope`准备和释放，视图持有正在显示的动画Sprite租约。完整原图保存在Assets外，运行图经`CrownAnimationResolutionAssets.PlanSharedSprites/Start/Continue`按实际最高地图缩放需求导出，沿原manifest记录hash、GUID及尺寸；不额外叠乘精度。核查入口`CrownWholeSettlementVerification.Run`使用隔离编辑场景、实际林岭坐标、地形和池化视图，覆盖完整状态、染色、顶层标记及全部施工/总部帧。

共享PNG的离线需求取所有实际消费者的最大值：除地图模型/正式Frame.Scale外，图集按SourceUv单元反推整图需求，直接加载完整模型的菜单预览按preserveAspect后的实际宽高核对。原图不足时保持原尺寸；导出后的PNG还需由Unity同步导入并验证实际纹理尺寸，不能以文件尺寸替代Importer验证。[据点Skill](../../../../.codex/project-files/skills/edit-settlement/SKILL.md)维护制作与归档操作，[据点总览](../../../Project/Settlements/index.md)维护空间/玩法身份、路线及覆盖，不建立另一套配置源。

彩色地表的Editor导入统一调用`CrownTerrainAssets.ConfigureTerrainSampling`：完整Kaiser Mipmap、Trilinear、零Mip Bias、sRGB、Clamp、非二次幂尺寸保持与不可读CPU副本。`CrownUiEditor.ImportArt`在UI默认设置前分流地表，`CrownAnimationResolutionAssets`的图片导入和导出后配置共用该入口；旧地形库构建不再关闭草地／水面Mip，也不重置已量测的尺寸上限或压缩。该规则限定地表图片目录，不用于UI、单位模型或运行时生成的地形状态／遮罩。资源仍按原ResourceApi共享和释放。

该验证入口可传入输出目录和`footprintGuides`，按实际模板足迹叠加诊断边线，上格采用不同颜色，并导出普通倍率全景及模型细节以核对草地和道路接触处。`detailPixels`控制固定取景范围的模型及施工帧像素边长；1200对应地图6倍显示，默认600保留原验收精度，未占领完整图也按相同取景输出。验证对象和相机放在独立PreviewScene中，结束时关闭该预览场景，不要求保存未命名场景或切换当前活动场景；切换截图尺寸前先解除活动RenderTexture绑定，再释放旧目标。边线仅用于编辑态原位核对，不参与正式模型、围栏生成或战场渲染；美术轮廓保留俯视透视压缩，不要求逐边贴格线。

`Run`逐帧检查完整施工画面、玩家色及完工端点。`MeasureLayoutGeometry`按实际DrawSize/DrawOffset测量Alpha包围与逻辑占地的侧向、前缘及顶部外伸，输出CSV和绿色占地、蓝色矢量道路诊断图；顶部外伸单列，不直接解释为地面越界。

实际疆域由对局 singleton 的 `State.Territory` 按玩家槽位记录，并同步到各玩家 Entity 的疆域组件，同阵营玩家独立。阵营地表是独立外观投影：阵营JSON提供覆盖纹理，`CrownTerritoryListener` 在据点变化时标记最大影响范围，播放列表完成后经 `CrownTerritoryRules.FlushDirty` 局部提交阵营影响，`CrownFactionTerrainLayout.Update/Bind` 消费已提交数据，沿原地形Shader的阵营权重播放外扩渐变；传播统一读取CrownPresentation.TerritorySecondsPerCell，正式配置、默认值和无配置回退保持一致。旧序列化字段TerritoryTransitionSeconds通过FormerlySerializedAs迁移。Update先将实际变化单元格标记到复用缓冲，再确定来源中心并计算各标记格的距离；未标记格保持原样。TickTransition累计实际秒数，以格中心到源据点中心的欧氏距离乘每格耗时作为到达延迟，再在一个格距离的波前宽度内对各格阵营权重做SmoothStep混合；不按本批最远距离归一化，因此范围不同仍保持固定格速。TransitionRemainingSeconds按实际未完成格计算剩余耗时。占领旗帜落地后先让棋盘消费疆域更新，再等待Factions.IsTransitioning结束；等待不向后续事件积累时间，跳过仍直接完成。战场整图的 `MapTerrain` 使用 Controller 持有的运行时地形材质，整图渐变开始时保留旧缓存并生成目标缓存，动画期间只按动态权重推导的进度混合两端，保留原地面纹理，结束后直接使用目标缓存。临时源缓存沿RenderTexture池分配/归还；带作者装饰的逐格地图沿原直接采样路径。占领时旗帜落地即提交传入据点的周边范围并清除对应脏标记，入口及快照规则见[玩家实体与疆域](../player-territory/player-territory.md)。单据点贡献由扩散半径减最近占地距离再加单位贡献组成，普通据点范围随繁荣扩大并含满繁荣奖励；总部不依赖繁荣即使用完整范围。地表先按玩家独立竞争，再将获胜玩家映射到阵营纹理；仅同一玩家的据点贡献叠加，同阵营玩家不合并，总分同分时比较最近贡献据点，仍相同时按玩家槽位稳定顺序。中立村庄以固定基础范围作为中立竞争项参与计算，胜出时显示默认地表；未知据点独立编码并排除，不与中立混同，不消耗战斗随机数。

战场按已提交的据点归属与繁荣度更新地形外观，演出期间使用表现帧中的疆域快照。预览和地图编辑器使用已配置归属，并按同拥有者总部模板推导阵营。道路、拓扑、地形规则及建筑权威状态没有第二份副本。

疆域竞争同时生成各玩家独立影响强度，按当前观察者已提交知识保存于PlayerWeights；八个玩家与中立强度分组打包到线性浮点纹理。Shader在格内连续插值，比较最强两方定位等影响轮廓，以差值梯度推导边界距离、转向与各侧占比，不再沿单元格边描线。地表在分界处按像素足迹抗锯齿，不以噪声扰动疆域形状。CrownFactionTerrainLayout持有当前、渐变来源和目标影响场，边界变化也触发原地表版本；同阵营占领只改变边界时仍沿同一外扩节奏渐变。Shader沿边界横截面与稳定地图坐标采样各阵营独立纹理，用平移补丁衔接纵向重复，并避让道路、水面和桥面。北境雪脊横截面内厚外薄，道路密度决定雪肩截面及朝向，地图空间光向保持固定。专用纹理经原ResourceApi和调色板加载，共用既有采样器，不生成逐格装饰对象。

派生归属贴图、覆盖Texture2DArray和GPU地表缓存由原CrownTerrainLayout持有并Dispose；ResourceApi加载唯一资源键，调色板统一采样格式及Mipmaps，归属与阵营纹理共用采样器控制材质预算。`Crown_FactionTerrain.cginc`沿原paintedField的地图坐标平移补丁实现跨格连续，统一平滑边界混合阵营与默认材质。纹理梯度/Mipmap等级从连续地图坐标计算，在补丁/相位切换前固定，避免隐式导数将UV跳变显示为细网格接缝。树林模型独立合成预乘 Alpha 缓存，接收格不裁断树冠。道路或阵营/繁荣版本变化才重烘焙缓存，缓存沿既有地图美术预算生成并受纹理边长上限约束。

连续地表的`Textures.FieldScale`由`CrownFactionTerrainLayout.Bind`传入`_FactionFieldScales`，原`factionField`以各阵营密度缩放地图坐标及连续梯度，再选择Mip和混合材质。共和国Road配置更密的采样，道路与院落统一显示更小石砖；其他阵营沿原密度。此配置不改变道路几何、桥面或图集UV。

`CrownFactionTerrain_DesertNomads`提供独立的 Plain、Road、Border、Forest、Meadow 和 RoadDecorations 资源。平地砂石与风积沙通过 Meadow 模板稳定选取，`CrownForestLayout`以同一套选择和合成处理道路上的仙人掌与砂石。地表模板缓存按格类型参与渲染，平地装饰位于路面层下方，路格装饰在道路材质之后合成。占地、桥格和水面不参与道路装饰选择，选取使用地图坐标而不消耗战斗随机数。连续材质和边缘使用公用纹理数组中的专属图层。静态布局和疆域变化通过`CrownFactionTerrainLayout`上传，原过渡缓存与树林脚点沿相同的波前规则更新。阵营 JSON 由`CrownFactionCsvData.TerrainDocument`加载。

`CrownFactionTerrainLayout.Bind`将可选道路样式交给`Crown_TerrainSurface`。着色器利用疆域分值的差及梯度求交界距离，在地图空间插值两侧道路样式。`Crown_RoadField.cginc`从道路密度场计算覆盖和坡面轮廓，地图道路与据点接路共用同一软边规则。地形材质按路缘有符号距离叠加阵营纹理，沿两个固定地图方向采样，由平滑的路缘法线混合。砂沿沿此法线区分积沙顶面、断面和投影，细草和小石按固定地图位置及根部到路缘的距离绘制。沙漠路旁的成组装饰沿用地表模板缓存，双向直角弯在两条接入臂中选取一处，依据圆弧向格边中点收束的位置向外放置，脚点随模板可见范围限制在所属格内。北境在普通道路旁混入地图坐标下的雪地底纹，弯道外侧根据相邻接入臂形成带蓝灰背阴和浅色脊顶的积雪；帝国的路缘草簇复用草地图集，由 RoadDecorations 放置；哥布林用原画中的含砾土面与草地衔接，狼人按已绑定的边缘纹理绘制草沿。岸边沿原水域积雪场着色。适用的草地也沿路肩少量露出碎草。地图编辑器按道路格编辑路网，视觉边缘在阵营道路配置中编辑。道路占格、院门、桥面与寻路由各自原配置控制。

森林沿原CrownForestLayout.Generate/Prepare选择整格模板、绘制透明缓存，再由CrownBoardController.Refresh交给战场独立森林层。地图拓扑建立时记录真实共边外缘；按观察者已知阵营选择集合，以稳定地图哈希和权重排序候选，通过迭代回溯满足共边模板ID不重复及各模板条件。对角不排重；没有可满足的组合或超出搜索预算时明确报错，不以重复或破坏条件降级。

CrownForestLayout 每格选一个模板，按模型接地点与格内 Root 的差值定位独立四边形。模型 UV 按可见轮廓和透明留边对齐运行纹理像素。在地图最外缘，预览和战场共用的布局将越界四边形整体向内平移，同步更新绘制脚点，使用原来的模型尺寸。树林按格行、根部纵坐标和逆向横坐标依次合成，靠下及同高靠左的树后绘制。相邻图集与描边参数合批，原 SimplePool、材质缓存、网格和 CommandBuffer 生命周期保持。旧整格模板继续以 DrawingRect 与 ContentBounds 计算原来的范围。

战场关闭地表的树林与岩体贡献，使用现有 Tiles 池分别绘制单株与透明岩体。CrownBoardController 在已有行级深度间隔内建立每行的 SortingGroup，组内保持树根深度顺序，组外仍由同排单位盖过树林，下排树林盖过上排单位。树木按所属格跟随阵营淡入淡出，相同模型和绘制范围合并权重。岩体、据点和交互前景沿用既有绘制路径。地图预览使用相同的模型排序合成缓存。

CrownForestCompositionVerification.Run覆盖模型数量、固定尺寸与根部贴地、逐树深度顺序、ResourceApi 加载和每森林格唯一模板、共边排重、内部模板、通用邻格条件、孤格/窄带/孔洞/地图边缘、确定性、无变化缓存复用、归属变化刷新、GPU表面重建及实际地图，并读取实际合成像素和导出预览。
`CrownFactionTerrainVerification.Run`覆盖半径、占地距离、叠加、同分、回退、易主与繁荣以及缓存复用，检查旧JSON的默认采样密度、非法密度及图集限制，并核对材质实际绑定；同时导出普通与最高倍率的实际材质交界图。据点全状态与施工帧沿原CrownWholeSettlementVerification验证，背景同步为相应阵营地表。

安塞列岛地图与加成据点：

`CrownAnseIslandsAssets.Build` 是本图作者入口，沿既有Clone、验证与Unity序列化管线更新本图。地图重建保留实例ID、建设数据及经济字段，按作者布局迁移实例，并从正式模板重建成员格；缺失模板才补建。普通村庄保留历史空间ID `anse-village-l-3`，Footprint为完整方形，玩法模板的ShapeTag为Square，已占领模型、布局索引及施工资源不变。地图作者将村庄支路按完整对称轨道写入Terrain；布局`CrownSettlementLayout_anse_village.json`单独引用`Crown_Settlement_Unoccupied_AnseVillage`，其绘制范围按完整村落配置，院内节点连接南北开口，矢量支线通向主屋、附屋和井边。`CrownSettlementMenuDefinition.BonusKind` 明确标记四种来源，沿[单位加成规则](../unit-bonus.md)接入原建设/属性管线。

四角主岛的普通村庄位于大本营向外角及向地图中央的两个对角岛缘，布局按四岛镜像配置。`Map`提供相应的两侧初始部署位置；`RelocateContent`按拥有者及该拥有者的单位列表顺序应用布局坐标，保留原单位身份、拥有者、生命与护盾，数量与作者布局不符时拒绝重建，避免遗漏或覆盖额外单位。

四个模板各有empty/一阶/二阶模型、两条Build、两条Cancel、四条Demolish（包括施工中易主）。Build、Cancel、Demolish均通过同一烟雾转场。各布局配置对应的中立UnoccupiedModels。既有阵营使用Frame_01/05/09作为部分完整状态端点。沙漠游牧民在各布局直接登记空置、一阶和二阶完整 SpriteKey，沿用通用烟雾、锤击和原有状态边。出生土堡读取其沙漠游牧民空置外观。中央城镇按本地已完成阶段选取对应整图，使用局部产出效果、城防上限加成及阶段防御箭矢。占领或兴盛耗尽触发原有的建筑清空时，城镇城防上限随之回到基础值。

新资源使用现有CrownAnimationResolutionAssets原图、逐图标注和导出管线；通用CrownSpriteAtlasComponents.Register只按显式像素landmark平移图像，不修改动画参数。基础产出沿实例配置读取，升级不增加基础产出，建设与升阶在提交当回合立即完成，升阶不检查总部等级。建设完成演出排在当前播放列表末尾，用结算时的知识掩码和前后模型快照播放，保持当前镜头。

地形由等大的外围岛形、双格桥路、四方岛中段单格道路和Forest组成。四方岛功能据点紧邻道路，据点之间由树林分隔；桥头保留开放落脚区，中央T形支路保留双格。植被以整组镜像及旋转位置写入Terrain；任一对应位置与保护区冲突时跳过整组，从而同时保护现有据点、部署位置与地形对称。单位占地的Y方向与建筑成员不同，验证导航时沿公开FootprintCost读取，不自行假设锚点朝向。

`CrownAnseIslandsAssets.VerifyLayout`在原隔离配置Scope内检查地形对称、据点陆地与正式目录校验，核对两人/四人各启用位置及阵营的总部模板与部署，导出公开导航成本、正式编辑态地图/配置页预览及普通村庄各阵营的空置、农田、商站和未占领表现。验证同时核对每处村庄只有一个连续道路接触面且没有断接，移除拐角道路的对照地图须恢复两个接触面；结果写入`village-road-connections.csv`，并输出出生岛细节及林岭地图回归预览。导航、地形防护和隐蔽仍走原规则，预览使用原CrownMapPreview及CrownSetupMapPreview，没有本图专属寻路或渲染生命周期。

草地上层由 `CrownTerrainLayout.Meadows` 持有，复用 `CrownForestLayout` 的草地模式及现有模板数据、选取和合成入口；正式集合来自阵营 JSON 的 Meadow，中立回退读取 CrownMeadowTemplates_Neutral。地图中的 Plain 格排除建筑锚点及成员格后参与，按稳定坐标散列先决定空位，再按各模板 JSON Weight 相对权重选择非空模板并执行共边排重；Weight 控制非空集合内的相对频率，模板在全部可铺设格中的目标频率还需乘以非空概率，实际有限地图受共边排重约束影响；回溯跳过已固定空位。草地装饰以独立的地图坐标散列分配左右转角，随镜头、缓存或阵营变化保持同格角度。CrownForestLayout 在合成网格中绕草饰绘制区域中心旋转，原绘制范围约束有效轮廓。树林保留模板朝向。上述处理不消耗战斗随机数。源图通过 ResourceApi 读取，复用预乘 Alpha 材质合成为 _MeadowSurface。连续地表材质负责细草与积雪纹理。草簇在道路、地貌及建筑之前叠加。Crown_TerrainSurface 复用地图道路与据点路径的合成覆盖值，在路肩窄带调用 meadowVergeCoverage 混入断续叶形，随北境积雪权重衰减并避让院落、水面及桥面。观察者地表版本变化时重建，稳定状态复用；材质字典、命令缓冲、网格和缓存沿原 Dispose 释放，不生成逐格对象。旧随机草簇/碎石状态编码、草石/岸石采样循环、GrassDetailOpacity及其材质绑定已移除；显式山地/丘陵与作者地形不受此清理影响。
`Crown/据点模型预览`提供只读Editor窗口：左上切换按阵营或按据点查看。据点分类、模型卡片和详情同时显示中文与英文名称，搜索兼容英文；按阵营分类另列“中立 / Unoccupied”，按据点查看同时列出正式阵营与未占领外观；中立卡片不提供建设动画；名称通过现有本地化表解析，旧模型的字面中文名称回查其玩法模板或同名译文。按阵营列出该阵营总部各等级及据点全部完成状态，总部固定排在最前并按等级升序展示；按据点比较各阵营；相同地图映射去重，不同布局保留独立条目。玩法模板通过`VariantModelIds`关联的朝向合并为同一分类及卡片，点选后在详情上方用双语页签切换同阵营、同建设状态的朝向。切换朝向释放旧预览与动画引用，回到新朝向的完成模型，并展示其正式建造与升级路线；未由配置关联的独立模板保持独立。动画支持播放、暂停、重播、循环、速度与时间定位，并可返回前页恢复列表位置。共享外观仍按正式阵营路由展示，不生成新模型。

链路：`CrownSettlementModelsWindow`在隔离配置Scope中读取阵营、空间模型、玩法模板允许的模型变体、布局状态及过渡表，使用`CrownWholeSettlementRules.TransitionClip`解析实际动画；`CrownSettlementModelPreview`在独立预览场景复用`CrownVillageController.WholeAppearance/WholeFrame/WholeConstruction/WholeTransition`，动画资源由`FrameAnimationResourceScope`持有。浏览器不写回正式配置，不在窗口重绘时重复解析CSV或分配缩略图；只绘制可见卡片，缩略图有缓存上限。切换详情、返回、刷新、进入Play和关闭/重载时清理预览与动画引用，视图先关闭销毁，再释放资源Scope。缩略图和详情按生产SpriteRenderer刷新后的实际世界边界居中自适应取景，并保留安全边距；建造动画在切换路线时汇总完成模型与整段正式帧的边界，整段共用固定镜头，避免逐帧缩放或偏移。这里只调整Editor相机，不改变游戏内布局与模型尺寸。该工具只在Edit Mode播放，不启动对局。
选择地图时，`CrownSetupRules.ChangeMap` 按预设启用席位，后续队伍选择由玩家控制。`CrownPortRules` 按模板允许的建设节点识别港口，从据点各格搜索正交相连的水、浅滩与桥下水道。桥格横向或纵向穿过连续桥格后两端都接水或浅滩时，才按水道处理。目的港按据点去重，结果由 `CrownMapRuntimeInfo` 缓存，不序列化。切图、重建导航或恢复对局后首次查询重新计算。建设阶段和繁荣度在结算时单独读取。

`CrownEconomyRules` 的回合、显示和电脑预测路径均将相应的已建阶段送入 `CrownSettlementEffectRules.Income`。连通奖励乘本港繁荣系数后合入建设收益。城镇二级替换一级。农田与商站共用互斥组，渔港单独占一路。

`CrownTerrainAdapter` 将山地格交给地表布局。`CrownMountainSurface` 按共边连通的山地分组，用边界距离确定山脚与峰脊，再从高度场投影岩壁、积雪与阴影。战场和编辑器预览通过 `_RangeTex`、`_RangeBounds` 读取生成结果。预览复用相同山地格的结果，格子变化后重新生成。布局和预览各自释放持有的缓存。通行成本由每格地形决定。

## 3. 所属GameStage

沿用Setup、CrownBattle和CrownMapEditor。Crown数据组加载索引、模型与动画配置；战场LoadItem准备资源Scope，关闭先清空显示引用、回收池化条目，再释放Scope。没有新增Stage或独立建筑拼装生命周期。

`CrownSettlementTemplateCsvData.ModelId`保留默认空间模型，选填`VariantModelIds`以分号收录其他空间模型；`AllowsModel`同时参与目录、实例及编辑校验。安塞小村庄登记南、北、西、东四个模型，玩法ID仍为`anse-village`。`CrownMapEditingRules.SetSettlementVariant`沿原事务更新空间模板，恢复玩法身份，撤销/重做与克隆保存沿原地图链路。四份布局JSON分别维护出口与内部矢量道路，东向读取西向图片/动画并启用MirrorX，节点及曲线坐标同步镜像。

安塞村庄的农田、商站各使用自己的完整成品，东向共用西向并镜像。两条路线复用普通据点烟雾转场。
