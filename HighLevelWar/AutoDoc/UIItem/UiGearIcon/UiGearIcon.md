# UiGearIcon

## 1. 组件用途

挂在Image上，显示简洁的八齿齿轮图标，适合菜单或设置入口。继承BbxUiItem，不使用位图或字体符号。

## 2. 基本使用流程

1. 在Builder中创建方形Image并关闭其raycastTarget，让父Button接收点击。
2. 添加UiGearIcon，调整Image颜色和RectTransform尺寸。
3. 将图标与按钮一同保存在Prefab。

## 3. 配置项

### Image与RectTransform

- 描述：必需的同对象Image，以及图标尺寸。
- 默认行为：Image由RequireComponent保证存在；沿用Image.color，轮廓内接矩形短边，中心留空。
- 配置值说明：配置正数宽高，通常30×30；颜色可使用任意RGBA，透明时隐藏。无需Sprite，原Image材质、Canvas裁剪和按钮父级状态仍有效。

## 4. 常用 API

无业务调用方法；通过Image.color和RectTransform调整外观，ModifyMesh由Unity UI调用。

## 5. 使用示例

```csharp
var gear = icon.gameObject.AddComponent<UiGearIcon>();
icon.color = new Color(.82f, .74f, .53f);
icon.rectTransform.sizeDelta = new Vector2(30, 30);
```
