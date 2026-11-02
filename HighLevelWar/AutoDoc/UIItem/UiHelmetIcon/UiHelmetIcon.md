# UiHelmetIcon

## 1. 组件用途

在Image上显示简洁的向右侧向头盔，适用于英雄入口。保留盔顶、护鼻、颊甲和深蓝眼缝，不需要图片资源。

## 2. 基本使用流程

1. 在UI对象上添加Image及UiHelmetIcon。
2. 设置RectTransform尺寸及Image颜色，装饰图形关闭raycastTarget。
3. 保存到View Prefab；沿页面既有UI组件初始化流程使用。

## 3. 配置项

组件无独立公开配置项。使用所在Image的color设置主体颜色与透明度，使用RectTransform调整显示尺寸。参考容器40×44，保持此比例可以避免轮廓拉伸。眼缝固定深蓝并跟随Image透明度。

## 4. 常用 API

调用者无需主动调用方法；调整Image颜色或RectTransform即可。没有玩法数据、方向切换或交互API。

## 5. 使用示例

CrownBoardUiBuilder在Hero按钮内创建40×44的HeroIcon Image，使用黄铜色，缩放0.78并挂载UiHelmetIcon；保存于CrownBoard.prefab。
