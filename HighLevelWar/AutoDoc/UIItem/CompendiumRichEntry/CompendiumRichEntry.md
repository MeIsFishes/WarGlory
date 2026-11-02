# CompendiumRichEntry

## 1. 组件用途

`CompendiumRichEntry` 用于显示单个图鉴词条，词条由标题、可选图片和富文本正文组成。组件应挂载在图鉴展示区根对象上，由界面 Controller 或内容构造器传入已经完成本地化的内容。

图片固定从滚动内容顶部开始排列，并在最大尺寸内保持原比例；小于上限的图片保持原生尺寸。图片存在时，组件显示图片与正文之间的分界线；图片为空时，图片和分界线一起隐藏，正文从内容顶部开始。组件按富文本首选高度扩展内容容器，由 `ScrollRect` 纵向滚动并由 `RectMask2D` 裁切；切换词条时自动停止旧惯性并回到内容顶部。

## 2. 基本使用流程

1. 在图鉴展示区根对象上添加 `CompendiumRichEntry`。
2. 在根对象上配置纵向 `ScrollRect` 和 `RectMask2D`，并创建一个顶部锚定、横向拉伸的 `RectTransform` 内容容器。
3. 在内容容器下准备一个 `Image` 作为图片、一个 `Image` 作为分界线，以及一个开启 Rich Text、溢出模式为 `Overflow` 的 `TMP_Text` 作为正文区。
4. 在 Inspector 中填写 `ScrollRect`、`ContentRoot`、`ArtworkImage`、`ArtworkBodyDivider` 和 `RichText`。
5. 配置图片最大尺寸、图片/分界线/正文间距，以及正文的水平与底部安全边距。
6. 在 Controller 或内容构造器中先通过 `LocApi` 得到标题和正文，再调用 `SetEntry(title, image, body)`。
7. 没有当前词条时调用 `Clear()`。

## 3. 配置项

### ArtworkImage

- 描述：显示词条图片的 `Image` 引用。
- 默认行为：未赋值时不显示图片，但仍可显示富文本。
- 配置值说明：填写展示区中的图片对象；运行时由 `SetEntry` 设置 Sprite，并按 `MaxArtworkSize` 调整尺寸。

### ArtworkBodyDivider

- 描述：图片与正文之间的分界线 `Image` 引用。
- 默认行为：未赋值时不显示分界线；不影响图片和正文。
- 配置值说明：填写分界线图片对象；有图片时显示，无图片时自动隐藏。

### RichText

- 描述：显示词条标题和正文的 TextMeshPro 文本引用。
- 默认行为：未赋值时组件仍保存词条内容，但不绘制文字。
- 配置值说明：填写内容容器下的 `TMP_Text`；组件会开启富文本、组合标题与正文、计算首选高度并调整其 RectTransform。Prefab 使用 `Overflow`，完整内容由外层滚动区承载。

### ScrollRect

- 描述：控制整个图鉴词条详情的纵向滚动。
- 默认行为：未赋值时组件仍会布局内容，但不能自动停止惯性或复位滚动位置。
- 配置值说明：填写展示区根对象的 `ScrollRect`；应关闭水平滚动、启用纵向滚动，并以根 RectTransform 作为 viewport、`ContentRoot` 作为 content。

### ContentRoot

- 描述：承载图片、分界线和富文本的可变高度内容容器。
- 默认行为：未赋值时组件无法计算正文高度或完成滚动布局。
- 配置值说明：填写根对象下顶部锚定、横向拉伸的 `RectTransform`。组件会把它的高度设为视口高度与实际内容高度中的较大值。

### MaxArtworkSize

- 描述：限制图片在展示区内允许使用的最大宽度和高度。
- 默认行为：默认最大尺寸为 `760 × 300`。
- 配置值说明：填写正数 `Vector2`；图片只会等比缩小到该范围，不会因上限较大而放大。

### ArtworkBottomGap

- 描述：图片底部与分界线顶部之间的距离。
- 默认行为：默认为 `18`。
- 配置值说明：填写非负像素值；数值越大，图片与分界线距离越远。

### DividerHeight

- 描述：分界线占用的布局高度。
- 默认行为：默认为 `24`。
- 配置值说明：填写非负像素值；分界线宽度使用 `MaxArtworkSize.x`。

### BodyTopGap

- 描述：分界线底部与富文本正文顶部之间的距离。
- 默认行为：默认为 `18`。
- 配置值说明：填写非负像素值；无图片时此间距不生效。

### TitleFontSize

- 描述：组件组合富文本时为主标题使用的字号。
- 默认行为：默认为 `36`。
- 配置值说明：填写正数字号；正文内部字号、颜色和段落由传入的 TMP 富文本标记决定。

### TextHorizontalPadding

- 描述：富文本区域左右两侧共同使用的安全边距。
- 默认行为：默认为 `36`。
- 配置值说明：填写非负像素值；组件会把文本左右边界同时向展示区内部收缩，负值按 `0` 处理。

### TextBottomPadding

- 描述：富文本区域底部与展示区边界之间的安全距离。
- 默认行为：默认为 `28`。
- 配置值说明：填写非负像素值；组件会把文本底边向上收缩，负值按 `0` 处理。

### Title

- 描述：当前词条已经本地化的标题。
- 默认行为：没有词条时为空字符串。
- 配置值说明：运行时只读，通过 `SetEntry` 更新。

### Image

- 描述：当前词条的图片 Sprite。
- 默认行为：没有图片时为 `null`。
- 配置值说明：运行时只读，通过 `SetEntry` 更新；为 `null` 时图片与分界线折叠。

### Body

- 描述：当前词条已经本地化的 TMP 富文本正文。
- 默认行为：没有词条时为空字符串。
- 配置值说明：运行时只读，通过 `SetEntry` 更新；可包含 `<br>`、`<b>`、`<color>`、`<size>` 等 TextMeshPro 富文本标记。

## 4. 常用 API

### SetEntry(string title, Sprite image, string body)

设置并立即显示一个完整词条。`image` 可以为 `null`；`title` 或 `body` 为 `null` 时按空字符串处理。布局更新后停止既有滚动惯性，并把详情复位到顶部。

### Clear()

清空当前词条，并隐藏图片与分界线。

## 5. 使用示例

```csharp
var title = LocApi.GetLocText(titleLocKey);
var body = LocApi.GetLocText(bodyLocKey, hull, shield);
m_View.RichEntry.SetEntry(title, closeUpSprite, body);
```

正文 Loc 文本示例：

```text
<color=#62D8F4><b>舰船档案</b></color><br><color=#D9B85B>舰体 {0}　护盾 {1}</color><br><br>正文内容
```
