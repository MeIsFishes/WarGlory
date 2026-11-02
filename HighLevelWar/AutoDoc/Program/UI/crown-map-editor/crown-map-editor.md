# 地图编辑器界面

## 1. 核心数据来源

### 1.1 Component

`CrownMapEditorComponent`保存地图草稿、当前工具和地形、选中格与据点、地图修订、撤销重做及保存快照。单位工具保存SelectedUnitId、SelectedUnitCell、HasSelectedUnit、MovingUnit、UnitOwner、UnitFactionFilter及UnitSearch；草稿中的Units和Buildings.Guards仍是单位权威数据。建筑菜单和效果页使用同一会话中的独立工作副本。

### 1.2 Csv和ScriptableObject配置项

`CrownMapCatalogData`提供地图、据点模板及占地；布局CSV仅索引JSON中的整体阵营状态及节点/矢量道路，见[地图内容与据点配置](../../Gameplay/map-content/map-content.md)。林岭和安塞列岛使用正式完整布局。`CrownRulesData`及单位CSV供地图规则和守军校验使用。界面文案读取本地化CSV，渲染材质由View序列化配置。UI导出资源为`Crown/UI/CrownMapEditorUI`。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。

### 2.1 关联界面Controller列表

`CrownMapEditorController`负责工具、画布、属性、文件、尺寸确认与编辑反馈；`CrownMapEditorMarkController`通过UiList显示地图标记，文件列表复用`CrownSetupMapRowController`。据点建筑配置使用`CrownSettlementMenuController`，效果编辑使用`CrownSettlementEffectsController`。`CrownEditorUnitRowController`与独立View/Builder/预加载Prefab组成单位目录条目。

静态布局由`CrownMapEditorUiBuilder.Build()`生成`Assets/Resources/Crown/UI/CrownMapEditor.prefab`。同一Builder的ReferenceLayout部分按855×483原画坐标映射至1920×1080参考区。左框、上方栏、标题分割线及工具分割线保持原画坐标，新增的地图设置及保留的新建、打开、另存为放在上方栏中部空位。`EditorMapName`、`MapSize`由Refresh读取当前Draft；过长地图名称省略，控件文字按中英文自动适配。

`ImportReferenceArt()`通过Unity TextureImporter导入面板并切分五个工具图标和六个地形缩略图，切片后显式保存Importer设置。TerrainButtons保持枚举索引，显示顺序为Plain、Water、Road、Forest、Mountain、Bridge，再通过TerrainScroll访问Hill与Shallow；Mountain在本页面显示为岩石。每格图片与名称位于同一槽内，TerrainSelectionFrames标识当前画笔，TabSelectionFrames标识标签。静态控件与引用由Builder保存，View不执行布局或刷新。

ToolsBody收折时隐藏，ToolsPanel保留标题并缩为标题高度，ToolsChevron使用原生线条避免缺字；地图设置清除据点选择并打开地图属性，尺寸调整仅保留属性面板Resize入口。顶部Check、Publish、ToolbarResize与页面InspectMap、LocateProblem、Publish调用链已移除。当前工具说明合并到底部状态。CrownSettlementRowController按目录可用宽度缩放，目录内容高度使用相同比例，避免窄栏裁掉据点行。

LayoutToolsPanel切换三种左框：地形为原画坐标(14,50,127,295)，据点目录为(10,46,168,383)，单位目录为(10,46,210,383)。三个标签为地形、据点、单位，在所有展开状态可见；据点目录内容相对ToolsBody下移27原画像素，滚动区位于(21,134)，宽146、高264。收折与展开保留当前种类。ToolHeaderDivider随种类修改宽度和位置。CatalogSpawnFilter直接设置筛选1，原CatalogFilter仍循环六种筛选。出生点工具枚举和左侧标签已由Unit替换，新放置据点默认不设出生点。

Units部分使用单位CSV、阵营CSV和Presentation配置，经ResourceApi读取肖像。目录按Tier和ID稳定排序；当前语言名称及ID参与搜索，阵营使用SupportsFaction过滤。UiList复用两列92×66原画像素卡片，手动布局的步距为100×72；ScrollRect内容高度按行数计算。当前兵种缺少肖像或地图显示配置时禁用卡片并由共享Tooltip说明。UnitOwner与SelectedUnitOwner文字均可悬停说明编号和替换规则；没有出生点时对应箭头禁用。

