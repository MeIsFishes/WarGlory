# UiVillagePips

## 1. 组件用途

在地图上的据点标识区域绘制一组占领点或繁荣点。

## 2. 基本使用流程

1. 在有 RectTransform 的据点条目节点上添加组件，引用子节点的 SpriteRenderer。
2. 给 SpriteRenderer 指定共用方形 Sprite 和据点标识材质，按用途配置方向。
3. 用 RectTransform 决定显示区域。显示状态变化时调用 Set，传入填充数与玩家色。

## 3. 配置项

### Renderer

- 描述为绘制整组点数的 SpriteRenderer。
- 默认行为是随当前节点的矩形尺寸显示。
- 配置值填写持有共用方形 Sprite 和据点标识材质的子节点 SpriteRenderer，使用前必须配置。

### Vertical

- 描述为点数的方向与外形。
- 默认行为是按横排列出圆点。
- 配置值为 false 时显示横排圆点，为 true 时显示竖排六角点。

### rectTransform

- 描述为当前点数组的布局矩形。
- 默认行为是使用组件所在节点的 RectTransform。
- 配置值可通过布局矩形设置位置和大小。

## 4. 常用 API

| API | 用途 |
| --- | --- |
| `Set(filled, tint)` | 更新填充点数和颜色，填充点按显示方向从首个点开始。 |

## 5. 使用示例

```csharp
view.ProsperityPips.Set(prosperity, playerColor);
```
