# UI 运行时：自动打开、显示与生命周期保障

本章节说明框架**如何把页面级 UI 拉起来并显示**，以及 **`Init` / `Open` / `Show` 等在底层如何串起来、如何与池化、监听卸载对齐**。业务侧写法仍以 [mvc-controller-view.md](../new-class-examples/mvc-controller-view.md)、[hud.md](../new-class-examples/hud.md) 为准。

## 1. 谁触发「自动打开」：GameStage → UiScene → UiApi

带 **`SetUiScene(UiSceneBase, UiSceneAsset)`** 的 **`GameStage`** 在 **`LoadStage()`** 里，在 **`IStageLoad`、Additive 场景之后**会执行 **`OnLoadStageUiScene()`**，其中调用 **`m_UiScene.CreateUiByAsset(m_UiSceneAsset)`**（`UiSceneAsset` 在 **`SetUiScene`** 时被 **`Instantiate`** 一份，避免改坏资源）。

**`UiSceneBase<TGroup>.CreateUiByAsset`** 遍历导出数据 **`UiObjectDatas`**：首次为每条记录 **`Resources.Load`** Prefab，缓存 **`UiView`**、**`ControllerTypeId`**；然后对每个条目调用 **`UiApi.OpenUiController(uiView, typeId, 对应 UiGroup 的 Canvas.transform, show: false)`**，把 **`RectTransform`** 赋成导出时的 **Position / Scale / Pivot**；若该条 **`DefaultShow`** 为 true，再 **`controller.Show()`**（注释中强调：先设 Transform 再 **Show**，保证 **`OnUiShow`** 时布局已就绪）。

因此：**「自动打开」**指 Stage 加载阶段**批量**为导出列表创建/取出 Controller 并挂到分组 Canvas 下；**是否立刻可见**由 **`OpenUiController` 的 `show` 参数**与 **`DefaultShow`** 决定。

## 2. OpenUiController：池化复用 vs 新建

**`UiApi.OpenUiController(sourceView, typeId, parent, show)`**：

1. **`UiControllerManager.GetPooledUiController(typeId)`** 若取到实例：只再 **`Open()`**（不再 **`Init`**），挂到 **`parent`**，按 **`show`** 调用 **`Show()`** 或 **`Hide()`**。
2. 若池为空：**`Instantiate(sourceView.gameObject)`**，再 **`CreateUiControllerWithGameObject`**：新建名为 **`…Controller`** 的根节点、挂上 **`GetControllerType()`** 对应的 **`UiControllerBase`**、**`SetView`**，然后 **`Init()`**、**`Open()`**；最后同样 **`SetParent(parent)`** 与 **`Show`/`Hide`**。

**`OpenUiController<T>(parent, show)`**（Pre-load 路径）通过 **`PreLoadUiData`** 解析 Prefab，逻辑同上。

控制器的打开查询、回收和复用按具体 Controller 类型 ID 登记。多个 Controller 使用同一种 View 类型时各自保有独立类型 ID。

**保障**：新建路径上 **`Init` 必定先于首次 `Open`**；从池取出时**只走 `Open`**，与基类注释一致：**`Init` 每实例一次**，**`Close` 后进池**，下次只有 **`Open`**。

## 3. Init / Open / Show：底层顺序与「谁保证」

**`UiControllerBase<TView>.Init()`**（仅 **`m_Inited == false`** 时执行）：

- 分配三份 **`ListenableItemListener`** 列表（Init / Open / Show 桶）。
- **`InitListeners()`**（业务可重写，在 **`OnUiInit` 之前**）。
- **`m_View.InitBbxUiItem()`**，再按 View 登记的 **`IUiInit`** 子项依次 **`OnUiInit(this)`**。
- **`OnUiInit()`**，再对 **Init 桶**里已创建的 listener **`AddListener()`**（若 **`RebindTarget`** 已绑定目标，此处开始订阅 Model）。
- 置 **`m_Inited = true`**。

