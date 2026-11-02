# UiPathShape

## 1. 组件用途

挂在Image上，显示48单位棋格中的三层移动路径、圆弧转角和四方向终点箭头。继承BbxUiItem，使用原Image的画布、材质和裁剪，不接收鼠标事件。

也可显示局部坐标任意两点之间的三层连接箭头；端点、颜色和宽度由调用者传入，不包含目标选择或其他玩法规则。

## 2. 基本使用流程

1. 在Prefab Builder中为48×48 RectTransform配置Image，关闭raycastTarget。
2. 添加UiPathShape，绑定Graphic。
3. Controller使用Set提供进入与离开方向、终点状态及颜色。没有路径时禁用所在对象。

## 3. 配置项

### Graphic

- 描述：承载路径的Image。
- 默认行为：未绑定，调用Set前必须绑定。
- 配置值说明：填写同对象的Image，不设置Sprite，颜色与宽度通过Set提供；null不可用于更新。

## 4. 常用 API

- `Set(from, to, end, bodyWidth, border, light, body)`：from/to为朝相邻格的四向单位向量，Vector2.zero表示该方向不连接；end=true使用进入方向反向作为箭尖方向，false显示连续路径（转角圆润）。bodyWidth为正数设计宽度，当前16；三种Color分别是外边、亮边和主体。
- `ModifyMesh`由Unity UI调用，业务方无需调用。
- `SetLink(from,to,bodyWidth,border,light,body)`：from/to为相对于所在Image的设计像素坐标，绘制从from指向to的连接箭头；箭头大小受线长约束，零长度不绘制。之后调用Set会切回原半格网格模式，反向切换同样更新网格；不创建新对象。

## 5. 使用示例

```csharp
view.PathShape.Set(Vector2.left, Vector2.up, false, 16, outline, highlight, fill);
```
