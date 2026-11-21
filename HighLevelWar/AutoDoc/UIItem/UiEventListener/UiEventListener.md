# UiEventListener

## 1. 组件用途

`UiEventListener` 用于把 Unity 指针事件统一封装成可注册和移除的回调。

适合用于按钮以外的 UI 指针交互，例如延迟悬停、拖拽、点击区域、指针移动监听。说明卡、范围提示等使用 `Hover`；需要指针刚进入时立即响应的交互使用 `PointerEnter`。

## 2. 基本使用流程

1. 在需要接收射线事件的 UI GameObject 上挂载 `UiEventListener`。
2. 确保该 GameObject 或其图形组件能参与 UI 射线检测。
3. 在 Controller 或其他 UI 组件中调用 `AddCallback` 注册事件。
4. 不再需要监听时调用 `RemoveCallback` 移除事件。

## 3. 配置项

### OnPointerDown

- 描述：指针按下时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### OnPointerUp

- 描述：指针抬起时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### OnPointerEnter

- 描述：指针进入对象时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### OnPointerExit

- 描述：指针离开对象时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### OnHover

- 描述：指针在同一对象上持续停留后触发的回调，每次进入只触发一次。
- 默认行为：等待通用悬停时长后触发；按住鼠标或拖拽期间重新等待，退出或禁用对象时取消。没有订阅者时不启动等待。
- 配置值说明：传入 `UnityAction<PointerEventData>`，或通过 `AddCallback(EUiEvent.Hover, callback)` 注册；传入空值不执行回调。时长统一读取 `UiHoverDelay<T>.DelaySeconds`，当前为0.1秒，不在单个对象上配置。

### OnPointerClick

- 描述：指针点击时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### OnPointerMove

- 描述：指针在对象上移动时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### OnDrag

- 描述：拖拽时触发的回调。
- 默认行为：未赋值时不执行任何回调。
- 配置值说明：传入 `UnityAction<PointerEventData>`。

### ForwardScrollDrag

- 描述：是否将拖动传给父级滚动容器。
- 默认行为：`false`。
- 配置值说明：`true` 时将拖动过程传给父级 `ScrollRect`；`false` 时只分发自身拖动回调。

## 4. 常用 API

- `AddCallback(EUiEvent uiEvent, UnityAction<PointerEventData> callback)`：注册指定事件回调。
- `RemoveCallback(EUiEvent uiEvent, UnityAction<PointerEventData> callback)`：移除指定事件回调。
- `CancelHover()`：取消尚未触发的悬停；再次进入对象后重新等待。

`EUiEvent` 可用值：`PointerDown`、`PointerUp`、`PointerEnter`、`PointerExit`、`PointerClick`、`PointerMove`、`Drag`、`Hover`。除 `Hover` 外均保留即时响应。

地图格子等没有独立 GameObject 的目标可复用 `UiHoverDelay<T>`：每次输入采样调用 `IsReady(target, unscaledTime)`；同一目标达到统一停留时长后返回 `true`，换目标重新等待，退出、拖拽或隐藏时调用 `Reset()`。`IsWaiting` 表示当前仍需推进等待，`IsTarget(target)` 判断目标是否相同；目标未变化时已就绪状态会保留，允许调用方刷新已显示的信息。

## 5. 使用示例

```csharp
m_View.EventListener.AddCallback(EUiEvent.PointerClick, OnClick);
m_View.EventListener.RemoveCallback(EUiEvent.PointerClick, OnClick);
m_View.EventListener.AddCallback(EUiEvent.Hover, ShowDescription);
m_View.EventListener.AddCallback(EUiEvent.PointerExit, CloseDescription);
```