单位放置由HandleUnitClick优先于据点点击处理。连续点击调用CrownMapUnitEditingRules.Place；选择工具按逻辑占地检索地图Units及据点Guards，稳定锚点定位当前选择。据点目录模式优先选择据点，使全部占地有守军时仍能打开据点属性。右侧UnitProperties保存临时属性输入，Apply经规则写回；Move进入单次目标选择，Delete经CrownConfirmationController确认。Esc及取消清除待放置状态和旧提示，右键/中键仍只平移。Delete快捷键受输入焦点及模态条件限制。属性归属候选保留在Controller缓冲中，外部地图修订重新绑定权威数据。

UnitGhost复用Materials.Unit并设置源色配置与TeamColor，位置和尺寸取Presentation.MapSize/MapOffset及逻辑占地；PlacementProblem驱动红绿边框和错误说明。选中状态使用金色占地框。打开地图清除选择，尺寸修改前取消待放置及单位选择；撤销/重做后重新按锚点绑定，消失的单位使选择与移动失效。ReleaseUnitEditing回收条目、清空缓存和肖像并释放实例材质；页面隐藏关闭共享Tooltip。语言变更刷新标签、目录名称和属性说明。

CrownSettlementRowUiBuilder生成146×68原画像素的条目，ReferenceStep为74。左侧模型保持比例，右侧独立名称、金色实心占地格及占地说明，普通四边框为浅蓝，选中时显示金框。边框使用原生Image，设置锚点和Pivot后归零anchoredPosition，保持在父框内部，顶部按钮采用同样处理。矩形显示宽×高，十字及L形显示实际格数和本地化形状，不改动模型占地数据。问题条目禁用Button并显示Problem；UiEventListener保留ForwardScrollDrag及放置回调，UiList复用条目与占地格。条目Prefab同步导出至预加载配置。

画布复用`CrownMapPreview`，修订触发渲染，结束笔画提交一次撤销记录。`CrownMapStrokeResult`去重并分别记录改变、未改变及拒绝格；拒绝详情带坐标与原因。尺寸裁切先显示完整删除明细，明细区域可滚动，确认后才修改草稿。`ValidateEditable`检查打开文件的可编辑结构；Controller先准备候选会话和渲染，成功才替换当前会话及图像，失败保留原草稿、历史和渲染。

编辑器与战场统一经`CrownMapZoom`处理倍率：Step提供加减档位，Scroll共用CrownPreferences.ZoomSpeed与连续滚轮计算，AnchorPosition保持指针下地图坐标，Clamp限制全部入口。编辑器显示倍率以CellPixels定义的参考格尺寸为基准，与战场同尺度；Fit按视口与地图尺寸计算完整容纳倍率，FillViewport计算铺满倍率，两者均居中并沿统一边界限制。窗口尺寸变化时保留当前倍率，不将适配后的尺寸重新定义为标准倍率。预览与导入精度仍使用独立的ArtResolutionZoom预算。

据点目录、选中模型和放置虚影均由 `CrownMapPreview.RenderBuilding`读取完整阵营模型。透明缩略图按完整画布取景；放置虚影采用对应 `BuildingBounds`的大小与中心，保持脚点注册并包含风车叶片。Controller持有并释放预览的纹理、Sprite及实例材质，地图修订不生成第二份玩法或占地数据。

`CrownMapProblem`保存完整LocKey、参数、可选格坐标和BuildingId，Message通过LocApi直接解析；`CrownMapValidation.CollectCore`承接地图基础、占地与单位规则，原`CrownMapDefinition.Validate`和Catalog验证使用同一收集入口。`CollectMapProblems`再执行模板、建筑、装饰及可判定的全图效果组合规则。`InspectPublishedMap`在候选副本上规范出生点、补起始守军并收集问题；`BuildPublishedMap`消费同一结果，问题存在时不写发布文件。基础结构错误阻止候选准备，依赖无效结构的组合校验不继续执行。

页面不再生成ValidationRows或保存发布校验状态。ValidationScroll只保留笔画拒绝详情等编辑反馈。MapEvents的右键与中键PointerDown结束笔画并开始平移，Drag按Canvas.scaleFactor换算位移，PointerUp停止平移；左键继续TryCell及绘制/放置流程。右键不取消待放置项，Esc取消。

EditBuildingsHover监听Hover/PointerExit。编辑器单位目录、归属与出生点说明同样通过UiEventListener的通用延迟悬停打开。BuildingEditProblem根据选中据点判断无模板、无建设容量或模板Problem；按钮可操作性与悬停说明共用该结果。前三种基础提示使用CROWN_EDITOR_EditBuildingsNoSelection/NoTemplate/NoConstruction，模板Problem沿用既有LocApi文案。禁用Button仍由同物件UiEventListener接收悬停，打开CrownAttributeTooltipController；退出、页面隐藏、选择清除或阶段卸载关闭提示。CrownMapEditorUI的Group 2包含对应提示Prefab。

