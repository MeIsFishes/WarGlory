# 投射物表现Task图集

## 1. Task图集概览

入口图：CrownProjectileStyle

配置Assets/Resources/Crown/Task/CrownProjectileStyle.json，BehaviorTree，绑定TaskContextCrownAnimationEvent。攻击表的ProjectileId引用CrownProjectileCsvData，空值不发射，Inherit沿当前动作选用投射物。动作逐帧挂点优先，缺省读取 LaunchOffset。叠加通用偏移后统一镜像，先计算出膛距离再求弹道。图根据已结算掷值选择普通或强击配置行，同步提交完整样式与可选端点解。

投射物表的 `DescendAtTarget` 将下降型 Shader 的落点固定在目标处。`CrownProjectileSystem` 使用同一位置作为飞行起止地面坐标，`CrownBoardController` 从该点向上绘制天空电弧并按下降进度揭示。大祭司普攻使用该选项，摩根落雷沿原地面横扫轨迹播放。

普通及强行的速度、尺寸、弹道和渲染模式均来自所选行。Frames可用SpriteKey静态图或AnimationId逐帧序列。Shader可用ShaderConfig提交材质和属性，或用ShaderTask引用独立配置图。没有强行时两ID相同，强行不再链式引用。光束、回旋和投射动画沿原飞行系统与事件时钟消费同一快照。飞行使用的帧、静态图和拴绳由当前表现记录持有资源租约。

单发连锁复用战斗表现的并行投射批次。每跳以先前投射物的落点与抵达时刻作为下一段的起点，各目标的命中反馈继续沿本跳时钟播放。萨满治疗波通过 `ShaderConfig` 启用连续金白光带，以 `BeamHoldSeconds` 配置抵达后光带的淡出时间。

重力模式沿原解析解：基准弧顶高于两个端点，按重力求初速度与下降着地时间，再用端点及已结算事件字段的稳定哈希选择配置的时间倍率，反推速度。重力不随机，相同输入重复准备结果一致。没有重力时沿配置速度与弧高飞行。

## 2. 入口图与关联图

### 入口图：CrownProjectileStyle

- 路径：Assets/Resources/Crown/Task/CrownProjectileStyle.json；行为树。
- 节点摘要：Root→Select→Strong、Default；两分支复用TaskOnceCrownProjectileStyle。Strong.Enter使用独立HasRoll、AboveMidpoint条件，失败后由Default提交。
- 字段来源：Strong.ProjectileId读取Crown.Projectile.Strong.Id，Default读取Crown.Projectile.Normal.Id；条件继续读取HasDamageRoll、DamageRoll与DamageMidpoint，普通与强击节点均读取 EffectOffsetX 和 EffectOffsetY。
- Blackboard来源：调用端从解析后的ProjectileId及表中StrongProjectileId填入两行ID，再写入已结算事实。动画的偏移参数由攻击行按轴覆盖，默认 0。Context 提供参与者、模型布局、朝向、帧号和 ProjectileStart/End。
- 关联图：无。样式复制后Context回池，原池化飞行对象持有快照。

原CrownProjectileTowerArrow/Musket/GreekFire三份模板已归档到Assets/Editor/ArchivedProjectileTasks，保留GUID供追溯，不参与Resources加载；三类箭塔改为共享表行并走本通用入口。