`Update`只在初始化完成、尚未销毁且View有效时分派`OnUiUpdate`，业务回调返回后再次检查销毁状态，避免继续遍历已销毁视图的UI更新项。隐藏但已打开Controller仍沿用既有更新语义。

加载页采用通知式进度：`GameEngineFacade.SetTotalLoadingWeight/SetLoadingWeight/CompleteLoading`在进度变化时更新`ListenableVariable<float>`；`UiLoadingControllerBase.InitListeners`通过`ModelWrapper`绑定Show生命周期的Dirty通知，`OnUiShow`只推送当前快照，没有加载进度的`OnUiUpdate`或`OnLoadingUpdate`。派生页重写`InitListeners`或`OnUiShow`时调用base，以保留进度监听与初值；`OnLoading`只处理进度表现。

`GameEngineBase.SetLoadingUi<T>`登记页面工厂，每轮加载重置权重后通过原`UiApi`打开/复用并显示，完成通知后Close回池。地图查询、标题与预览准备归入每次Open，静态引用和按钮注册归入Init，页面资源归入Close/Destroy释放。公开`GetLoadingUi<T>`支持加载前的失败页获取/打开；`UiControllerBase.IsOpened()`可通过非泛型基类查询，避免调用方重复维护打开状态。

**`Open()`**（仅 **`m_Opened == false`**）：View 上 **`IUiOpen`** → **`OnUiOpen()`** → **Open 桶** **`AddListener()`** → **`m_Opened = true`** → **`UiControllerManager.OnUiOpen`**（登记到当前 **UiCollection** 的「活跃」列表，供 **`GetUiController<T>()`** 等）。

**`Show()`**（仅 **`m_Shown == false`**）：**`IUiShow`** → **`m_View.gameObject.SetActive(true)`** → **`m_Shown = true`** → **`OnUiShow()`** → 若仍显示则 **Show 桶** **`AddListener()`**。业务可在OnUiShow中拒绝显示；Hide能立即结束本次Show周期。

**`Hide()`**：先对 **Show 桶** **`TryRemoveListener()`**，再 **`SetActive(false)`**、**`OnUiHide`**、**`IUiHide`**。

临时置顶使用通用 `UiLayerLease.Acquire(target, parent, priority)`：省略 parent 时提升原父节点内的排列，指定 parent 时迁入临时层，保留本地坐标。优先级较高者胜出，同级按请求先后；同一目标可有多个请求，Dispose 后恢复剩余最高请求，最后一个结束时恢复基础父节点与排列。基础兄弟顺序由共享父节点记录维护，多个对象以不同顺序释放仍能恢复相对顺序；正常深度排序通过 `SetBaseSiblingIndex` 更新恢复位置。Entry、父节点记录及临时列表沿已有对象池复用；公开句柄不回池，避免旧句柄误释放后续请求。

请求仅在 Acquire、SetPriority、Dispose 及同父页面 Show 时协调层级，不使用 Update。Show 完成监听绑定后会协调已有请求，使挂起的强制页保持在新显示的普通页面上方。调用方在 Hide 释放并清空句柄，Close/Destroy 作清理兜底；该工具不创建静态 UI 节点、不改变 Canvas 排序层，也不处理跨坐标系的世界位置转换。

**`Close()`**：对 **Show 桶** 再卸监听 → **`Hide()`** → **`OnUiClose`**、**`IUiClose`** → **`UiControllerManager.CollectUiController`**（从活跃列表移除、放入池列表、**`UiGameEngineScene.PoolUiController`** 把节点挪到 Pooled 组、**`SetActive(false)`**）→ **`m_Opened = false`**。

Editor非运行态的独立UI预览若没有UiGameEngineScene，Close仍登记到控制器池并关闭节点，保留预览父级，不调用场景Pooled组迁移。Play Mode回收路径保持不变。

