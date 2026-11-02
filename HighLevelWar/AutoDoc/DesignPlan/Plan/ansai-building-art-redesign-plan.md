# 安塞列岛普通建筑与动画补齐实施 Plan

## 1. 需求明确
### 1.1 需求对齐
1. 四类加成据点补帝国、共和国、哥布林空置/一阶/二阶完整图与两段施工；沿外围篇4.5的功能轮廓、不同类型院落布局，不能只改屋顶颜色。
2. 普通L形村庄补三阵营空置/农田/商站、两条互斥建设过程；中立小村庄与未启用出生院落复用已有独立中立图，后者不变总部、不加路线。
3. 中央营地补中立及三阵营完整十字院落；保留20格双格十字、四向通路、资源属性及无建设/拆除/招募的边界。
4. 三阵营拆除/取消/易主沿现有SettlementBody和现场拆除效果，必须显示对应阵营的from/to/base整图，不出现旧阵营或等级；不改订单、退款、功能和收入规则。
5. 总部不重绘、不改已有PNG/升级Sequence；将安塞当前精确placeholder布局索引改回已有headquarters布局，使用已确认模型和升级表现。其余未摆放旧目录不迁移。
6. 独立原图、逐图地表标注与正式导出；检视固定屋顶/入口/脚点、施工中间态和成品衔接。前置三篇均a-d，待本批合并正式验收，不能视为已验收。

### 1.2 验收方式与资产覆盖
默认流程log验收；主代理经Assets/Resources/Editor/CrownBattleStageEntry.asset及GameStageEntryLauncher.Start进入安塞列岛，和前篇共用建造/装配/升级/取消/失去操作。所有原编号均主干。ART由主代理逐组检查正式资产和组合，不额外启动截图验收；实际游戏检查用于功能log和用户要求的最终成品/UI差异复核。

| 美术case | 原编号 | 正式资产与检视 |
| --- | --- | --- |
| ART-B1 | ART-01、02 | 四类×三阵营×空置/I/II，来自12组完整9帧；各类型独立构图、三级共同屋顶/脚点/门位；与外围4.5轮廓和一阶简陋/二阶适度完善对照，不能以颜色替换代替阵营 |
| ART-B2 | ART-03 | 三组L村庄9帧的空置/农田/商站、营地中立+三阵营、独立中立小村/出生院落；核对互斥、L占地/十字道路、无placeholder路由 |
| ART-B3 | ART-04 | 全部JSON Models/UnoccupiedModels、地图预览/战场/编辑器同一Find路由，检查三阵营及中立无回退/错配；总部现有资源hash保持 |
| ART-B4 | ART-05 | 30份新正式施工Sequence，每段5帧/完整UV/稳定配准；末帧与对应静态成品为同一个SpriteKey，静态与施工玩家色一致，地图普通/最高倍率的清晰度和草边 |
| ART-B5 | ART-06 | 四类各8条及村庄8条共40可达转场×三阵营，原SettlementBody/现场拆除效果配正确from/to/base阵营图；一二阶拆除、施工取消与施工易主，首/中/末Pose及最终empty，不误用另一阵营绘制clip |

### 1.3 功能覆盖
| 功能case | 原编号 | 生产入口与操作证据 |
| --- | --- | --- |
| FUNC-B1 | FUNC-01 | ConstructionRules/ActionRules：三阵营四类型建设I/升级II，对照实际View当前资源/clip记录，空置无来源；与前篇合并 |
| FUNC-B2 | FUNC-02、04 | Clear/Cancel及原拆除事件：完工和施工中易主、取消/拆除，记录订单退款/效果清除/新拥有者empty资源，不改变规则；ART-B5另判品质 |
| FUNC-B3 | FUNC-03 | 总部既有级别与升级、普通村庄农田/商站互斥、中央营地无菜单/招募，关闭出生位中立院落仍非HQ；日志核对资源key/配置与实际动作 |

旧回归：既有林岭/总部资源、非安塞布局优先级、来源与装配、动态图/动画资源租约、地图道路通行与迷雾归属。验收临时脚本和附属文件每趟后清理，无新测试框架。合并趟次和证据路径按步骤e统一落盘。

