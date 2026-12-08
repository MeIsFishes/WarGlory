# UiPathShape

## 1. 组件用途

在世界坐标中显示移动路径的直线、圆弧转角和终点箭头，也可绘制任意两点之间带三层颜色的连接箭头。

## 2. 基本使用流程

1. 在预制件的路径节点添加 UiPathShape，引用子节点的 SpriteRenderer。
2. 使用共用方形 Sprite 和支持战场提示形状的 Crown_WorldUi 材质，按战场提示层配置排序。
3. 移动预览调用 Set，技能连线调用 SetLink。清除预览时禁用 SpriteRenderer。

## 3. 配置项

### Renderer

- 描述为绘制整段路径的 SpriteRenderer。
- 默认行为是由预制件设置共享方形 Sprite、材质和排序，初始禁用。
- 配置值填写路径子节点上的 SpriteRenderer，调用前必须绑定。

## 4. 常用 API

| API | 用途 |
| --- | --- |
| `Set(incoming, outgoing, endpoint, bodyWidth, border, light, body)` | 使用相邻格方向绘制连续路径，零向量表示缺少该方向，终点箭头指向进入方向的反向。 |
| `SetLink(start, end, bodyWidth, border, light, body)` | 使用局部坐标绘制从起点指向终点的连线，起点与终点重合时隐藏连线。 |

## 5. 使用示例

```csharp
view.PathShape.Set(Vector2.left, Vector2.up, false, width, outline, highlight, fill);
```