**`OnDestroy`**：先从管理器活跃及池列表移除自身，避免预览根节点或场景销毁后复用失效引用；**Init/Open/Show三桶**均先卸监听 → 若仍视为Shown/Opened则补 **`OnUiHide`/`OnUiClose`** → **`OnUiDestroy`**、**`IUiDestroy`** → 三份listener列表 **`ReleaseInfo`**并回池。解除从未注册过的消息监听保持幂等，避免打开后尚未Show就关闭/销毁时报错。

公开`Destroy()`在Editor非运行态先显式执行清理，再DestroyImmediate；非ExecuteAlways组件在编辑态不保证收到Unity的OnDestroy。清理入口以m_Destroying保证幂等，避免Unity再次回调导致重复回收。静态加载进度等长寿命通知源因此不会残留已销毁UI的回调。

三份列表通过 `CollectToPool()` 清空后交给 `SimplePool<List<ListenableItemListener>>`。`BbxCrossVar.SimplePoolLimit` 限制每种类型保留的空闲对象数量（默认 100），不限制同时使用的对象数量；达到上限后不再缓存本次归还对象，也不输出警告。批量销毁 UI 时出现超过缓存上限的归还属于正常行为。Editor 中向池内重复归还同一个对象仍会报错并拒绝入池。

**保障**：阶段顺序由 **`sealed`** 的 **`Init`/`Open`/`Show`/`Hide`/`Close`/`OnDestroy`** 固定；**`Close`/`Destroy`** 会按注释约定**级联**（例如先 **`Hide`**）。**`Update`** 挂在 **Controller** 的 GameObject 上，**View 子节点 `SetActive(false)`** 不会停掉父节点上的 **`OnUiUpdate`**。

## 4. Model 监听与生命周期对齐

悬停区域判断使用公开 `UiApi.PointerScreenPosition`。它读取当前 EventSystem 的 BaseInputModule.input.mousePosition，与 Unity UI 事件采用同一指针源；没有当前模块或 input 时回退 Input.mousePosition。业务不另设输入覆盖，不从框架内部管理器读取鼠标。原有直接 Input 调用行为不变。

**`ModelWrapper.Create*`** 创建的 **`ListenableItemListener`** 按 **`EControllerLifeCycle`** 存入 **Init / Open / Show** 三个桶；在对应阶段末尾 **`AddListener()`**，在 **`Hide`/`Close`/`OnDestroy`** 等路径上 **`TryRemoveListener()`** 或 **`ReleaseInfo()`**，避免 Close 后仍订阅 ECS 数据。

**`RebindTarget`**：先 **`TryRemoveListener`**，换 **`ListenTarget`**，再 **`AddListener()`**；若重绑时当前已处于 **Show/Open**，由 **`AddListenerIfConditionMeets`** 等逻辑在业务 **`Rebind`** 后按需挂上（与 **`m_Inited`/`m_Opened`/`m_Shown`** 对齐）。

## 5. Stage 卸载与 UI

**`UnloadStage()`** 在 **Data、Tick、Listener** 之后调用 **`OnUnloadStageUiScene()`**，即 **`DestroyUiByAsset`**：对每条导出数据 **`CreatedController.Close()`**，走完整 **Close → 进池** 链（若之后销毁 GameObject 再走 **`OnDestroy`**）。

**Hud** 同样走 **`UiApi.OpenHudController<T>()` → 内部 `OpenUiController` 挂到 Hud 根**；**`entity.BindHud<T>()`** 在 **`Bind(entity)`** 前后与 **`Show`** 的组合见 [hud.md](../new-class-examples/hud.md)，**`Init`/`Open` 与池**仍符合上文。

**小结**：页面 UI 的**自动创建与默认显示**由 **Stage 加载 + `CreateUiByAsset` + `OpenUiController` + 可选 `Show`** 串联；**生命周期与监听卸载**由 **`UiControllerBase` 的 sealed 流程 + `UiControllerManager` 池 + `ListenableItemListener` 分桶**共同保证。
