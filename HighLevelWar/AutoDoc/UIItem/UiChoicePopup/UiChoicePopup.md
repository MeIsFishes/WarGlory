# UiChoicePopup

## 1. 组件用途

挂载在页面根节点上，统一管理一个可滚动的选择面板。适合阵营、颜色和规则等立即提交的选择器。业务校验及选项内容由 Controller 提供。

## 2. 基本使用流程

1. Builder 配置页面范围、全屏关闭遮罩、弹出面板和滚动列表。
2. Options 使用 CrownChoiceOption 条目并由调用方手动布局。
3. Controller 注册可切换的 UiChoiceButton，调用 Open 提供选项与提交回调。
4. 页面取消键调用 Cancel；重建按钮列表前调用 ClearButtons。

## 3. 配置项

### Overlay

- 描述：弹出层整体根对象。
- 默认行为：未绑定；初始化时设为隐藏。
- 配置值说明：必须填写含 Dismiss 和 Panel 的 GameObject，且不能直接禁用承载此组件的页面根。

### Bounds

- 描述：弹出层定位与边界范围。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写页面 RectTransform，与 Overlay 使用一致画布坐标。

### Panel

- 描述：显示选项的面板。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写 Overlay 下的 RectTransform；位置与尺寸由 Open 设置。

### Dismiss

- 描述：面板背后的全屏关闭按钮。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写全屏 Button；点击仅取消或请求已注册的可交互选择器，不转发给其他控件。

### Scroll

- 描述：选项垂直滚动区域。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写具有 viewport/content 的 ScrollRect；关闭水平滚动。

### Options

- 描述：选项条目列表。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写 Scroll.content 下的 UiList，条目类型为 CrownChoiceOptionController。

### MinimumWidth

- 描述：弹出面板最小设计宽度。
- 默认行为：310。
- 配置值说明：填写正数，普通下拉实际宽度受 Bounds 留白限制；零或负数不作为有效设计配置。全部选项为纯色块时，改用选择按钮宽度，不应用该最小宽度。

### MaximumHeight

- 描述：面板最大设计高度。
- 默认行为：330。
- 配置值说明：填写正数，实际高度同时受选项数量和上下可用空间限制；零或负数不作为有效设计配置。

### IsOpen

- 描述：弹出层是否显示，只读。
- 默认行为：Overlay 未配置或隐藏时 false。
- 配置值说明：true 为 Overlay 激活；false 为未激活。

### UiChoiceOption.Label / Reason

- 描述：选项主文字和附加原因。
- 默认行为：构造函数提供 Label，Reason 默认 null。
- 配置值说明：Label 填名称；Reason 可填禁用原因，null 或空字符串隐藏原因行。

### UiChoiceOption.Icon / Color

- 描述：选项旗帜图片或色块颜色。
- 默认行为：Icon=null，Color=Color.clear。
- 配置值说明：Icon 可填 Sprite 并通常使用白色 Color；无 Icon 时非透明 Color 显示色块，两者皆空/透明则隐藏。

### UiChoiceOption.Enabled

- 描述：该选项是否允许提交。
- 默认行为：true。
- 配置值说明：true 可以聚焦并提交；false 禁用，键盘导航跳过。

### PreviewPanel

- 描述：可选资料窗根RectTransform。
- 默认行为：null，不显示资料窗。
- 配置值说明：填写Overlay内独立静态纸面；需要同时填写下面的文字、头像和滚动引用。

### PreviewBounds

- 描述：资料窗允许显示的范围。
- 默认行为：null使用Bounds。
- 配置值说明：填写页面空余区域RectTransform；其宽度须容纳选项面板、间距和至少380宽资料窗。

### PreviewIcon

- 描述：资料窗头像。
- 默认行为：null，启用资料窗时必填。
- 配置值说明：填写静态Image；内容来自选项Icon，保持原色与原比例。

### PreviewPortraitFrame

- 描述：可选的资料窗头像外框。
- 默认行为：null，保持既有固定头像布局。
- 配置值说明：填写头像的父RectTransform并配置RectMask2D；非空时按资料窗可用高度调整头像和外框大小，上限148，头像保持原比例。

### PreviewTitle

- 描述：资料窗标题。
- 默认行为：null，启用资料窗时必填。
- 配置值说明：填写TextMeshProUGUI，内容来自选项PreviewTitle或Label。

### PreviewBody

- 描述：资料窗正文。
- 默认行为：null，启用资料窗时必填。
- 配置值说明：填写PreviewScroll.content内顶部锚定TextMeshProUGUI，内容来自Description。

