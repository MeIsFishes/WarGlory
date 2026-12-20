# 地图加载界面

## 1. 核心数据来源

### 1.1 Component

CrownFrontEndComponent提供本次请求的地图ID。CrownLoadingController在OnUiOpen中查询并保存该地图引用，打开期间的进度通知不再重新查询地图。CrownBattleComponent只用于显示期间配对登记和释放UiBlockers，不改变战斗权威状态。

加载进度由BbxCommon的GameEngineFacade累计加载权重，并在数值实际变化时通过ListenableVariable<float>通知；项目页面不读取内部管理器或每帧轮询。

### 1.2 Csv和ScriptableObject配置项

CrownMapCatalogData提供地图名称、说明、地形与建筑布局；CrownPresentationData和CrownUnitCsvData提供单位表现配置。CrownLoadingView保存PreviewMaterials，由CrownLoadingUiBuilder写入Prefab。

LocLanguageList、Loc_zh_CN与Loc_en_US提供标题、说明、进度格式、失败提示及按钮文本。静态UiLocText引用在Init时缓存；打开页面时解析，并响应LocApi.LanguageChanged的语言变更或译文加载完成通知。

## 2. UI界面

### 2.1 关联界面Controller列表

CrownLoadingController继承UiLoadingControllerBase。Init只应用初始字号、收集静态标签并注册按钮；每次Open重置失败状态，查询本次地图、设置标题和说明、测量说明文字，并通过CrownMapPreview准备完整战场预览。首次启动没有地图数据时使用通用加载内容，不在进度回调中等待或补查地图。

预览复用CrownTerrainAdapter、整体建筑模型及初始单位；只在Open准备，进度变化或语言切换均不重建。页面打开期间持有预览，Close或Destroy时释放Texture2D、Sprite与实例材质。Hide只结束可见期的通知订阅与战斗阻挡；正常加载结束由引擎Close，因此不会在菜单切图时保留活跃加载页。

OnLoading仅钳制进度值、设置Fill.fillAmount和百分比文字，填充宽度由 Image 的横向填充比例决定，[UiCrownSurface](../../../UIItem/UiCrownSurface/UiCrownSurface.md) 为填充区着色并取精灵中心的不透明像素。进度更新不触发地图查询、标题更新、预览生成或布局测量。加载页基类及项目Controller均没有进度轮询或OnLoadingUpdate扩展。

### 2.2 每个Controller监听的Component变量

UiLoadingControllerBase在InitListeners中通过ModelWrapper创建Show生命周期的进度Dirty监听，绑定框架ProgressChanged。每轮开始先清零权重，再打开和显示页面；OnUiShow推送当前进度快照，后续SetLoadingWeight只在值变化时同步通知。没有有效估算权重时进度保持有限值，CompleteLoading在结束关闭前通知完成；不对相同进度重复派发。Hide、Close与Destroy按框架生命周期解除订阅。

CrownLoadingController在Show订阅LocApi.LanguageChanged，在Hide解除，Close与Destroy保留幂等清理。Open仍准备本轮地图和初始文本；每次Show补齐当前译文与进度，隐藏期间的语言通知不刷新页面，已经捕获的过期回调也检查显示状态。语言切换或译文就绪时只重新解析静态标签、翻译已缓存地图的标题和说明、测量说明并刷新百分比文本；不重新查询地图或生成预览。尚无译文时清空未解析文字，显示期间译文加载完成后由通知恢复。失败状态下语言通知刷新失败标题、说明与按钮，进度通知保持失败展示。

### 2.3 不同Controller之间的跳转关系

HighLevelWarGameEngine通过SetLoadingUi登记页面工厂。GameEngineBase每轮加载通过既有UiApi打开或复用页面，结束时Close回池；后续加载再次执行Open，Init仍只执行一次。GetLoadingUi<T>是公开的获取或打开入口，也用于实际Stage加载尚未开始时的预检失败页。

ShowFailure显示失败说明、重试与返回菜单按钮，隐藏百分比文字。RetryLastLoad和ReturnAfterFailure先Close失败页，再调用正式StageGroup入口；新一轮Open清除失败状态并准备本次地图。加载异常仍由引擎记录，页面不直接展示内部exception.Message。

重试卸载战斗时，CrownBattleComponent先使Changed等通知失效，允许回合横幅完成清理并解除监听，然后释放地形和状态资源，避免横幅中断时界面访问已释放地形。

## 3. 所属GameStage

全局加载页由引擎登记，使用既有GameEngine加载组Canvas、UiApi与控制器池。CrownLoadingUiBuilder维护原Prefab；本次生命周期和通知调整不改变Prefab、UiScene或导出配置。页面本身不创建或切换GameStage。
