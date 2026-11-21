# 命中特效占地缩放

## 1. Task 图集概览

入口 `CrownAnimationImpactFootprint` 绑定 `TaskContextCrownAnimationEvent`。约翰洗礼目标光翼通过 Impact 动画的 PresentationTaskKey 调用，招募入场的金白光柱通过单位叠层事件调用。

## 2. 入口图与关联图

`Assets/Resources/Crown/Task/CrownAnimationImpactFootprint.json` 的 Root 调用 `TaskOnceCrownImpactFootprintScale`，读取 Actor 的正式占地短边。实际接收特效的单位作为 Actor，招募入场时使用新单位的表现快照。无黑板参数。结果由现有表现作用域缓存，在当前动画时钟消费。

尺寸按该倍率同时缩放横纵方向。光效落点定位在接收单位绘制轮廓的脚底稍下方，缩放围绕同一落点。缺少精灵轮廓时使用对应占地的地面基线。其他 Impact 默认沿原位置及尺寸。
