# CrownBaseStage

## 1. 该GameStage所代表的逻辑含义

菜单与对局共用的配置、前端选择、音频及页面输入作用域，由CrownStages.CreateBaseStage创建。可变前端状态在CrownFrontEndComponent中。

## 2. 系统中与哪些GameStage组合

初始组合为CrownBaseStage与CrownMenuStage；进入对局后为CrownBaseStage与CrownBattleStage。框架Game Engine Stage自动保留。

## 3. 在何时加载、卸载

HighLevelWarGameEngine.OnAwake调用EnterInitialStageGroup创建并缓存Base；菜单与战场切换保留它。完整活跃组合不包含Base时由框架卸载；重新启用同一Stage会重新建立前端状态。

Main场景只保留配置完整的CrownBootstrap作为启动引擎，UiCanvasProto指向CrownCanvas。Editor非Play状态下，MonoSingleton.Instance只查找现有对象（含未激活对象），没有对象时返回空，不会在查询时创建无配置的场景对象；运行时仍沿原单例初始化与按需创建入口。

GameEngineBase在单例登记后检查当前引擎身份；被拒绝的重复对象直接退出Awake，不再创建ECS单例Entity、UI场景或初始Stage。重复对象销毁时也不清空GameStage窗口正在使用的有效引擎引用。编辑器单位预览通过查找场景内已配置的HighLevelWarGameEngine临时使用染色材质，不通过Instance访问器自动创建空引擎；材质引用在验证结束后恢复。GameStage entry仍由框架GameStageEntryLauncher派发到正式组合入口。

## 4. LoadItem项

Crown 数据组从 ScriptableObjectAssets 正式登记表加载，其中包含 Grizzik 融合单位模型引用的动画。InitializeFrontEnd 完成科技、英雄、模型和召唤配置校验后，建立前端状态并初始化 CrownCursor。模型动画组缺失会中止前端初始化，光标和依赖前端状态的背景音乐都无法启动。新增动画通过 BbxScriptableObject.ExportAssetPath 登记。

InitializeFrontEnd作为首个LateLoadItem，在Crown数据组可用后通过EcsApi.AddSingletonRawComponent创建前端状态。组件Allocate初始化快捷键帧标记并通过CrownHotkeyBinding注册InputApi回调；Unload移除组件，Collect注销回调、清空帧标记、销毁染色材质缓存、停止音乐句柄与效果组，并恢复默认前端选择。

随后执行 `PrepareShaders`：通过 `ResourceApi.LoadNativeMaterials` 收集 `Crown/UI`、`Crown/Art/UI` 与 `Crown/Fonts` 中的作者材质及字体子材质，去重并由 BaseStage 持有到卸载。`CrownBoardRenderPreparation.WarmShaders` 在离屏目标上用原生 Canvas 与 SpriteRenderer 提交绘制，覆盖普通 UI 和带额外顶点通道的 UI，以及 Shader 已声明的裁剪和透明裁切组合；字体描边、阴影等 shader_feature 保留作者材质状态，不额外生成项目未使用且构建可能剥离的组合。Editor 同步编译并校验每个 Pass；批次结束统一回读等待 GPU 完成后加载项才结束，日志记录材质与提交数量。异步加载按材质让出执行，首个菜单开放操作前完成准备；之后菜单、战场及地图编辑器切换保留 BaseStage，不重复全量预热。同步 Load 同样完成预热。

探针只创建临时渲染组件，不创建页面 Controller、不调用菜单 Show、不修改战局；每批使用材质副本，并在结束、取消或异常时释放探针、临时材质、精灵与渲染目标。每个加载帧结束前禁用探针，最终恢复渲染目标与 Editor 异步编译设置。各地图原有的地形、动画及聚落资源准备继续由对应 Stage 执行。

## 5. 逻辑项

### 5.1 System列表和简要功能概述

CrownAudioSystem仅在前端作用域首次启动时播放固定的Crown_Music_Empire循环BGM，并持续应用音量设置。菜单、遭遇战配置、对局、阵营和观察方变化均不触发换曲；MusicStarted控制一次性启动，不再保存音乐阵营。CrownPageInputSystem在框架InputSystem后同步已改键的注册，先处理最上层页面返回，再调用已显示棋盘的HandleInput；消费帧标记防止同一次取消穿透页面。两个System均由Stage托管，前端状态未就绪时休眠。

### 5.2 StageListener列表和简要功能概述

当前无。

### 5.3 可能启用的Task流程和简要功能概述

Base不直接启动业务Task。对局AI Task由BattleStage中的CrownAiSystem调用。

## 6. 关联UI

Base本身不登记UiScene；菜单与战场页面分别由对应Stage加载。全局加载页由HighLevelWarGameEngine设置。共享输入System通过UiApi处理既有页面，不创建UI层级。

## 7. 读取的配置数据

加载Crown数据组，包含CrownUnitCsvData、CrownRulesData、CrownMapCatalogData及CrownPresentationData。设置经CrownPreferences独立存入PlayerPrefs；音频通过AudioApi，图像通过ResourceApi使用。

GameStage.OnLoadStageData 在实例化 BbxScriptableObject 后、调用 Load 前保留作者资产名称。逐帧动画的 ResourceKey 因此继续对应资源索引中的文件名，不携带 Unity 自动添加的 `(Clone)`；定义登记、准备租约和卸载仍由既有 FrameAnimationAsset/ResourceApi 生命周期处理，作者资产不被修改。

