# 回合开始横幅

## 1. 核心数据来源

### 1.1 Component

`CrownBattleComponent.State.Armies[].Info.Identity` 保存进入战斗时生成的 `CrownPlayerIdentity`，包含玩家槽位、名称、头像资源键、队伍与独立玩家色。关闭槽没有身份。`CrownSetupRules.CreateIdentity` 从个人设置或 AI 角色配置生成快照，配置改变不会修改已进入战斗的身份。

`AnnouncedTurnPlayer/AnnouncedOwnTurn` 记录已展示的回合，`TurnBannerPending` 比较当前玩家与己方回合，覆盖首回合与再次轮到同一玩家。终局不等待横幅。播放期间使用现有 `UiBlockers` 暂缓指令，并用 `TurnBannerUiBlockers` 标记其中属于横幅的份额；`MapNavigationBlocked` 只在存在其他界面阻挡时限制地图镜头。两份计数成对释放，战斗Component回收时复位；pending从横幅等待到结束期间冻结现有演出队列时钟、起播与表现投影，横幅完成后才恢复队列。

### 1.2 Csv和ScriptableObject配置项

AI 名称、头像读取 `CrownAiRoleData.DisplayName/PortraitKey`（显示信息来自角色索引 CSV），个人来源为 `CrownPreferenceData.PlayerName/PlayerPortraitKey`，当前没有设置控件。未设置名称使用 `CROWN_TURN_PLAYER` 本地化玩家槽位名称，缺失或无效头像保留空资源键，UI 用纯黑填充头像区域。AI 头像缺失不影响角色资格，不使用个人头像代替。显示资源使用 `ResourceApi.LoadSprite`。没有新增 CSV 或加载组。

## 2. UI界面

### 2.1 关联界面Controller列表

`CrownTurnBannerController` 与 `CrownTurnBannerView` 唯一配对，静态层级由 `CrownTurnBannerUiBuilder.Build()` 维护，资源为 `Crown/UI/CrownTurnBanner`。横幅和 Identity 保持固定位置，不配置位置 Tween。单个既有 `UiTweenAlpha` 经 `UiTweenGroup` 驱动 Banner 上的 CanvasGroup，曲线依次完成渐显、全显停留和渐隐；Prefab 的 Fade 配置为 1 秒，依次用 0.2 秒渐显、0.6 秒全显停留和 0.2 秒渐隐。扫光在横幅的 0.10 秒开始，0.75 秒结束。Controller 仅启动、停止与确认完成，不另写淡入淡出计时器。

`Brush` 与 `PlayerColor` 两个 Image 共用透明中性笔刷 Sprite，分别显示深蓝主体和略大一圈的低饱和玩家色边缘。绘制顺序为深蓝主体、带遮罩的 Identity、前景玩家色边缘；边缘覆盖头像的上下笔触，中心透明，不遮住头像主体或文字。隐形原生 UI Mask 使用相同笔刷 Sprite，Identity 位于其下；无框头像的矩形略高于横幅，超出部分由实际干刷轮廓裁切，产生不规则残缺边缘。名称与头像留出间距，按纯文本单行展示，超长自动缩小并省略；不显示“回合开始”。缺省头像保持纯黑。

Controller 初始化时分别实例化背景、前景边缘、头像与名称四份材质，整页复用期间保留，销毁时释放；不会在每帧或每次播放重建材质。图片与文字 Shader 共用 `Crown_TurnSweep.cginc` 的 Identity 坐标、噪声阈值和柔边斜向光带。`_NoiseTex` 引用 `Crown_UI_TurnBannerNoise.png`，按线性灰度数据采样并重复；CanvasGroup 的继承 Alpha 同时参与普通透明度和噪声软阈值，因此整个横幅在一致坐标中渐显渐隐，停留时完整显示原色。

正式Canvas使用ScreenSpaceOverlay，Unity将UI顶点批到根Canvas局部空间。Controller沿用地图的坐标约定，将根Canvas的localToWorldMatrix乘入Identity与头像Mask的worldToLocal矩阵，再写入实际渲染材质；WorldSpace与ScreenSpaceCamera使用原世界坐标。Canvas引用在挂入页面后取得，解绑时清空，避免池化重挂后沿用旧Canvas。

