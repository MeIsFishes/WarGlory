# CrownBattleSpriteViewport

## 1. 组件用途

挂在 CrownBoard View 根，将固定世界中的 Sprite 和附属 UI 合成到地图视口。Pan、Zoom 控制正交相机；普通状态在普通主体之上，前景主体覆盖普通状态，前景状态和据点标记在前景主体之上。

棋盘相机只绘制战场图层。选中单位侧栏的属性徽章使用独立的 `HudIconLayer`，由侧栏在布局变化时取图。

## 2. 基本使用流程

1. CrownBoardUiBuilder 配置两个世界 Canvas、相机、合成面板及引用，并执行 UI 预初始化。
2. 由 UiApi 打开页面；Open 分离两个世界根，Show 激活世界并订阅渲染前通知。
3. Controller 修改 Pan、Zoom，使用坐标 API 处理输入和取景；前景参与者或据点标记改变时通知组件。
4. Hide 撤销通知并停相机和世界显示；Close 释放纹理并恢复根的归属，Destroy 清理仍分离的根。导航不要直接移动世界根。

## 3. 配置项

### Camera

- 描述：普通世界相机。
- 默认行为：Prefab 中关闭，Show 时启用。
- 配置值说明：填写剔除层为 CrownBattleSprites 的专用正交相机，必须非空。

### ForegroundCamera

- 描述：前景世界相机。
- 默认行为：前景单位和战斗演出逐帧绘制。只显示据点标记时，在标记、视角或目标尺寸变化后重新绘制。
- 配置值说明：填写剔除层为 CrownBattleForeground 的独立正交相机，必须非空。

### Surface

- 描述：普通世界的 UI 合成面板。
- 默认行为：填满当前 Viewport。
- 配置值说明：填写使用 Crown_SpriteComposite 材质且不接收射线的 RawImage；必须非空，纹理由组件管理。

### ForegroundSurface

- 描述：前景世界的 UI 合成面板。
- 默认行为：与 Surface 同级并位于其后，按显示请求启停。
- 配置值说明：填写使用同一合成材质且不接收射线的 RawImage；必须非空，纹理由组件管理。

### Viewport

- 描述：当前 UI 显示区域。
- 默认行为：CrownBoardView.MapViewport。
- 配置值说明：填写所属 UI Canvas 中的矩形，必须非空；结算借用通过 UseViewport 切换。

### Board

- 描述：普通世界的固定根。
- 默认行为：CrownBoardView.Board；打开后保持世界原点、单位缩放和无旋转。
- 配置值说明：填写含 WorldCanvas 的地图根，必须非空；由组件管理父节点，只通过 Pan、Zoom 导航。

### ForegroundWorld

- 描述：前景状态和据点标记的固定根。
- 默认行为：与 Board 使用同一世界坐标。
- 配置值说明：填写含 ForegroundCanvas 的矩形根，必须非空；不受屏幕 UI 布局驱动。

### WorldCanvas

- 描述：普通状态及格子提示的世界 Canvas。
- 默认行为：Builder 设置 WorldSpace 并绑定 Camera。
- 配置值说明：填写 Board 上的 Canvas，必须非空；使用 CrownWorldCanvas 提供默认材质。

### ForegroundCanvas

- 描述：前景状态及据点标记的世界 Canvas。
- 默认行为：Builder 设置 WorldSpace 并绑定 ForegroundCamera。
- 配置值说明：填写 ForegroundWorld 上的 Canvas，必须非空；使用相同默认材质。

### Pan

- 描述：地图原点相对视口中心的偏移，单位为视口逻辑像素。
- 默认行为：初始为零，Controller 设置取景位置。
- 配置值说明：可读写 Vector2；零表示居中，正值表示画面向对应方向移动，只改变相机。

### Zoom

- 描述：地图单位映射到视口逻辑像素的倍率。
- 默认行为：组件提供初始倍率，Controller 按共用缩放配置限制操作范围。
- 配置值说明：可读写正数；非正数钳为最小正值，只改变相机投影。

### Layer / ForegroundLayer

- 描述：普通和前景世界绘制层编号。
- 默认行为：分别为 31 和 30。
- 配置值说明：只读常量，对应 CrownBattleSprites、CrownBattleForeground；Show 从主相机排除，Hide 恢复原位。

## 4. 常用 API

| API | 用途 |
| --- | --- |
| `MapToViewport(point)` / `ViewportToMap(point)` | 逻辑地图与视口局部坐标互转。 |
| `WorldToUi(point)` | 将世界绘制边界投影为 UI 世界位置。 |
| `MapToScreen(point)` | 逻辑地图位置转屏幕坐标。 |
| `ScreenToMap(screen, eventCamera, out point)` | 屏幕输入转逻辑地图；按当前 UI 提供事件相机，Overlay 传 null。返回能否与视口平面相交；地图边界由调用方判断。 |
| `SetForegroundVisible(bool)` | true 请求逐帧绘制前景单位或演出，false 结束该请求，并在仍有标记时绘制一次移除单位后的画面。 |
| `SetSettlementOverlayVisible(bool)` | true 请求显示据点标记，false 撤销该请求。只有据点标记时可以持续显示上一次的画面。 |
| `InvalidateForeground()` | 据点标记的位置、图像、颜色、文字或显隐发生变化后调用，使该视口重新绘制前景。平移、缩放及纹理重建由视口自行处理。 |
| `UseViewport(viewport)` | 迁移两张合成面板到指定非空视口，地图内容保持固定。 |
| `Synchronize(force)` | true 强制同步视口投影和目标尺寸；false 仅响应视口几何或屏幕变化。隐藏时不分配纹理。 |

## 5. 使用示例

```csharp
spriteViewport.Pan += delta;
spriteViewport.Zoom = CrownMapZoom.Clamp(requestedZoom);
spriteViewport.SetForegroundVisible(unitForeground.Count > 0);
spriteViewport.UseViewport(resultViewport);
// 关闭结算前恢复原视口和保存的 Pan、Zoom。
spriteViewport.UseViewport(view.MapViewport);
```
