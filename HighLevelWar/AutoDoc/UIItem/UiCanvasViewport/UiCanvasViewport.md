# UiCanvasViewport

## 1. 组件用途
挂在Canvas根节点，为页面和HUD指定内容区，并用四条平铺图片填充固定16:9内容区外侧。可在 Windows 上将鼠标限制在内容区内。

## 2. 基本使用流程
在Editor配置ContentRoot，内容根添加FitInParent模式、16:9比例的AspectRatioFitter和RectMask2D。将四个RawImage放在Canvas根下，排在内容根之前，关闭raycastTarget，配置可重复纹理。填写BorderImages和TextureRepeatSize；组件启用后随Canvas尺寸变化更新边缘。

鼠标约束默认关闭。需要约束时，仅对一个常驻画布调用 `SetCursorConfinement(true)`；游戏已通过 `UiApi.SetCursorConfinement(true)` 选用常驻 HUD 画布。关闭约束或禁用组件会释放鼠标，重新启用组件后需再次调用 API。失焦或退出时释放；Editor 暂停时也会释放。Editor 按 `[` 临时释放，之后左键点击内容区恢复。约束仅在 Play Mode 工作。当前支持 Windows Player 与 Windows Editor；其他平台不施加桌面约束。

Editor 中以实际可见的 Game View 画面约束鼠标。调整停靠窗口大小、显示缩放或渲染分辨率后，内容区与 Game View 可见区域取交集；工具栏、停靠标签和窗口底部边框不属于可进入范围。鼠标热点仍可到达有效画面的最后一行像素。

## 3. 配置项

### ContentRoot
- 描述：页面与HUD使用的RectTransform内容根。
- 默认行为：为空时框架使用原Canvas根，边缘不刷新。
- 配置值说明：填写Canvas下的内容区引用；通过字段访问。

### BorderImages
- 描述：左右下上四个边缘RawImage引用。
- 默认行为：为空或数量不为四时不刷新填充。
- 配置值说明：按左、右、下、上顺序配置四个RawImage；空条目跳过。由Editor设置纹理、颜色及raycastTarget；字段可读取引用。

### TextureRepeatSize
- 描述：纹理平铺周期，单位为Canvas参考坐标。
- 默认行为：627，与当前战场条纹密度一致。
- 配置值说明：填写正数；小于1时按1处理。尺寸变化后按该字段计算纹理坐标。

### IsCursorConfinementActive

- 描述：只读属性，表示当前组件是否实际持有鼠标区域约束。
- 默认行为：未启用或已经释放时为 false。
- 配置值说明：`true` 表示约束生效；`false` 表示未生效或已释放。仅在运行时读取，不能在 Inspector 配置。游戏可通过 `UiApi.IsCursorConfinementActive` 读取常驻 HUD 画布的同一状态。

### CursorEdgeDirection

- 描述：只读属性，返回鼠标热点是否位于当前实际约束区域的最外沿，供外部导航等调用方使用。
- 默认行为：未生效、已释放、失焦、不在最外沿或平台不支持时返回 Vector2.zero。
- 配置值说明：左、右、上、下分别返回对应屏幕方向的单位向量；角落返回归一化的双轴向量。仅运行时读取，不能在 Inspector 配置；可通过 UiApi.CursorEdgeDirection 读取常驻 HUD 画布的同一状态。范围包含整个有效显示区，不因内部 HUD 分区或鼠标图片尺寸缩小。

## 4. 常用 API
- GetContentRoot(GameObject canvasRoot)：返回配置的内容根；未配置时返回Canvas根RectTransform。
- SetCursorConfinement(bool enabled)：`true` 启用内容区鼠标约束，`false` 关闭并立即释放；只为一个常驻画布启用。
- RefreshBorders()：在Canvas尺寸变化时重新布局填充条；尺寸未变化时跳过。

## 5. 使用示例
CrownCanvas.prefab由CrownUiSceneAssets.BuildCanvasViewport维护：使用Viewport16x9作为内容根，四条RawImage使用无纹理的纯黑填充。16:9时边缘隐藏，宽屏显示左右填充，窄屏显示上下填充。游戏启动时通过 UiApi.SetCursorConfinement(true) 启用常驻 HUD 画布的鼠标约束。



