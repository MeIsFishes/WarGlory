## 1. 节点声明

TaskOnceCrownProjectileStyle；HighLevelWar.TaskOnceCrownProjectileStyle。

## 2. 节点功能

读取指定投射物配置行，提交该行的完整样式并成功结束。可按端点、基准弧顶高度和重力反推XY初速度、加速度及下降阶段落地时间，并稳定随机调整脱手速度；重力为零时保留原速度模式。不重新结算伤害或推进表现时钟；同一上下文重复提交、端点缺失或参数无效时抛出错误。随机使用端点数值与已有CombatEvent的稳定字段哈希，不使用对象身份、时钟或共享随机流，相同输入重复求解结果相同。实际重力不随机。

## 3. 字段列表

- EffectOffsetX，float，挂点横向微调，地图像素向右为正，默认 0，须有限。随可转向模型绕 FacingCenterX 镜像。
- EffectOffsetY，float，挂点纵向微调，地图像素向上为正，默认 0，须有限。两个分量同时用于发射点与独立牵引点。显式世界起点和连锁续段跳过单位挂点。
- ProjectileId，string，投射物配置行ID；不可空，默认null；必须存在且参数有效。所选行提供图片、动画、速度、尺寸、弧高、重力、时间倍率、光束、回旋和旋转。可选的 MaterialPath 指向独立材质，SurfaceHeight 指定绘制高度。地面横扫的足底偏移、落雷时间、驻留时间分别读取 GroundOffset、DescentSeconds、HoldSeconds，弹体的命中余焰读取 AfterglowSeconds。材质随同一条投射物样式交给已有飞行时钟绘制。
