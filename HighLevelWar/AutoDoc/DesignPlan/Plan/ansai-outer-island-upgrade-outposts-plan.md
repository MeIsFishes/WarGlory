# 安塞列岛外围岛屿加成据点实施 Plan

## 1. 需求明确

### 1.1 需求对齐
1. 对应 `AutoDoc/DesignPlan/2026.11.01/ansai-outer-island-upgrade-outposts.md`。验收方式：流程log验收；ART-01 由主代理检查实际资产与位置编排。ART-01、FUNC-01～06 均主干。
2. 安塞列岛旧四处军事据点替换为四方岛各两处实心2×2；保留九岛桥联、四角八村庄、出生位及中央营地。
3. 上征募、左利刃、右生命、下护甲，唯一专属路线，最多二阶。一阶完工依机制篇必须选普通兵种；二阶原目标原槽更新。
4. 数值按用户本轮确认：每处基础食物20/黄金10，无初始守军；一阶60/25、二阶100/40，均一个己方回合；升级无总部等级要求，仅要求本处一阶。升级不增加产出，不增加来源槽。
5. 兵种效果一/二阶：费用-8%/-12%；伤害下限+1/+1、上限+2/+4；生命上限+3/+5；护甲+1/+2。每档是总效果。
6. 机制篇已完成a-d，仍待正式验收；本篇不得声称其依赖已验收。四篇完成a-d后集中验收。三阵营完整覆盖归建筑篇；本篇提供四类功能基础整图、阶段及转场，建筑篇在同一资源/布局体系扩展阵营，不建立另一种拼装。

## 2. 数据部分

### 2.1 涉及数据概览
沿既有 Crown 数据组及地图实例菜单，不新增运行时权威状态、CSV类型或游戏阶段。新模板/视觉/完成组合/转场均使用现有表和正式动画资产。

### 2.2 原有配置改动

| 配置 | 确定改动 |
| --- | --- |
| CrownSettlementTemplateCsvData.csv | 新增 anse-recruitment、anse-blade、anse-hospital、anse-armorer；基础20/10，BuildLimit=2，ConstructionRouteLimit=1，RecruitmentEnabled=false，固定两阶VisualId |
| CrownSettlementVisualCsvData.csv | 四类各两个节点：anse-{recruitment,blade,hospital,armorer}-{1,2}，同类RouteId，Level1/2，二阶UpgradeFromVisualId指向一阶，实际完整图及建造/拆除动画引用 |
| CrownSettlementModelCsvData.csv | 四模板各empty/一阶/二阶规范组合，共12行；一档完整整图，不拼独立功能建筑 |
| CrownSettlementTransitionCsvData.csv | 每模板8条可达Build/Cancel/Demolish转场，覆盖empty→1、1→2、1/2→empty和两阶施工中取消/易主；引用真实正式Presentation动画 |
| CrownSettlementLayoutCsvData.csv、SettlementLayouts/CrownSettlementLayout_anse_{type}.json | 四类地图精确布局，主体2.6×2.6、偏移(.5,.2)，实际地表标注、道路入口。Placeholder=false、UseSharedTransitions=false；Models显式覆盖三阵营×empty/一阶/二阶，均引用本篇共享功能基础图，非空且Build的ConstructionAnimationId指向绘制图集clip。UnoccupiedModels提供精确空间TemplateId的Empty映射。后续建筑篇将这些明确共享绑定替换为各阵营独立图及独立中立图，不依赖空数组回退 |
| CrownMapCatalogData.asset | 四个空间模型 anse-{type}-4，Footprint=(0,0)(1,0)(0,1)(1,1)；本图移除military-north/south/west/east四实例，加入八新实例及唯一菜单 |
| Loc_zh_CN.csv、Loc_en_US.csv | CROWN_ANSE_BONUS_* 名称、阶段说明、岛屿侧别与地图描述；UTF8写入并核对两语言键及中文完整性 |

## 3. 游戏逻辑部分

### 3.1 原有逻辑改动

| 类 | 改动 |
| --- | --- |
| CrownAnseIslandsAssets | Build/Map 使用四新空间模板及八位置，生成唯一菜单，明确征募/铸剑/医馆/铸甲的BonusKind分别为Recruitment/Attack/Health/Armor，配置两档全部效果、确定费用与基础收益。沿现有Clone→验证→Undo/CopySerialized→SaveAssets流程，通过Unity MCP调用 |

