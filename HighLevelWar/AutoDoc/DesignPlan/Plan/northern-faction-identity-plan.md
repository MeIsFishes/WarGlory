# 北境之民阵营身份与三级总部实施 Plan

## 1. 需求明确

1. 流程log验收；与贡品、维护、一本单位共享正式StageGroup经营链。主干为北境可选择且能开局、三个正确等级总部和公共升级规则、雪地/松林换皮保持原地形语义。
2. 新增稳定枚举CrownFaction.Northern=3，保留原三阵营序号。三级显示名前哨站、领主堡垒、沙皇宫殿，模型从积雪原木哨所→木石一体堡垒与连体蓝白圆顶礼拜堂→白石红塔蓝金洋葱顶紧凑宫殿。
3. 阵营初始猎人，一本名册四单位；不提前开放未实现二三本/神话/严寒。三级总部仍按公共费用、回合、人口和产出升级；等级2/3解锁兵种待后续名册，不用占位兵冒充。
4. 地表雪地、道路沿帝国暖土色路面并自然邻接雪地、积雪松林。所有地形仍为原Plain/Road/Forest；不由贴图决定疆域/伤害。

## 2. 数据部分

### 2.1 原有配置增加内容

| 类型/文件 | 增加内容 |
| --- | --- |
| CrownUnitCsvData.cs内CrownFaction | Northern=3追加枚举，不改旧值 |
| CrownFactionCsvData.csv | Northern名称、独立徽旗/顶栏旗、四单位IDs、Northern总部族、Hunter初始单位、TerrainJsonKey；贡品策略10/20/150 |
| CrownHeadquartersCsvData.csv | Northern三级LevelIds、名称键、hq-northern-1/2/3模板、独立模型键和两段升级动画 |
| CrownMapCatalogData.asset | 新增三个总部模板，沿现有HQ2×2占地/绘制规格，按真实图片测尺寸；不改地图逻辑布局；通过官方Editor序列化保存 |
| Data/FactionTerrain/CrownFactionTerrain_Northern.json | Version1/Faction Northern，Plain映射独立雪地、Road沿现有道路、Forest使用新雪松模板图集及真实UV/脚点/Bounds；不手写Unity资产 |
| Data/Animations/Northern总部升级 | 正式Presentation动画资产，复用现有总部升级演出/声音/特效Task，链接目标新模型，沿公共回合推进 |
| CrownAiRoleCsvData.csv与AI/northern-voivode/ | northern-voivode独立角色、入口CrownAi_northern_voivode.json及roster/tactics/formations/front/research JSON；从当前稳定角色选共享策略Task，删旧单位/科技身份，四单位实际AllowedUnits与UnitRoster完整映射，MaxBaseTier3、四单位MaxRecruitTier3；避免无贡品支付与维护风险 |
| 本地化 | 阵营/总部/北境AI名称、身份描述，中英完整 |

动态状态沿原Setup、CrownPlayerInfo.Faction、总部Tier和ECS资源；不新增阵营管理器或地图状态副本。

## 3. 游戏逻辑部分

### 3.1 原有逻辑改动

| 入口 | 方向 |
| --- | --- |
| CrownSetupRules与阵营选项/菜单徽章 | 枚举/实际注册数据动态生成可选项，审计所有固定3及数组边界；旧选择值保持兼容 |
| CrownFactionTerrainRules / CrownFactionTerrainLayout | 新阵营纹理/松林走已有配置和缓存；扩大必要阵营槽位，不另写逐格硬编码替换；核对实际状态编码/材质数组容量支持4阵营 |
| CrownHeadquartersCsvData / CrownMapCatalogData.HeadquartersTemplate | 新三级族走原模板和显示入口，无按名字推断等级；现有地图据点占地与首都映射按玩家阵营适配 |
| AI角色加载、候选与费用 | 沿既有公开角色/招募入口，四单位候选与当前北境身份一致；复用本批经济篇的统一支付与维护预测 |

若固定阵营容量存在于shader/资源契约，必要向后兼容扩容纳入本篇，记录影响与原三阵营回归；不改变玩法核心生命周期。

确定权重契约：CrownFactionTerrainLayout的RGBA分别编码Empire/Republic/Goblin/Northern，中立为(0,0,0,0)，中立贡献=max(0,1-sum(weights))。C#静态像素、Weights、过渡from/to缓存与BuildPalette四分量同步；Crown_FactionTerrain.cginc消费完整float4并循环4，不把带中立的权重强制归一（仅处理数值误差导致sum>1的保护）；草地细节dot四阵营后加中立余量×默认细节1，Crown_TerrainSurface.shader同步。验证北境↔中立、北境↔各旧阵营、旧阵营↔中立及疆域过渡，防止中立边界消失。

