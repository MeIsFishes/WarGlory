# UiJaggedBackdropMask

## 1. 组件用途

挂在无 Sprite 的 UI Image 上，为地点背景提供半透明暗色罩和左右交错犬牙形渐隐。不会修改背景资源或判断地点权限。

## 2. 基本使用流程

1. 在背景上方创建同尺寸的 Image，取消 Sprite，关闭 raycastTarget。
2. 添加组件，Image.color 设置罩色和中部透明度。
3. 设置两侧宽度、犬牙深度、数量及边缘透明度。
4. 文字、按钮放在遮罩上方；运行时修改参数后调用 Image.SetVerticesDirty()。

## 3. 配置项

### EdgeWidth

- 描述：单侧渐隐区占背景总宽的比例。
- 默认行为：0.16。
- 配置值说明：0.01～0.4；超出范围按边界限制。可在 Controller 中读取或修改。

### ToothDepth

- 描述：犬牙轮廓的左右起伏深度，占总宽比例。
- 默认行为：0.045。
- 配置值说明：0～0.1，同时不超过 EdgeWidth 的 90%；0 为直边渐变，大于 0 为交错犬牙形。可在 Controller 中读取或修改。

### ToothCount

- 描述：每侧犬牙数量。
- 默认行为：12。
- 配置值说明：1～32，超出范围按边界限制；两侧交错排列。可在 Controller 中读取或修改。

### EdgeOpacity

- 描述：最外侧遮罩不透明度。
- 默认行为：0.98。
- 配置值说明：0 完全透明、1 完全不透明，中间值半透明；中部不透明度来自 Image.color.a。可在 Controller 中读取或修改。

## 4. 常用 API

- ModifyMesh(VertexHelper) / ModifyMesh(Mesh)：UI 自动调用；使用者通常只需配置 Image 和上述参数。

## 5. 使用示例

CapitalStory 的 Shade 与 Artwork、CityRoot 使用相同的 1920×862 展示范围。Shade.color 为 (0.005,0.012,0.02,0.36)，组件使用默认参数；城市、最高统帅部、酒馆更换背景时继续使用此罩，文字和交互不参与渐隐。
