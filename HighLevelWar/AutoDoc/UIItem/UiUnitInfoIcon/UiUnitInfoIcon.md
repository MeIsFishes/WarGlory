# UiUnitInfoIcon

## 1. 组件用途

在 Image 上显示单个人形头肩剪影，适用于单位信息入口；图形可着色，无图片依赖。

## 2. 基本使用流程

1. 在 UI 对象上添加 Image 和 UiUnitInfoIcon。
2. 设置显示尺寸与 Image.color，作为按钮装饰时关闭 Image.raycastTarget。
3. 保存到 View Prefab，通过页面既有组件初始化流程使用。

## 3. 配置项

无独立 Inspector 字段。沿 Image.color 设置颜色与透明度；RectTransform 建议保持 4:5 比例，当前工具栏为32×40。没有绑定对象或额外资源的空值配置。

## 4. 常用 API

无需主动调用方法；修改 Image 颜色或 RectTransform 尺寸即可。不包含玩法数据或交互回调。

## 5. 使用示例

CrownBoardUiBuilder 在 UnitOverview 按钮中创建 UnitInfoIcon Image，挂载 UiUnitInfoIcon，使用黄铜色并关闭射线接收，保存于 CrownBoard.prefab。
