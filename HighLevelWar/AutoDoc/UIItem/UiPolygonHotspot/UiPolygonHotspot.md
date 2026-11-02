# UiPolygonHotspot

## 1. 组件用途

挂在 Image 上，让原画中的不规则区域具有与显示轮廓一致的鼠标命中范围。适用于城市建筑、地图地点等局部提亮交互；不判断访问权限或执行玩法操作。

## 2. 基本使用流程

1. 在 Prefab 的 Image 上添加组件，配置轮廓和原图 UV 区域。
2. Image 使用 Simple 类型；需要点击时同时挂 Button，需要悬停时使用 UiEventListener。
3. 在 Controller 中调整 Image.color，并通过事件调用业务 API；初始 Alpha 为零仍可检测轮廓内鼠标。
4. 修改轮廓后重新构建 Prefab；运行时修改配置时调用 Image.SetVerticesDirty() 刷新。

## 3. 配置项

### Outline

- 描述：相对于当前 RectTransform 的归一化轮廓顶点。
- 默认行为：空数组，不显示也不接收命中。
- 配置值说明：至少三个点，x/y 为 0～1，按顺时针或逆时针排列；支持凹多边形，不支持自交或洞。可在 Controller 中读取或替换数组。

### SpriteUvRect

- 描述：Image Sprite 内要取样的归一化矩形。
- 默认行为：(0,0,1,1)，使用完整 Sprite。
- 配置值说明：矩形坐标和尺寸使用 0～1，匹配原画局部的 UV 范围；未赋 Sprite 时显示 Image 颜色。可在 Controller 中读取或修改。

### OutlineOnly

- 描述：是否只绘制沿 Outline 的描边。
- 默认行为：false。
- 配置值说明：true 只显示轮廓线，不填充内部；false 显示原有填充多边形。描边 Image 应不赋 Sprite，使用 Image.color 控制线色；装饰描边应关闭 Image.raycastTarget。

### OutlineWidth

- 描述：描边宽度，使用当前 UI 局部坐标单位。
- 默认行为：3。
- 配置值说明：大于 0 时指定线宽，0 或负值不绘制描边；OutlineOnly=false 时不使用。运行时修改后调用 Image.SetVerticesDirty()。

## 4. 常用 API

- `ContainsNormalizedPoint(Vector2)`：检查局部归一化坐标是否位于轮廓内。
- `IsRaycastLocationValid(Vector2, Camera)`：UI 射线系统自动调用，按事件相机转换坐标后检测轮廓。
- `ModifyMesh(VertexHelper)` / `ModifyMesh(Mesh)`：UI 网格系统自动调用，调用方通常无需手动执行。

## 5. 使用示例

卡拉斯克两个入口使用对应建筑外轮廓，Image 引用同一城市原画，SpriteUvRect 指向建筑所在区域。Controller 让开放建筑默认 Alpha=0.9，锁定建筑默认透明、悬停 Alpha=0.25。另设同轮廓、无 Sprite 的描边 Image，OutlineOnly=true、OutlineWidth=3，仅开放建筑悬停时设为白色，退出后透明。现有悬浮说明 Controller 继续展示文案。
