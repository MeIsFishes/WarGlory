# 主菜单与语言选择

## 1. 核心数据来源

### 1.1 Component

CrownMenuController 读取 CrownFrontEndComponent 的页面请求与 StageGroupReady，数据就绪后启用操作入口。语言偏好由 CrownLocalization 写入本机 PlayerPrefs。

### 1.2 Csv和ScriptableObject配置项

Assets/Resources/Crown/Localization/LocLanguageList.csv 登记 zh_CN 和 en_US；Loc_zh_CN.csv、Loc_en_US.csv 按相同 key 提供译文。既有 LocApi 与 ResourceApi 加载当前语言；InitializeFrontEnd 在基础阶段加载后恢复语言偏好。默认使用简体中文。

兵种、攻击、阵营、大本营、角色和科技表中的展示列保存 key，配置类保留对应 Key 字段，显示属性在查询时解析，避免配置加载时固定语言。地图名称、建筑名称和目标文字保存 key，在界面边界解析；ID、枚举、Task key 和事件内部标识不随语言改变。

## 2. UI界面

### 2.1 关联界面Controller列表

CrownMenuView 保存菜单按钮、Language 按钮引用；CrownMenuController 处理点击。CrownMenuUiBuilder 维护主菜单 prefab，封面保留桌面原画，语言按钮锚定右上角。CrownUiEditor.Save 将 UiCrownSurface 绑定到标准按钮，处理渐变、键盘焦点、悬停、按压及禁用反馈。紧凑文字框支持自动字号适配。底部遭遇战提示与Status引用已移除，保留按钮列位置，语言按钮保持右侧与上侧安全边距。

CrownCanvas.prefab 使用 Expand 缩放模式及居中的 Viewport16x9；AspectRatioFitter 保持16:9，RectMask2D裁切区域外的UI。UiCanvasViewport通过四个不接收射线的RawImage填充16:9区域外边缘，使用无纹理的纯黑颜色；区域内保持透明，尺寸不变时跳过布局写入。UiCanvasViewport提供可选ContentRoot，UiSceneBase创建页面与移动分组、GameEngineBase创建加载页、UiApi创建HUD均使用该内容根；未配置该组件的Canvas沿用原有根节点。HUD位置通过世界坐标投影到屏幕，再转换到内容区本地坐标，避免使用AspectRatioFitter的sizeDelta作为实际宽高。CrownUiSceneAssets.BuildCanvasViewport更新Canvas和UI编辑场景分组，并通过UiSceneExporter重新导出，保留现有页面坐标与分组。

`HighLevelWarGameEngine.OnAwake` 通过 `UiApi.SetCursorConfinement(true)` 为常驻 HUD Canvas 的 `UiCanvasViewport` 启用鼠标约束。组件使用实际 `ContentRoot` 屏幕边界，不包含黑边，所有 Stage 共用同一约束持有者。Windows 运行版本按窗口客户区转换桌面坐标，Windows Editor 使用宿主视图 screenPosition 加窗口 rootVisualElement.worldBound 的实际绘制位置，再叠加 viewInWindow 和 targetInView 定位渲染画面；GetEditorDisplayRects 将可见区域裁剪到窗口根元素内界，排除工具栏与停靠边框。窗口实际绘制范围作为偏移来源，避免 viewInParent 内额外停靠补偿使上下约束错位。显示范围按 pixelsPerPoint 转换为桌面像素，兼顾缩放与可见区裁切；约束随窗口尺寸更新，Game View 更换宿主后重绑缓存委托。投影后的内容边界先四舍五入对齐桌面像素，再裁切到可见区域内部，避免画布缩放与浮点误差让底边提前少一行像素；可见区域本身仍使用向内取整，防止约束越出窗口。Editor 使用缓存的 GameView 类型及属性元数据读取显示范围，当前 Unity 版本已核验这些属性存在。按 `[` 释放后仅在内容区内左键点击恢复；失焦、暂停、停止、组件禁用及退出时释放。其他平台当前没有启用桌面鼠标约束。UiCanvasViewport.CursorEdgeDirection 与 UiApi.CursorEdgeDirection 提供基于实际系统约束矩形的最外沿方向查询；直接使用系统热点坐标，在右/下边界按排他端点之前的最后像素判断，不再二次换算 Unity Input.mousePosition。组件不按鼠标图片尺寸缩小区域，热点可以到达有效画面的最后一行像素。鼠标约束不改变 UI 编辑场景或页面导出内容。

全局鼠标由 CrownCursor 统一切换。CrownBaseStage 的 InitializeFrontEnd 在资源索引就绪后加载专用纹理，卸载时释放引用；资源通过 ResourceApi.LoadSprite 的既有纹理兼容路径读取。五张 PNG 使用 Cursor 导入设置、可读 RGBA32、透明背景、无 mipmap、无压缩；直接复用资源纹理，不在运行时重复生成或销毁共享资产。HighLevelWarGameEngine.LateUpdate 仅在状态变化时调用 Cursor.SetCursor。默认热点位于指针尖端，四方向热点按 PNG 实际非透明轮廓最外端定位，包含圆角描边，不使用线条中心折点；热点使用纹理左上角坐标，可见尖端与有效画面的对应最外沿同像素对齐。只有地图边缘自动平移通过 CrownCursor.ReportEdgePan 报告实际位移，反向换算为视野移动方向；右键/中键拖拽与键盘平移不报告鼠标方向，保持默认指针；后一次报告直接覆盖当前方向，不累加成斜向图标；同次报告中先处理水平、再处理垂直，因此同时触发时垂直覆盖水平；无位移的帧恢复默认，地图钳制后不移动也不显示滚动箭头。Editor 通过 UiApi.IsCursorConfinementActive 读取实际约束状态，在释放、失焦、暂停和停止时恢复系统鼠标；回到游戏后重新应用游戏指针。资源索引已通过原 ResourcesDictionaryBuilder 重新导出。

静态文本通过 prefab 上的 UiLocText.LocKey 查询；CrownUiControllerBase 显示时刷新已缓存的静态本地化组件，动态提示使用 LocApi.GetLocText(key, args)。切换语言后菜单立即刷新静态文案并重新启用就绪入口。加载界面显示时立即刷新静态按钮，并在语言变化或译文尚未就绪时继续刷新；失败标题和说明也随语言更新。

业务与 UI 文案直接向 LocApi 传入完整 LocKey；枚举、筛选编号和等级使用完整键的 switch 或静态数组映射。Editor 的 UI Builder 和地图数据生成入口同样显式提供完整键，控件名称、配置标识与本地化键分别保存，不再由模块前缀和后缀拼接。格式参数仍通过 GetLocText(key, args) 传递。

### 2.2 每个Controller监听的Component变量

菜单当前不创建变量监听；更新阶段在基础数据就绪后启用按钮并处理页面请求。语言仅由开始页按钮切换，不引入额外跨页事件订阅。

### 2.3 不同Controller之间的跳转关系

遭遇战和设置打开对应页面；地图编辑器通过现有StageGroup入口进入。右上角语言按钮在已登记的两种语言间切换，立即保存偏好；后续页面显示和菜单重入均使用当前语言。退出按钮关闭应用。

## 3. 所属GameStage

主菜单属于 CrownMenuStage，依赖 CrownBaseStage。编辑源为 Assets/Scenes/UI/CrownMenuUI.unity，导出资源为 Crown/UI/CrownMenuUI。页面分组与整体导出位置未改变，控件修改保存在其连接的 CrownMenu.prefab 中。







