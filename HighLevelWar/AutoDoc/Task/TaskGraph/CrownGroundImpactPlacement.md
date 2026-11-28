# 插地命中特效

## 1. Task 图集概览

`CrownGroundImpactPlacement` 是绑定 TaskContextCrownAnimationEvent 的同步行为树。巨弓射手、食人魔猎手、食人魔巨弩兵和食人魔战锚手的远程 Impact 动画通过 PresentationTaskKey 调用。

## 2. 入口图与关联图

入口位于 `Assets/Resources/Crown/Task/CrownGroundImpactPlacement.json`。Root 调用 `TaskOnceCrownGroundImpactPlacement`，输入为图中配置的水平与向下格内偏移。命中时钟读取提交的事件格锚点和朝向镜像，在地面位置播放对应的裁切贴图。命中动画可按配置播放首帧音效或显示持链手至锚环的锁链。