## 4. UI部分

### 4.1 原有View/Controller改动

| View | 控件 |
| --- | --- |
| CrownSetupView / CrownMenuView | 选择列表/徽旗按实际注册阵营覆盖北境，新增独立图标；原静态控件变化同步各自UiBuilder |
| CrownBuildingView / CrownProductionView / CrownBoardView | 沿已有总部详情、升级与阵营名/旗显示，不新建平行页面 |

| Controller | 监听及刷新 |
| --- | --- |
| CrownSetupController / CrownMenuController | 复用现有ModelWrapper和Show刷新，列表切换北境正确、重开不漏项；固定事件同View寿命、目标换绑不捕获过期数据 |
| CrownBuildingController / CrownProductionController | 原总部族/模板入口读取新名称和模型，升级预览按当前Tier；沿原生命周期 |

### 4.2 UiScene配置与导出

需更新Prefab时：各自Builder→Assets/Scenes/UI/CrownMenuUI.unity或CrownBattleUI.unity原Group内Connected Prefab→Exporter实际导出Assets/Resources/Crown/UI/同名asset→验证原CrownStages资源路径，恢复Main场景。仅动态列表内容新增且Prefab结构未变时，不无故改导出资产。

菜单徽旗采用完整枚举顺序四旗静态布局：CrownMenuUiBuilder构建Empire/Republic/Goblin/Northern四张Image，FactionEmblems索引严格等于CrownFaction；在原菜单右侧2×2编排，固定按钮区域保留。同步Menu Controller当前数组读取、Prefab和CrownMenuUI场景导出。设置页已有Enum.GetValues动态选项，回归第四项即可，不另建阵营列表。

## 5. 美术部分

### 5.1 美术资产完整性检查

| 资产组 | 现有参照与结论 | 制作与落点 |
| --- | --- | --- |
| 三总部完整图 | 已有Empire/Goblin总部提供地图比例/风格，不能代替北境造型 | 三张独立透明完整总部，统一受光/俯视透视、雪顶、少量蓝色玩家旗布；原图ArtSources/Animations/Originals/Crown/Art/Buildings/Crown_HQ_Northern_<tier>.png，运行同路径Assets/Resources；保留建筑入口/道路接入与固定脚底；全部等级为紧凑建筑实体，无庭院、内院或围合空场。当前HQ族沿既有单朝向模板，本篇不新增地图四向变种，若需四向则另按技能完整流程 |
| 升级表现 | 复用公共升级烟尘/锤/庆祝特效与现有演出Task | 正式动画作者资产引用正确目标等级模型，不重画公共特效；原木哨所/木石堡垒/宫殿体量递进 |
| 雪地与雪松 | northern-terrain-concept.png为原画；现有地表/树林工具可复用，图不可复用 | 新增可平铺雪地、透明雪松组合图集；ArtSources/Animations/Originals/Crown/Art/Terrain/Factions/，运行镜像；按实际显示×UV密度×6量测，不统一硬设1024、不放大低精度原图 |
| 道路 | 当前帝国暖土道路 | 直接复用路面，下层地表雪地提供两侧雪肩；检查弯道/交叉口/据点入口连续，不画方块边框 |
| 阵营徽旗/顶部旗/AI头像 | 无北境正式资源 | imagegen独立蓝白北境徽旗及领主头像，沿既有UI风格/实际显示尺寸、源ArtSources/General/Originals、运行Assets/Resources镜像；不复用其他国家标志 |

所有新场景图按import-art-assets启用完整Mip/Kaiser/Trilinear/bias0/sRGB/关闭读写，并调用CrownTerrainAssets.ConfigureTerrainSampling。新总部、地表/树图逐图地表标注按适用规则生成并人工复核；无可擦地表时保存全黑保护图，保留母版hash，不伪造地表擦除。模型、旗、染色、道路按同尺度编排检视。

雪松图集按当前CrownForestTemplateDocument要求制作8个完整树丛模板，规则4×2单元，分别记录真实SourceUv、ContentBounds、DrawSize/Offset/脚点与AllowBoundary；不以一棵树重复八份代替独立模板。AI六份独立子资源键均以CrownAi_northern_voivode为前缀且RoleId一致，formation职位由四单位roster填充，研究表不引用旧阵营科技。

## 6. 实现顺序与 Todo