SpawnToggle只在右侧SettlementProperties内保留。SpawnSettingProblem同时核对非总部2×2模型及实例的完整四格占地、出生点容量；SetSpawn继续通过既有模板验证及事务提交。禁用时SpawnToggleHover显示CROWN_EDITOR_SpawnShapeRequired或SpawnLimit原因，退出关闭。

地图边缘平移复用 CrownMapNavigation.ScreenEdgeDirection，从 UiApi.CursorEdgeDirection 读取框架按实际系统约束矩形计算的方向；只有有效游戏显示区最外侧实际可达像素触发，不再使用地图视口边界或要求射线命中地图。普通工具栏不缩小最外沿触发范围，顶部、底部均与鼠标热点约束边界一致。OnCrownUpdate 继续检查文本输入、模态界面及笔画/拖动状态，只移动 CanvasMap，不修改草稿或撤销历史。仅边缘平移通过 CrownCursor.ReportEdgePan 报告实际平移量，显示对应视野移动方向的圆角折线箭头；右键/中键拖动保持淡蓝默认指针。未发生边缘平移的帧恢复默认指针。

### 2.2 每个Controller监听的Component变量

`CrownMapEditorController`通过ModelWrapper创建Show生命周期的`Changed`监听，`PrepareForStageLoad`绑定当前会话并显式完成加载准备。Hide解除模型刷新监听；再次Show读取当前会话刷新面板，地图修订变化时补绘预览，语言变化时补齐单位目录。隐藏期间的模型通知不触发该刷新回调。关闭及Stage卸载释放渲染、选中状态及临时列表；建筑菜单子页的工作副本和监听详见[建筑配置](../crown-settlement-menu/crown-settlement-menu.md)。

### 2.3 不同Controller之间的跳转关系

主菜单进入地图编辑器；返回、新建和打开在当前草稿未保存时显示保存、放弃与取消选项。据点属性可打开建筑菜单，建筑菜单可打开效果编辑页；子页应用提交到父缓冲，父菜单应用才改动地图。

未保存弹窗的保存分支仅在Save成功后执行原continuation；失败保留脏草稿和当前弹窗，仍可取消。打开内置地图使用新custom ID及独立候选，不修改Catalog内置实例。草稿保存不修改已创建的Battle ActiveMap。Undo/Redo可操作性读取当前历史，现有Button通过ColorTint表达禁用，没有独立禁用标记。

## 3. 所属GameStage

`CrownStages.CreateMapEditorStage`创建`CrownMapEditorStage`，加载`CrownMapEditorUI`。`InitializeMapEditor`创建并回收编辑会话；`PrepareMapEditorRendering`在LoadItem内绑定会话并准备资源、初始渲染，卸载释放渲染。

配置源为`Assets/Scenes/UI/CrownMapEditorUI.unity`，由`CrownUiSceneAssets.BuildMapEditorScene()`保存并经UiSceneExporter导出`Assets/Resources/Crown/UI/CrownMapEditorUI.asset`。更新Prefab后同样执行场景生成及导出，不手写导出数据。

出生点重编号时，普通据点Owner与地图单位/全部守军统一使用同一旧到新编号映射。失去出生点的玩家单位被移除，其保留的非出生据点转中立；原中立归属保持。裁切确认明细既列出越界删除，也列出出生消失导致的范围内单位、保留村守军删除及据点转中立。Resize仍是一项历史事务，Undo/Redo保存并恢复整张地图与全部归属。

打开已有可玩地图时保留合法编成，当前单位结构没有自动守军标记，不按名字或位置剥离单位。

`SelectedModelId`保存待放置变种。原MapEditor Builder新增`PlacementVariant`与`SettlementVariant`按钮，目录仍按玩法模板列出；循环可用模型后同步放置虚影、选中头像与名称。选中切换由`CrownMapEditingRules.SetSettlementVariant`提交单次撤销记录，放置通过原`PlaceSettlement`的可选模型参数执行。打开地图和取消工具清理待放置模型。固定按钮沿Init注册一次，Changed仍随Show监听；无第二份地图/建设状态。`CrownMapPreview`的头像缓存键包含模型ID和MirrorX，避免西/东共享图片时复用错误方向。
