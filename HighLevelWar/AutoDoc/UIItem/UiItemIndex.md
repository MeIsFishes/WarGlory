# UiItemIndex

## 1. 文档用途

本文档收录 BbxCommon 当前已有的 UI 组件，并按使用定位分为底层组件和业务组件。

底层组件一般不直接作为业务 UI 使用，而是辅助业务组件功能实现；业务组件可以直接挂载、配置和调用，用来完成明确的 UI 表现或交互需求。

## 2. 底层组件

| 组件 | 应用场景 |
|------|----------|
| `BbxUiItem` | BbxCommon 自定义 UI 组件的抽象基类，用于统一组件类型；不直接挂载。 |
| `UiEventListener` | 分发即时指针事件与统一延迟悬停，提供可供地图格子复用的停留判断。 |
| `UiTransformSetter` | 用优先级请求统一管理 UI 的位置、旋转和缩放，通常辅助拖拽、列表和 Tween 避免 Transform 设置冲突。 |

## 3. 业务组件

| 组件 | 应用场景 |
|------|----------|
| `UiList` | 持有 UI Controller 条目，支持隐藏项连续补位、固定槽位、区域自适应和手动定位。 |
| `UiOptional` | 管理一组按钮的单选、多选和选中回调。 |
| `UiDragable` | 让 UI 对象响应指针事件并支持拖拽。 |
| `UiInteractor` | 让可拖拽 UI 与其他 UI 对象产生触碰和交互回调。 |
| `UiLocText` | 根据本地化 key 自动设置 Text 或 TMP_Text 文本。 |
| `CompendiumRichEntry` | 显示标题、可选图片和富文本正文组成的图鉴词条，并处理图片限尺寸、空图折叠、长内容滚动与切换后回顶。 |
| `UiPolygonHotspot` | 用同一多边形轮廓限制 Image 显示与鼠标命中，也可单独绘制轮廓描边，适用于原画建筑高亮入口。 |
| `UiJaggedBackdropMask` | 为地点背景添加半透明遮罩，左右交错犬牙形渐隐，保留中部可读性。 |
| `UiTweenAlpha` | 对 CanvasGroup 或 Graphic 的透明度做 Tween。 |
| `UiTweenColor` | 对 Graphic 的颜色做 Tween。 |
| `UiTweenGroup` | 统一播放、倒放、暂停或停止一组 Tween。 |
| `UiTweenInteractable` | 在 Tween 曲线两端切换 CanvasGroup.interactable。 |
| `UiTweenPos` | 对 UI 对象的 localPosition 做 Tween。 |
| `UiTweenRaycastTarget` | 在 Tween 曲线两端切换射线检测开关。 |
| `UiTweenScale` | 对 UI 对象的 localScale 做 Tween。 |
| `UiChoiceButton` | 显示带旗帜、头像或纯色块的当前选项，文字可选，并向页面请求选择。 |
| `UiChoicePopup` | 提供普通滚动下拉、适配按钮宽度的纯色块列表、键盘选择与使用局内共用悬浮窗的选项资料预览。 |
| `UiScrollbarArrows` | 为横纵滚动条提供两端步进按钮，并根据端点和内容范围更新可用状态。 |
| [CrownSpriteVisual](CrownSpriteVisual/CrownSpriteVisual.md) | 在战场作者矩形上绘制 Sprite、纹理及 RenderTexture 地表，复用动画帧及 UV 配准。 |
| [CrownBattleSpriteViewport](CrownBattleSpriteViewport/CrownBattleSpriteViewport.md) | 以相机导航固定战场及状态 UI，并管理视口、显隐与纹理生命周期。 |
| [CrownWorldCanvas](CrownWorldCanvas/CrownWorldCanvas.md) | 为战场世界 Canvas 中的 UI 图形提供保留覆盖透明度的默认材质。 |
| [UiVillagePips](UiVillagePips/UiVillagePips.md) | 以单个 SpriteRenderer 显示据点占领或繁荣点数。 |

| [UiPathShape](UiPathShape/UiPathShape.md) | 以 SpriteRenderer 绘制棋格路径或任意两点之间的描边箭头。 |
| `UiGearIcon` | 在Image上显示可随尺寸缩放、颜色可配置的简洁八齿菜单图标。 |
| [UiUnitInfoIcon](UiUnitInfoIcon/UiUnitInfoIcon.md) | 在 Image 内绘制可着色的单个人形头肩剪影，适用于单位信息入口。 |
| `UiHelmetIcon` | 在Image上绘制可随尺寸缩放、主体可着色的向右侧向头盔标记，用于英雄入口。 |

| `UiCanvasViewport` | 为Canvas提供固定比例内容根、区域外背景、可选的 Windows 内容区鼠标约束及实际最外沿方向查询。 |
| [UiCombatRollIcon](UiCombatRollIcon/UiCombatRollIcon.md) | 在Image上绘制可着色、可垂直镜像的实心弯箭头，用于攻击预览总判定与攻击悬浮窗的优劣势。 |
| [UiCrownSurface](UiCrownSurface/UiCrownSurface.md) | 为深蓝黄铜按钮和面板提供渐变、细边与交互反馈。 |
| [UiCrownLaurel](UiCrownLaurel/UiCrownLaurel.md) | 在结算标题两侧绘制可着色的桂冠。 |
| [UiPreviewFocus](UiPreviewFocus/UiPreviewFocus.md) | 让键盘聚焦触发条目详情，鼠标点击不会锁住详情。 |
