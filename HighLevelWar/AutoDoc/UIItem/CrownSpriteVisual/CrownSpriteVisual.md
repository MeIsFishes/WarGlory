# CrownSpriteVisual

## 1. 组件用途

在战场 View 的 RectTransform 上显示原生 Sprite。图像由子节点 SpriteRenderer 绘制，位置、尺寸、旋转和镜像继续使用作者的 RectTransform。组件不接收 UI 射线，不绘制 UGUI 网格。

## 2. 基本使用流程

通过战场对应 Builder 创建图像，填写 Renderer、DefaultMaterial 和 DefaultSprite。Controller 设置 sprite 或 texture，再按作者配置设置尺寸和颜色。动画使用 FrameAnimationViewResources.Bind；关闭时解绑渲染器并释放组件自有的纹理四边形。固定状态图标保留预制体图像，重新打开时自动恢复。

## 3. 配置项

### Renderer

- 描述：实际绘制的 SpriteRenderer 子节点。
- 默认行为：未绑定时不绘制。
- 配置值说明：填写当前图像的原生子节点；运行时可读取 Renderer 设置排序，不能复用其他图像的节点。

### DefaultMaterial

- 描述：没有指定专用材质时使用的材质。
- 默认行为：Builder 绑定 Crown_SpriteSurface。
- 配置值说明：填写支持 Sprite 纹理、颜色及 UV 的材质；显示 RenderTexture 时使用 Crown/SpriteSurface，定制材质须支持其 Raw GPU 纹理参数。空值无组件提供的默认材质，正式 Prefab 必须绑定。

### DefaultSprite

- 描述：无纹理的 Raw 图像使用的白色四边形。
- 默认行为：Builder 绑定共享 Crown_SpriteQuad。
- 配置值说明：填写白色完整矩形 Sprite；空值只为临时对象生成自有四边形，正式 Prefab 使用共享资产。

### FixedArtwork

- 描述：表示固定在预制体上的图案，例如血条、装填标记或截取属性图集的徽章。
- 默认行为：关闭。动画帧与临时纹理随 View 关闭清理。
- 配置值说明：`true` 在回池时保留图案引用，固定 Texture2D 图集使用共享 DefaultSprite 和 uvRect。`false` 使用当前运行时图像，关闭时清空引用。

### sprite（Inspector：frame）

- 描述：普通 Sprite 图像。
- 默认行为：空值不显示普通图像。
- 配置值说明：接受完整角色帧、特效帧或其他 Sprite；赋值切换至普通模式。动画帧通过 Bind 设置以持有资源租约。

### texture（Inspector：sourceTexture）

- 描述：Raw 图像的完整纹理。
- 默认行为：空值使用默认白色四边形。
- 配置值说明：接受 Texture2D 或 RenderTexture，赋值切换至 Raw 模式；RenderTexture 可直接显示地表等 GPU 绘制结果，并支持 uvRect 和 preserveAspect。纹理由调用方持有和释放，动态纹理引用随组件关闭清理，固定图案跨池复用。动画使用 SetTextureFrame 或 Bind 复用已准备 Sprite。

### raw

- 描述：Inspector 中保存的图像模式。
- 默认行为：false。
- 配置值说明：true 使用纹理及 uvRect；false 使用 sprite。运行时通过 texture、sprite 或 SetTextureFrame 切换，不单独修改此字段。

### uvRect（Inspector：uv）

- 描述：Raw 图像的归一化纹理矩形。
- 默认行为：完整纹理矩形。
- 配置值说明：位置与尺寸定义裁片；大于完整范围可配合重复纹理或格线材质使用。普通 Sprite 模式不应用该矩形。

### color（Inspector：tint）

- 描述：图像颜色及透明度。
- 默认行为：白色、不透明。
- 配置值说明：接受 Color；Alpha 控制覆盖率，材质仍可叠加阵营染色或其他颜色计算。

### material（Inspector：surface）

- 描述：专用绘制材质。
- 默认行为：空值使用 DefaultMaterial。
- 配置值说明：可填写染色、村庄、地表或光环材质；运行时读取返回专用材质引用。调用方管理自行创建的材质生命周期。

### enabled（Inspector：visible）

- 描述：原生图像是否参与绘制。
- 默认行为：true。
- 配置值说明：true 启用 Renderer；false 停止图像绘制。此属性只控制图像；View 显隐继续由 UI 生命周期管理。

### preserveAspect（Inspector：aspect）

- 描述：是否将 Sprite 按原比例放入矩形。
- 默认行为：false。
- 配置值说明：true 按 Sprite 或 Raw RenderTexture 的宽高比居中显示；false 填满矩形。

### rectTransform

- 描述：作者图像矩形。
- 默认行为：返回组件所在 RectTransform。
- 配置值说明：只读引用；调用方通过它设置位置、尺寸、旋转和缩放，不直接修改 Renderer 子节点的配准变换。

### IsTextureVisual

- 描述：当前是否为 Raw 模式。
- 默认行为：返回保存的模式。
- 配置值说明：只读；true 表示纹理模式，false 表示普通 Sprite 模式。

## 4. 常用 API

| API | 用途 |
| --- | --- |
| `FrameAnimationViewResources.Bind(visual, sprite)` | 设置动画帧，并在资源容器中持有帧租约。 |
| `SetTextureFrame(sprite)` | Raw 模式复用资源拥有的 Sprite；调用方必须自行保证资源生命周期。 |
| `Refresh()` | Editor 构建后刷新引用、材质及几何；常规属性赋值自动刷新。 |

## 5. 使用示例

```csharp
animationImages.Bind(view.Unit, frameSprite);
view.Unit.rectTransform.sizeDelta = modelSize;
view.Unit.preserveAspect = true;
view.Unit.enabled = true;
```