`UpdateHighlight()` 从渐显中段开始单次推进 `_SweepPosition`，持续覆盖更多停留阶段，结束于渐隐之前；起止位置读取头像左缘和名称右缘，头像与名称沿同一坐标依次扫过，背景材质的扫光强度为零。头像保留纹理 Alpha 和原生 UI stencil，并启用额外的实内轮廓裁切。Builder将笔刷原纹理、实际Sprite UV和裁切安全边距写入头像材质；Controller按当前Mask矩形更新世界到遮罩的矩阵及边界，同时写入原材质和stencil渲染副本。Shader采样中心与四个邻点，取最小Alpha后用软阈值限制到可靠内轮廓，排除很淡的笔触和孤立碎边，避免二值stencil放行不透明头像。头像中心保持原色，缺省黑头像不提亮；文字沿用项目自带 TMP Mobile SDF 逻辑，只提亮字形内部并保留深色轮廓、stencil 与软裁剪。TMP 多图集和回退子网格的实际渲染材质同步更新，子网格列表随页面复用。隐藏、关闭和中断沿原 Finish/Unbind 停止 Fade 并复位 Alpha，释放原有阻挡。

Builder 通过 Unity 导入器将 `Crown_UI_TurnBannerBrush.png` 的非透明包围盒设为单个 FullRect 子 Sprite，保留原 PNG Alpha 与安全留边；维护 `CrownTurnBrushFade.mat`、`CrownTurnBorderFade.mat`、`CrownTurnPortraitSweep.mat` 和 `CrownTurnNameSweep.mat`。边缘材质通过 `_BorderInnerScale` 和 Sprite 实际 UV 中心挖空主体轮廓，软阈值排除主体内部纹理的微小 Alpha 波动；Builder 将边缘放到 Identity 后绘制。遮罩独立于噪声材质使用原生 UI stencil，避免材质副本对裁切写入/清除造成不一致。`CrownTurnBannerVerification.Run()` 在 Edit Mode 隔离渲染正式 Prefab，检查时间轴端点与停留、渐显强度、灰度对照、真实遮罩裁切、扫光、不同分辨率、长名字及缺省头像，并以高对比头像和独立的笔刷Alpha回读检查渐显、停留、渐隐时的外露像素；预览不是游戏内截图。CrownTurnBannerRuntimeVerification另从正式CrownCanvas和UiApi创建Controller，直接调用生产材质更新入口，按Overlay批处理坐标提交实际头像网格；包含旧矩阵零可见像素对照、渐变可见性、UGUI射线过滤、导航阻挡来源及真实完成回调的清理检查。Edit Mode不伪造原生Graphic深度，完整EventSystem鼠标分发仍需游戏内验证。

### 2.2 每个Controller监听的Component变量

`CrownTurnBannerController` 在 `InitListeners()` 创建 Show 生命周期的 `Changed` Dirty 与 Invalid 监听，绑定当前战斗。战斗Component回收时先发送Changed失效通知，再释放地形与状态，确保横幅中断收尾发布最后一次界面变化时依赖仍有效。UI 显示期间检查 loading 完成和其他模态关闭；战局为Ready或Presenting时均可先开始横幅，不等待队列播完。每回合只确认一次；完成、隐藏、关闭、组件失效或终局均停止动画并释放自身阻塞。隐藏会取消尚在等待的本次横幅。

### 2.3 不同Controller之间的跳转关系

页面在 Battle UI 内默认显示，内部 Content 空闲时隐藏，不需要确认或点击继续。`CrownBoardController` 在pending或播放期间继续限制战斗指令，但允许地图中键拖拽、右键按住平移、滚轮/按钮缩放、屏幕边缘移动以及键盘平移与聚焦；横幅Prefab没有全屏射线挡板，全部Graphic均不接收射线。其他模态窗口和输入框保留原阻挡；队列事件播放期间可继续拖拽、平移和缩放，事件聚焦仍保留原拉回行为。`CrownBattleSystem/CrownAiSystem` 等待横幅完成再推进指令；正式规则结算仍由原战斗入口执行。回合开始先完整播放横幅，随后由CrownActionScheduling.CanPresent和CrownPresentation.Tick恢复原有队列，占领、升本等事件按既有顺序接续播放；TickCommands与TickPresentation在pending期间同样暂停，背景持续施法时钟不提前推进。

## 3. 所属GameStage

属于 `CrownBattleStage`，放入现有 `CrownUiGroup.Modal`。编辑源为 `Assets/Scenes/UI/CrownBattleUI.unity`，通过 `UiSceneExporter` 导出至 `Crown/UI/CrownBattleUI`。`PrepareBattleRendering` 核对横幅 Controller 已创建；卸载沿原 UiScene 和 ECS 生命周期清理。
