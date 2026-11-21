# UiCombatRollIcon

## 1. 组件用途

在Image上绘制可着色的实心弯箭头，供攻击预览等界面表示上升/下降判定。

## 2. 基本使用流程

1. 在已有Image对象添加组件，保持Image的射线检测按所属界面配置。
2. 用RectTransform设置图标尺寸，用Image.color设置颜色。
3. 默认朝右上；需要右下箭头时对图标做垂直镜像。战斗含义与显隐由Controller设置。

## 3. 配置项

组件没有自定义公开配置项。沿用Image颜色与RectTransform宽高；透明Image颜色会同时使箭头透明，垂直负缩放会反转朝向。

## 4. 常用 API

不提供业务调用API；使用Unity Image和RectTransform原有属性控制表现。

## 5. 使用示例

战场攻击预览的总判定和攻击悬浮窗的优劣势行均使用该组件。Controller 设置颜色和垂直缩放，旁边文字单独本地化。