### PreviewScroll

- 描述：资料窗正文滚动。
- 默认行为：null，启用资料窗时必填。
- 配置值说明：填写有viewport及content的纵向ScrollRect，长文由内容高度驱动。

### PreviewDelay

- 描述：鼠标停留展示延时，只读属性。
- 默认行为：读取通用悬停时长，与其他提示及地图预览一致。
- 配置值说明：运行时读取 `PreviewDelay`；不在 Inspector 或单个弹窗上设置，停留判断复用 `UiHoverDelay<int>`。

### PreviewGrace

- 描述：离开后关闭宽限。
- 默认行为：0.15秒。
- 配置值说明：非负秒数；允许跨越面板间隙进入资料窗。

### PreviewWidth

- 描述：资料窗参考宽度。
- 默认行为：620。
- 配置值说明：380至620布局单位，受PreviewBounds剩余宽度限制。

### PreviewHeight

- 描述：资料窗参考高度。
- 默认行为：380。
- 配置值说明：正数布局单位，受PreviewBounds高度限制。

### PreviewGap

- 描述：选项面板至资料窗间距。
- 默认行为：12。
- 配置值说明：非负布局单位。

### UiChoiceOption.PreviewTitle / Description

- 描述：外部传入的资料标题和正文。
- 默认行为：null。
- 配置值说明：标题为空时用Label；Description为空时不显示资料窗，支持TMP富文本。

### UiChoiceOption.IconSize

- 描述：选项图标矩形尺寸。
- 默认行为：24×32。
- 配置值说明：正数Vector2；人物可指定36×36，实际按比例限制在40×40内并受选项行裁剪，保留Sprite原比例。

### UiChoiceOption.IsColorOnly

- 描述：选项是否仅包含纯色块，只读。
- 默认行为：Label、Reason、Description 均为空、Icon 为空且 Color 不透明时为 true。
- 配置值说明：true 表示纯色块选项；false 表示文字、图片、原因或资料选项。全部选项均为 true 时使用窄幅色块列表，隐藏文字、选中勾与分隔线；混合列表保持普通布局。

## 4. 常用 API

可选资料窗由Builder预先配置，选项提供PreviewTitle、Description与Icon；Description为空不显示。鼠标在同一选项上达到通用悬停时长后显示，按住鼠标期间重新等待；移入资料窗可滚动，跨出选项和资料窗达到PreviewGrace后关闭。键盘切焦点即时显示当前资料，移动鼠标后恢复鼠标预览模式。预览不触发submit。

- `Register(button)`：注册点击遮罩时允许直接切换的选择器；null 忽略，重复注册无副作用。
- `ClearButtons()`：取消弹窗并清空注册列表。
- `Open(owner, options, selected, submit)`：显示选项；owner 必须可交互，options 为空则不开启。selected 是零基索引；submit 收到被提交索引。弹窗显示期间不要修改选项集合。
- 纯色列表使用与 owner 相同宽度的面板，左右各留一个布局单位，图标尺寸由 IconSize 提供；调用方可传入 owner.Icon 的尺寸，使列表与当前色块一致。切换回文字列表后恢复普通宽度、行距和内容。面板的边框样式由页面 Prefab 配置。
- 纯色列表按图标高度与上下留白计算行距，宽按钮不会把选项行拉成大方格；列表受可用空间限制时仍可滚动，键盘焦点会滚动到当前项。
- 按钮配置 PopupHorizontalInset 时，定位和颜色列表宽度会排除两侧透明留边，使可见边框对齐；默认零不改变其他选择器布局。
- 当前选项 Prefab 使用顶层半透明高亮覆盖整项；鼠标悬停或键盘聚焦时，背景与图标、色块一起变亮。移出且失去焦点后恢复，无需调用方额外订阅悬停事件。
- `Cancel(restoreFocus = true)`：关闭且不提交；默认将键盘焦点还给原按钮，返回此前是否打开。
- `DismissAt(screen)`：按屏幕坐标处理取消或受控切换。
- 弹窗内上/下方向键移动焦点，Tab 向下、Shift+Tab 向上，确认由当前选项按钮提交；页面负责将 Esc 接入 Cancel。

## 5. 使用示例

```csharp
view.Popup.Register(view.Fog);
view.Popup.Open(view.Fog, new[] {
    new UiChoiceOption("关闭"), new UiChoiceOption("开启")
}, fog ? 1 : 0, index => SetFog(index == 1));
```
