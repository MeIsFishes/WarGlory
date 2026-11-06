# UiChoiceButton

## 1. 组件用途

挂载在带文字与可选图标的选择按钮上，由页面 Controller 提供当前值和打开选项的回调。

## 2. 基本使用流程

1. 在页面 Builder 中添加组件并绑定 Button、Icon、Arrow；需要文字时再绑定 Label，纯色块按钮可不创建文字节点。
2. 列表内按钮填写 ClipViewport；普通按钮可留空。
3. Controller 设置 Requested，用 Set 更新当前值，并向页面的 UiChoicePopup 注册按钮。

## 3. 配置项

### Button

- 描述：实际交互按钮。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写同一 UI 内的 Button；空引用不可用于初始化。运行时通过该字段访问。

### Label

- 描述：当前值文字。
- 默认行为：null，省略当前值文字。
- 配置值说明：填写 TextMeshProUGUI 显示当前值；null 时 Set 跳过文字更新，适用于纯图标或色块选择器。

### Icon

- 描述：当前值旗帜或色块。
- 默认行为：未绑定，必须配置。
- 配置值说明：填写 Image；Set 自动选择旗帜保比例或纯色色块。

### Arrow

- 描述：选择按钮右侧的下拉箭头文字。
- 默认行为：null，兼容未配置箭头的按钮。
- 配置值说明：填写对应TextMeshProUGUI；SetSelectable控制其显隐，空引用跳过。

### ClipViewport

- 描述：限制列表裁剪范围内的按钮命中。
- 默认行为：null，不额外限制裁剪。
- 配置值说明：可填所属 ScrollRect 的 viewport；null 仅检查按钮本身矩形。

### PopupHorizontalInset

- 描述：展开框对齐时排除按钮图片左右透明留边的距离。
- 默认行为：0，使用按钮完整矩形。
- 配置值说明：非负布局单位，两侧对称内缩；按按钮缩放换算到弹窗坐标。用于装饰边框带透明边的选择器，不改变按钮点击范围；纯色列表宽度随内缩后的可见范围适配。

### Requested

- 描述：用户请求打开选择器时调用。
- 默认行为：null，无业务动作；组件关闭时清除。
- 配置值说明：赋值 Action<UiChoiceButton>，参数为当前按钮；可设 null 解除绑定。

### Available

- 描述：当前是否可交互，只读。
- 默认行为：由 Button 状态决定。
- 配置值说明：true 表示按钮存在、可交互且层级激活；false 表示请求和命中均不可用。

## 4. 常用 API

- `Set(label, icon, color, enabled = true, iconSize = null)`：更新文字、图标、颜色和交互状态；icon 为 null 时以颜色显示色块，颜色透明时隐藏。iconSize 可指定正数 Vector2，null 使用原旗帜24×30或色块22×22；人物调用方传36×36，Sprite保持原比例。
- `SetSelectable(selectable)`：true恢复交互、按钮背景和箭头；false保留标签和图标但隐藏背景和箭头，禁用选择请求。标签颜色由调用方按所在背景设置。
- `Request()`：可交互时调用 Requested。
- `Contains(screen, camera)`：检查屏幕点是否位于按钮及可选裁剪范围内；Overlay Canvas 的 camera 使用 null。

## 5. 使用示例

```csharp
view.Faction.Requested = button => OpenFaction(button);
view.Faction.Set("帝国", flagSprite, Color.white);
view.Popup.Register(view.Faction);
```