不新增 System/StageListener/Utils。建设时钟、开工保障、强制选择、来源升级/易主均复用机制篇及原建设规则。无总部等级字段或附加门槛。普通建筑菜单与非本图内容保持现有实现。

## 4. 美术部分

### 4.1 资产完整性检查

| 资产组 | 真实候选及结论 | 处理 |
| --- | --- | --- |
| 四类功能整图 | 原型outpost-evolution.png是非透明概念图；现有Crown_Anse_Military/Forge等不覆盖四类型/等级 | 新增四类同构图完整整图与过程图集，原型作为参考，不把截图直接塞进游戏 |
| 三阵营四类全部状态 | 当前Anse占领路由为placeholder，不满足 | 由建筑篇扩展本篇正式布局/模型，最终全批次验收前必须补齐；本篇不把共享基础图称为三阵营交付 |
| 原村庄、总部、中央 | 现有资源存在 | 本篇复用并保留；其占位覆盖、三阵营普通建筑及动画归建筑篇 |

### 4.2 新增美术资产

| 资产组 | 规格及路径 |
| --- | --- |
| 四类型制作原图 | 每类一张1254×1254透明九宫格，归档ArtSources/AnseBonusSheets/；逐主体提取，再以固定屋顶/烟囱landmark作纯平移配准，不按各帧alpha独立缩放。最终每类9帧，共36帧，统一画布分别468/472/480/460，均高于地图最高需求374.4px |
| 空置/一阶/二阶及过程整图 | Assets/Resources/Crown/Art/Buildings/AnseBonuses/Crown_Anse_{type}_Frame_01～09.png；正式母版在Originals镜像，01/05/09直接作为empty/一阶/二阶，无重复成品。共享消费者另含220px编辑器预览，其三倍660超过原生，按规则保留原尺寸并记录限制，不插值放大。每图独立标注后原精度导出 |
| 正式Presentation动画 | 直接用Unity序列化维护 Assets/Resources/Crown/Data/Animations/CrownAnimation_AnseBonus_*.asset（遵循既有AssetPath约定）；Build全UV引用Frame_01～05，Upgrade引用05～09，每帧.16秒；结束帧与静态成品是同一资源。每类型8条严格BodyTrack，取消/拆除使用当前整图的解体/落下/透明度Pose，不宣称逆序图集。参数仅在正式资产中维护，不新增生成动画参数的Editor脚本 |

### 4.3 实际动画与中立显示合同
1. 每类型布局必须显式配置UnoccupiedModels的空间模板ID（如anse-recruitment-4）、Empty图与非空TintRegions/Palette，避免开局中立访问抛异常。Models明确共享基础图覆盖三阵营三个可达状态，不将其称为三阵营独立资产；建设完成态的ConstructionAnimationId绑定独立无Body的绘制clip，ConstructionRegion为全图。
2. Build走CrownWholeSettlementRules.TransitionClip的非空Models分支，经CrownVillageController.WholeConstruction显示九宫格实际绘制帧；Models不能留空，也不能用UseSharedTransitions禁用该路由。
3. 每条转场的BodyAnimation.SettlementBody必须具有匹配的FromModelId/ToModelId/Kind/BaseModelId；Build的Base为移除当前路线后的组合（此单路线为empty），Cancel/Demolish按BodyBaseModel公开规则确定。Body的Sequence每帧始终使用From.ModelSpriteKey、Scale=1、Offset=0、全UV，Poses数量与帧数一致，Region/Subjects/Outline均有效。Build从Growth0到1且不透明，Demolish从未破碎不透明到解体/落下/Opacity0；Cancel保留原已完成整图（包括升级取消保留一阶），施工现场沿原拆除特效退出，其他要求沿既有Validate。
4. Build的UpgradeAnimationId等于AnimationIds[0]，指向至少3帧、无SettlementBody的实际绘制clip；非Build不得填写UpgradeAnimationId。Cancel/Demolish经WholeTransition采样BodyTrack，使用当前类型实际整图与基础图，而不是异类型/异阵营帧；取消同时沿原施工现场拆除效果。该过程使用原Shader/Pose合同，不改调度或恢复独立建筑拼装。
5. 直接用Unity公开序列化编辑正式Body/Construction资产；可参照同尺寸旧军事据点合法BodyTrack的时间与Pose合同，但新引用、区域、From/To/Base全部核验。禁止只复制旧ID或把无Body图集动画冒充BodyAnimation。