1. [x] 追加枚举与配置、逐项排查固定阵营容量，保存任务前基线。
2. [x] 新总部/地表/AI及本地化数据，引用一本名册稳定ID；AI独立资源引用四单位及无错误旧科技。
3. [x] imagegen制作三总部、雪地/雪松、徽旗和头像，逐图检视、标注和官方导入，按实际显示精度导出与资源索引。
4. [x] 通过官方Editor直接维护目录模板与两段正式升级动画，不新增北境专用参数生成脚本。
5. [x] 修改必要View/Controller及UiBuilder；更新对应UI编辑场景Prefab、Exporter归属、实际导出，核对GameStage原注册和资源可加载。
6. [x] refresh编译与独立代码审查，修正硬阻塞；同步AutoDoc/Project/Factions/faction-styles.md、AutoDoc/Project/Settlements/index.md与AutoDoc/Art/Modules/maps/、AutoDoc/Design/maps/受影响现状，不把二三本解锁写成已实现。
7. [x] 主代理合并正式经营验收及资产编排/最终动态表现核验，清理轻量临时脚本；写Review，主干完整后Completed。

## 7. 分类验收覆盖

### 7.1 美术资产case

| 原编号 | case | 主干 | 检视与通过条件 |
| --- | --- | --- | --- |
| ART-01 | NORTH-TERRAIN | 是 | 检查实际雪地/暖土道路/雪松及纹理/模板引用、道路交叉口、疆域边界、据点入口布局；连续且可通行宽度可读，树林不遮没单位 |
| ART-02 | NORTH-HQ | 是 | 检查三总部模型、蓝旗染色、布局/脚点、两段升级和预览，体量递进与雪顶统一；原图与运行规格符合实测 |

### 7.2 程序功能case

| 原编号 | case | 主干 | 正式操作与通过条件 |
| --- | --- | --- | --- |
| FUNC-01 | NORTH-START | 是 | 从正式菜单/设置选择北境，开局首都前哨站、阵营与详情名称一致、初始猎人和一本四单位可招募；北境AI角色四单位实际候选及支付回归 |
| FUNC-02 | NORTH-UPGRADE | 是 | 同一首都按公共费用推进两次升级，名称/模型/等级依次正确，人口收入沿公共规则，不重复扣费 |
| FUNC-03 | NORTH-MOVE | 是 | 同一单位通过雪境Plain/Road/Forest与普通阵营对应地形，实际移动消耗和地形效果一致，疆域由状态而非纹理判定 |

与贡品/维护/一本同趟操作可共享日志，ART与FUNC分类独立。旧三阵营选择/地表/总部升级为关键回归；必要容量扩展必须在Review记录兼容和证据。

## 实施期补充（2026-11-06）

- 默认玩家色追加北境蓝；总部静态及施工染色使用通用蓝色调色盘4，保留旧1～3含义。CrownPlayerColors、CrownSettlementLayoutDocument及Crown_VillageForeground.shader同步。三级仅对实际旗布区域染色，雪顶与宫殿蓝金圆顶保留材质。
- 现有17份SettlementLayouts JSON显式增加Northern状态。普通据点完整复用现有Empire对应状态/施工资产及道路，保持公共村庄功能；总部表三状态改为北境专属模型与正式升级。无运行时按阵营回退分支。
- 总部升级在原3.6秒烟尘/锤击中点切换两张正式完整等级模型，沿现有庆祝特效；不新增施工逻辑。
- 雪地FieldScale4，最高缩放实测纹理长边需求约630像素；雪松4×2图集需求约1613像素，各单元627原生像素，按实测轮廓保存Bounds。总部2.6×48×6≈749像素，按通用管线规划。

## 首轮代码审查修正

- 两段总部动画首帧Offset按源/目标ModelOffset与目标画布尺寸计算，精确抵消目标中心先绑定造成的跳变；末帧零Offset匹配目标静态。
- 通用CrownVillageController.WholeFrame对完整端点从当前Layout.Models按SpriteKey解析该模型已有appearance，复用其TintRegions/TintPalette；非端点施工仍沿目标ConstructionTintPalette。配置引用仅随绑定保留，Bind/Close清理；无北境名分支。
# 验收修正趟次1补充

首次流程验收实际Northern总部处影响为-1，未出现雪地/雪松。修正静态`CrownFactionTerrainRules.Fill`和实时/观察/演出共用`CrownTerritoryRules.UpdateInfluence`的竞争者数量，统一读取`CrownFaction`枚举数量；玩家疆域计算继续使用玩家数量。复验四阵营与中立、静态/增量/演出快照，以及真实雪地树林编排和地形费用语义。此差异进行验收修正趟次1独立代码复审（round3）。