## 2. 数据部分
### 2.1 涉及到的数据概览
无新增Component/CSV类/ScriptableObject类，无玩法字段。复用CrownSettlementLayoutDocument及CrownWholeSettlementAppearance、原CrownAnimationData Sequence/SettlementBody、Catalog/Model/Transition配置；只维护当前图的外观路由与正式资源。
### 2.2 原有配置/资源条目改动
| 数据源 | 改动 |
| --- | --- |
| 四个CrownSettlementLayout_anse_{recruitment,blade,hospital,armorer}.json | 保持Placeholder=false/SharedGrassEdges=true/UseSharedTransitions=false、DrawSize2.6/Offset(.5,.2)、道路入口；替换9个Models为对应三阵营三个状态，四类中立分别独立破败初始图；施工clip按阵营路由 |
| CrownSettlementLayoutCsvData.csv | 仅安塞精确village-l/camp-cross/spawn映射到新三个JSON；安塞9个总部精确行指向既有headquarters；其余通配/林岭/旧未摆放条目不改 |
| 既有40个Body转场、Model/Visual/Transition CSV | ID、From/To/Base、Kind、ActionVisual、退款及效果不变。对全部Body的Region/Subjects/Outline明确收敛为功能建设区，逐类型逐阵营核对覆盖不足和过度覆盖，不让固定主屋、井、围栏进入像素差分拆落。通过Unity直接维护正式资产，不新增参数生成脚本；模型CSV基准图保持前篇共享参考，实际显示由显式布局覆盖 |

### 2.3 新增配置与资产条目
| 作者源 | 新条目 |
| --- | --- |
| CrownSettlementLayout_anse_village.json | 三阵营各empty/anse-farm/anse-trade共9，互斥模型不混合；中立复用Crown_Settlement_Unoccupied_RuralSmall；2.6绘制/相同offset，道路前入口和院内节点接既有主路 |
| CrownSettlementLayout_anse_camp.json | 中立及三阵营各一；DrawSize6.6，四张以透明十字路口为共同landmark只平移配准，Offset(.5248494,2.52484941)使该landmark对齐逻辑center(.5,2.5)；连接N(.5,-.5)/E(3.5,2.5)/S(.5,5.5)/W(-2.5,2.5)，仅四端外接，不改20格逻辑 |
| CrownSettlementLayout_anse_spawn.json | 三阵营empty复用现有Whole_Spawn_*及已有中立Town。四向路口保持开放；不增路线，无功能动画。启用出生位由ActiveMap转换为真实总部，未启用/后续占领仍普通院落 |
| 30个CrownAnimationData资产 | AnseFaction-{类型}-{阵营}-{Build/Upgrade}共24，AnseFaction-Village-{阵营}-{Farm/Trade}共6；Presentation、GroupedByName=Crown、Sequence5帧×.16秒、无SettlementBody，全UV，直接MCP维护正式asset |

### 2.4 原有数据类新增字段
| 类 | 字段/默认值 | 语义、兼容与验证 |
| --- | --- | --- |
| CrownWholeSettlementAppearance | bool ConstructionFullFrame=false | true表示施工帧是配准完整画布，不能把旧source整图叠到透明处；本次五类型三阵营施工外观显式true。既有Version2 JSON缺省false保留林岭透明局部主体overlay，不自动迁移。验证true时ConstructionRegion=全UV、引用clip无Body且各Frame.SourceUv全幅/Scale1/Offset0 |

原头三篇共享基础帧仍被通用Model/Visual/Body定义引用，当前不删除；新增正式阵营Models消除本图显示回退，不为了清理破坏有效合同。

## 3. 游戏逻辑部分
### 3.1 涉及到的游戏逻辑概览
不新增System/StageListener。CrownWholeSettlementRules.TransitionClip已按阵营布局选择Build施工clip；非Build沿现有Body。Board.Settlements的Artwork(from/to/foundation)会通过同一layout/faction/owner重新解析正确阵营资源，再传WholeTransition，因此Body引用共享基准不导致换阵营。ValidateLayout扩展完整帧契约验证；Transition.Validate、资源准备AddClips/租约沿用。

## 4. UI与通用表现部分
### 4.1 原有Controller及Shader改动
| 类/资产 | 明确改动 |
| --- | --- |
| CrownBoardController.Settlements | Build取同一to外观的ConstructionFullFrame并传给WholeConstruction，不扩展新播放生命周期 |
| CrownVillageController.WholeConstruction | 末尾增加可选bool fullFrame=false；true使用全画布Region并设现有_SettlementWholeConstruction=1，false保持原overlay。继续原RetainAnimationSprite/Dispose、SyncWholeMaterial和末帧WholeModel；不修改View/Prefab/UiScene |
| Crown_VillageForeground.shader | 注册完整帧模式（RegisteredFrame且WholeConstruction）只输出该帧的Alpha/颜色，透明像素保持透明，不over旧source，也不进行初段source交叉淡入；原非完整帧和Body调用的overlay/淡入保持。复用已有uniform，不新增材质或平行Shader |