本篇新增图片逐图/逐图集格生成并核查地表标注，使用现有CrownAnimationResolutionAssets；以母版/标注/需求hash重导出，资源字典与公开资源索引刷新。图集无背景/道路、无漂浮地台，工作区、炉、十字、胸甲等分别表达功能，不能仅换标牌。保持单一完整图绘制；施工/拆除不恢复独立建筑拼装。

### 4.4 确定位置与道路
地图坐标Y向下。北岛征募西(18,5)/东(22,5)；南岛铸甲西(18,35)/东(22,35)；西岛铸剑北(5,18)/南(5,22)；东岛医馆北(35,18)/南(35,22)。Footprint向右/下延伸两格，不占原x=20/21或y=7/8等主路。地图实际验证若有水格，仅修正本岛据点周边陆地与短支路，不移动九岛或桥。入口接向原道路的可达空地，检查逻辑占地、整图透视、留白、桥头和交战空间。

## 5. 实现顺序
1. 补四类视觉节点、模板、组合、转场及定位布局配置，保留既有ID。
2. 修改CrownAnseIslandsAssets的空间模型、八实例及唯一两阶菜单，配置确认数值，核验无新增运行时逻辑。
3. 制作四类基础整图/过程图集，按既有精度与地表标注流程归档导入、导出并校验索引。
4. 通过Unity直接维护正式动画资产的Sequence与引用，不新增动画参数生成脚本。
5. 用Unity MCP调用Build，重新加载Catalog、校验模板/菜单/全部可达模型转场/地图导航；保护并恢复Main场景。
6. 同步AutoDoc/Project/Settlements/index.md、AutoDoc/Design/maps/maps.md、AutoDoc/Program/Gameplay/map-content/map-content.md与AutoDoc/Art/Modules/settlement-construction/settlement-construction.md的当前已实现内容；新语言键写入两语言表并检查中文。

## 6. Todo
- [x] 1. 补四类视觉节点、模板、组合、转场及定位布局配置，保留既有ID。
- [x] 2. 修改CrownAnseIslandsAssets的空间模型、八实例及唯一两阶菜单，配置确认数值，核验无新增运行时逻辑。
- [x] 3. 制作四类基础整图/过程图集，按既有精度与地表标注流程归档导入、导出并校验索引。
- [x] 4. 通过Unity直接维护正式动画资产的Sequence与引用，不新增动画参数生成脚本。
- [x] 5. 用Unity MCP调用Build，重新加载Catalog、校验模板/菜单/全部可达模型转场/地图导航；保护并恢复Main场景。
- [x] 6. 同步AutoDoc/Project/Settlements/index.md、AutoDoc/Design/maps/maps.md、AutoDoc/Program/Gameplay/map-content/map-content.md与AutoDoc/Art/Modules/settlement-construction/settlement-construction.md的当前已实现内容；新语言键写入两语言表并检查中文。

## 7. 验收覆盖

### 7.1 美术资产
| 原编号 | 主干 | case及真实检视 |
| --- | --- | --- |
| ART-01 | 是 | A-MAP：主代理检查Catalog八实例/四模板、布局JSON与完整图/道路/桥头组合；四岛各2，独立实心2×2，模型功能可辨、入口可达，主路通透。三阵营美术需建筑篇齐备后一起检视；关联FUNC-01/02 |

### 7.2 程序功能
全为主干；每个编号限定本篇正式路径，不与其他篇同号混淆。由主代理流程log验收。

| 原编号 | case | 操作与可判定输出 |
| --- | --- | --- |
| FUNC-01 | F-MAP | 开局逐岛选中/占领，日志包含8个独立ID/4格占地，旧四实例不存在；非12处 |
| FUNC-02 | F-PATH | 单位从角岛经原路/桥到四方岛及中心，实际移动成功，不需要穿据点或先占领；静态导航只作开发检查 |
| FUNC-03/04 | F-BUILD | 四类型逐一建一阶、确认、升级二阶；输出费用/一回合时钟/基础20与10不因升阶变化/精确属性两档/同目标同槽/无第三阶；四类空置无属性效果，二阶不再弹选窗，另一同类来源与其他兵种不变；在一级总部时升级成功 |
| FUNC-05 | F-LOSS | 易主并重占，旧来源移除、目标清空、阶段空置；其他来源保留，重新建设才可选兵种 |
| FUNC-06 | F-OLD | 村庄农田/商站仍互斥且无强制窗口，中央无招募/建设/拆除，三阵营总部素材路径及升级沿原内容 |

