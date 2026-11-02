# CrownWorldCanvas

## 1. 组件用途

挂在战场世界 Canvas 根，为普通 UI 图形提供保留覆盖透明度的默认材质。用于普通状态和前景状态，随所属 View 管理。

## 2. 基本使用流程

由 CrownBoardUiBuilder 在两个世界 Canvas 根配置组件与默认材质。图形恢复玩家默认颜色时，通过 DefaultFor 取得所在世界的材质。

## 3. 配置项

### DefaultMaterial

- 描述：普通世界 UI 的默认材质。
- 默认行为：Builder 绑定 Crown_WorldUi。
- 配置值说明：填写支持 UGUI 裁剪、模板及覆盖透明度的材质；正式世界 Canvas 必须非空。空值时调用方恢复 Unity 默认材质。

## 4. 常用 API

| API | 用途 |
| --- | --- |
| `DefaultFor(graphic)` | 取得图形所在世界 Canvas 的默认材质；普通页面没有该组件时返回 null。graphic 必须非空。 |

## 5. 使用示例

```csharp
image.material = CrownWorldCanvas.DefaultFor(image);
```