这是必要通用合成合同修正，新增公开参数及可选序列化字段，按大型契约审计记录，策划流程已默认授权。Version2字段缺省false、可选参数缺省false，既有JSON/调用无需迁移，林岭原透明主体合同保留。新增字段、调用方、Shader/租约、正式Review均纳入本篇code review。回归同时验证true完整帧的首/中/末透明区与半透明边缘无旧source残留，以及false旧林岭overlay保留底图、最后成品和租约释放，不能只检查clip文件存在。

## 5. 美术部分
### 5.1 风格与完整性核验
| 资产组 | 已有候选 | 复用结论/依据 | 缺失及处理 |
| --- | --- | --- | --- |
| 四类加成基础图 | AnseBonuses/Crown_Anse_*_Frame_01..09 | 不能以共享图充三阵营；其中Blade九帧已具帝国灰泥旧木灰瓦完整风格，可从正式Originals明确复用到帝国专属组，余组重新制作 | 完整12组（11重绘+1明确复用），帝国灰褐泥墙旧木灰瓦，共和国浅灰泥暖棕陶瓦/拱券/局部克制玻璃，哥布林粗板茅草/捆绑/双尖武器梁；小青蓝布片玩家色，屋顶自然色 |
| L村庄 | AnseIslands共享旧图；SettlementFactions/Whole_Village_*及Granary/Market_* | 后者为长形6格，不能直接冒充L形；仅作材质画风原图参考 | 新3组紧凑L形完整状态，主屋/井/门/围栏固定，两路线从同一empty分支，农田和交易棚不同时出现 |
| 中立四类型 | 旧共用empty | 尚不足以区分独立无人占领/拥有者空置 | 新独立低饱和破败初始图各1；保留号角集合地/冷炉烟囱砧/草屋药圃绿色十字/胸甲架轮廓，不营业，无玩家旗布 |
| 中立小村/出生院落 | Unoccupied/RuralSmall、Town，既有独立中立图 | 现有对应规格与身份可复用，检查正式母版和当前标注；不重绘 | JSON精确绑定，不走Placeholder模型 |
| 出生院落占领态 | Whole_Spawn_{Empire,Republic,Goblin} | 已有完整2×2阵营原图，可复用，不是总部 | 精确JSON绑定，保留其合法路口/无新路线 |
| 中央营地 | 旧Anse_Mercenary/Unoccupied_Camp | 既有十字轮廓可参考，但完整本图三阵营与四向开放关系需补 | 新中立及3阵营单幅整图各1，6.6画布、四端开口、中央及连接通道透明留空，附棚与生活/防御物沿侧布置；不加功能动画 |
| 总部 | Crown_HQ_*共9个等级模型及6份现有升级clip/headquarters JSON | 已确认完整资源，保留 | 只纠正本图布局索引，无重绘/参数变更 |

### 5.2 新增美术资产与规格
| 资产 | 数量/状态 | 路径与规格 |
| --- | --- | --- |
| 四类三阵营施工完整帧 | 12组×9帧=108张；01empty，05I，09II，Build01..05/Upgrade05..09 | Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_{类型}_{阵营}_Frame_01..09.png；同组共用画布、固定房屋参照，单图全UV；优先请求高清3×3母页，不能按单帧包围框缩放 |
| L村庄三阵营 | 3组×9=27张；01empty，05farm，09trade；Farm01..05，Trade01/06/07/08/09 | 同目录Crown_Anse_Village_{阵营}_Frame_*，同空置、互斥分支；每段5帧 |
| 中立四类 | 4张 | 同目录Crown_Anse_Neutral_01..04.png，依次Recruitment/Blade/Hospital/Armorer，由隔离2×2原页完整Extract，无UI符号或玩家旗布 |
| 营地四归属 | 4张 | 同目录Crown_Anse_Camp_{Neutral,Empire,Republic,Goblin}.png，单幅高精度真实Alpha，参考十字轮廓；不画道路/硬边地台 |
| 标注/原图 | 每新图独立1对，合计143PNG标注+绑定JSON | ImportSprite归档Originals镜像；GroundAnnotations同路径镜像；母页另存ArtSources/AnseFactionSheets附提示词，不能留运行依赖；无过渡也交全黑标注 |