### 7.3 入口与合并
复用 `Assets/Resources/Editor/CrownBattleStageEntry.asset` 的Startup（地图anse-islands），通过 `GameStageEntryLauncher.Start`。本篇a-d后进入同一待验收队列，主局与机制、界面、建筑篇共享占领/建设/连续确认/征召/升级/易主/取消操作与日志；容量配置另局由机制篇归档。正式e门槛在检查清单确定稳定趟次、玩家输入、分类case/原编号及证据归属。临时脚本只调用正式动作与入口，结束用Unity资产工具删除，不建立测试框架。

## 8. 审查与交付记录
待一次独立Plan审查。Git不可用，保留明确范围；不初始化仓库。成本和收益为用户本轮明确确认值，不能因旧值或旧文档改回；正式Review记录收益总量变化。


### 一次独立审查处理
原始结论不通过，见 AutoDoc/Temp/ansai-outer-island-upgrade-outposts-plan-review.md；四项成立发现已在原Plan修正，主代理结合当前代码复核，允许进入c。明确图集按从左到右、从上到下0~8编号，SourceUv左下原点为(col/3,(2-row)/3,1/3,1/3)，保留完整等格画布及每格约8%透明安全区；隔离边及Mipmap跨帧污染逐格核验，0/4/8切图不按alpha重新缩放。实际Build绘制最后帧使用对应独立成品整图全UV，不以裁图近似代替。Cancel/Demolish仅承诺现有当前整图BodyPose的真实表现。正式启动按入口序列化设置Startup.MapId=anse-islands。

### 制作阶段的必要调整（遵循原审查关注点）
生成原图为1254×1254透明九宫格，但实际alpha越过等格边界，直接UV取格会裁围栏。改用现有CrownSpriteAtlasComponents.Extract固定列中心/每行共同地线、不缩放提取完整主体；四类各9张运行单帧，Extract中间画布分别508/508/512/488像素（尚未landmark配准，不是当前正式母版），均高于374像素需求，裁切前景计数为0。实际动画改为引用这些独立Frame_01~09全UV帧，静态empty/一阶/二阶直接引用01/05/09同一图片，不复制近似成品；不再以原图1/3 UV直接播放。正式母版由ImportSprite归档到Originals镜像，原始生成整页另归档ArtSources/AnseBonusSheets，仅用于制作追溯，不替代正式单帧母版。图集运行副本在无引用后由Unity移除。逐图地表标注、共同尺度/朝向/脚点核验和资源索引保持原流程，不能把提取成功替代画质验收。

### c 开发验证结果
Unity作者Build成功，Catalog现30空间模板（21非总部）、安塞21实例、林岭6实例；CSV玩法29行、完成组合57行。最小临时探针调用生产入口180项通过，含八处实心占地/避开主路、同时开工容量、连续选择、全部满槽情况下一级总部升级、各阶实际费用/一回合、二阶精确属性、基础20/10不增产、原目标单槽及失去释放。输出AutoDoc/Temp/ansai-outer-island-upgrade-outposts-development-check.md，探针已用Unity资产工具删除。36帧从正式母版及修正地表标注导出（Continue=36/36，generated），36导入验证failures=0，Finish完成；没有重导无关905个旧图。Console0error，Main未脏。本结果仅开发检查，正式流程log和ART编排仍待全批次合并。

### 代码自审/审查期间修正
通用Register改从SourcePath的正式母版读取，禁止从已烘焙/降采样运行图反捕获；新增重复路径拒绝、显式replace参数（默认不覆盖不同源内容）、全部验证后写入、无变化时不触碰既有烘焙运行图。首次本篇配准发生在初次导出前，不含运行派生像素；后续改画须明确replace并重做标注/导出。Cancel沿既有合同保持原已完工基础图，只撤施工现场；原Plan“非Build均解体”表述已纠正，不虚构图集取消播放。

地图本地化说明写入DescriptionKey而非自定义明文Description，由原配置页LocApi读取；代码审查发现后已修正并将重跑正式作者Build。精度工具PlanSharedSprites在母版低于量测需求时补写PreserveReason，记录“保留原生不放大”，属于原精度流程局部记录修正，不改变尺寸/帧/UV/时序；由工具重规划并导出，不手改manifest。此通用工具文件已纳入本篇审查范围。