### 5.3 制作、动画与导出合同
1. 使用内置imagegen逐资产/变体生成，参考已检视三阵营完整母版及功能草图，不用运行降采样图。每组固定主屋、井、门、工作区和地面基线；安全留白，无道路、人物或文字。自动草色处理只作初稿，不替代逐图语义检查。
2. 沿已有CrownSpriteAtlasComponents.Extract提取完整主体，再Register显式固定屋脊/烟囱物理landmark，只平移、不单帧缩放，统一画布并核验不裁切。每组从清晰母页开始，若主体跨格使用整主体组件提取，不按UV硬切断。逐图检查9帧递进与固定点，失败重新生成或编辑该组，不用模糊多次改画。
3. 30份无Body绘制clip通过MCP内存C#直接编辑正式资产并BbxScriptableObject.ExportAssetPath；AssetPath用现有CrownAnimationResolutionAssets.AssetPath约定，无新动画参数生成器。静态01/05/09直接共享各施工帧同资源，末帧无重画跳变。全部新完整帧按ConstructionFullFrame=true的替换合同播放，不叠旧底图。Body元数据仍与40条CSV合同匹配；Cancel保留from完整模型加施工现场退出，Demolish用from/base分解到to，不承诺不存在的逆序绘制播放。

   Body固定主体保护是明确实施项：五类型在三阵营内采用共同功能区蓝图（不同类型不强制同院形），生成后为每类型按三阵营合并检视的功能设施轮廓维护正式Region/Subjects/Outline，排除主屋、井、固定围栏和自然植物。不能因全画布已经“覆盖”功能区就保留全画布；逐像素difference阈值.003会把笔触色差算变化，因此位置固定不足以证明安全。检视一/二阶拆除与施工易主的开始/中间/结束，确认固定物不会拆落、功能物不漏残；如某类型三阵营无法共用安全掩码，重制该组到共同功能区蓝图后再验证，不新增阵营专属旁路。门位、固定屋顶和功能区边界由原图检视决定并记录，不提前伪造最终UV。
4. 每新图ImportSprite捕获正式母版。按实际显示消费者测量：2.6地图最大374.4px；营地6.6最大950.4px；现有建设菜单220方形预览3倍660px，完整图取两者最大（普通660，营地952四像素对齐）。新母版不足优先重生成，仍不足保留原生并记录PreserveReason，禁止插值放大冒充达标；中立/已占领及全部施工帧取同组最大需求，不缩坏配准。
5. PlanSharedSprites仅本次keys；GenerateSettlementGroundAnnotations逐图初稿，配母版逐一修正草皮/裸土/道路薄边，保留作物/灌木主体、建筑脚点与玩家布片，保存对应来源JSON不手改hash。原图/UV变更后只重建受影响标注再复核。
6. 原Start(false,keys)/Continue分批导出、ConfigureImports/VerifyImports和Finish索引；核对真实导入纹理尺寸、GUID/源/输出/OutputSourceHash/OutputGrassHash、Mipmap无串图/不可读、资源key及组加载。全部新图为独立全UV，原页不在运行Resources。
7. 同尺度检视中立与三阵营全部状态、逐组动画首中末及两种玩家色、普通/最高倍率草地与道路背景；主屋/脚点不抖动、屋面不误染、透明院落入口衔接真实路。所有普通Template/布局资源通过正式校验，缺图或回退不能只因文件存在判完成。

### 5.4 现有美术资产改动
仅本图JSON路由、派生新资源索引、必要正式Body区域；不覆盖前篇共享PNG、林岭图、总部PNG/Sequence。沿已有独立原图和资源key，未引用生成草稿归档或清理。直接相关现状文档：AutoDoc/Project/Settlements/index.md、Project/Factions/faction-styles.md、Design/maps/maps.md、Program/Gameplay/map-content/map-content.md、Art/Modules/settlement-construction/settlement-construction.md，仅记录实际完成覆盖与精度限制。

## 6. 实现顺序与 Todo
1. [x] 配置数据：按实际状态整理三新JSON/四已有JSON/本图索引、40转场的规格与前置路由，规则数值与逻辑占地保持。
2. [x] 游戏逻辑：ValidateLayout完整帧配置合同校验，缺省兼容确认。
3. [x] UI/通用表现：Board传参、Village可选完整帧模式与Shader替换合成，回归旧透明主体overlay/租约。
4. [x] 美术资产：20组来源（19新制来源+1已有帝国Blade合格帧复用；合计12 bonus+3村庄+4营地+1中立四类页），逐图检视/提取/配准，143张本次正式运行图及独立标注，MCP导入；失败母页留制作追溯不作运行依赖。
5. [x] 正式动画资产：直接MCP维护30份绘制clip及40份Body功能区域，逐类型/逐阵营防漏拆/误拆复核，不新增参数生成脚本。
6. [x] 资源导出：本次范围规划/标注复核/原导出器分批烘焙与导入验证，刷新现有两种索引。
7. [x] 配置接入核对：完成JSON精确资源键和阶段/阵营引用，Preview/Board/Editor同Find，全部40转场×3阵营和总部9静态/6升级原资源回归；独立代码审查。
8. [x] 文档与合并验收：更新当前覆盖/限制，进入全批队列；主代理合并功能log和分类资产检视、最终UI原画差异审计/临时材料清理/正式Review。
