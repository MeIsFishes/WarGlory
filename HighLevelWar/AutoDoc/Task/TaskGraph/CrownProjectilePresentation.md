# 投射物表现Task图集

## 1. Task图集概览

入口图：CrownProjectileStyle

配置Assets/Resources/Crown/Task/CrownProjectileStyle.json，BehaviorTree，绑定TaskContextCrownAnimationEvent。源动作仅以ProjectileId引用独立CrownProjectileCsvData表，LaunchOffset仍是动作配准。图根据已结算掷值选择普通或强行，同步输出完整投射物样式与可选端点解；不重算伤害、不消耗战斗随机流、不推进飞行时钟。

普通及强行的SpriteKey、AnimationId、速度、尺寸、弧高、重力与时间倍率、光束保持、回旋和旋转均来自所选行。无强行时两ID相同，强行不再链式引用。光束、回旋和投射动画沿原飞行系统与事件时钟消费同一快照。动画资源准备覆盖两分支，而非只加载当次选中行。

重力模式沿原解析解：基准弧顶高于两个端点，按重力求初速度与下降着地时间，再用端点及已结算事件字段的稳定哈希选择配置的时间倍率，反推速度。重力不随机，相同输入重复准备结果一致。没有重力时沿配置速度与弧高飞行。

## 2. 入口图与关联图

### 入口图：CrownProjectileStyle

- 路径：Assets/Resources/Crown/Task/CrownProjectileStyle.json；行为树。
- 节点摘要：Root→Select→Strong、Default；两分支复用TaskOnceCrownProjectileStyle。Strong.Enter使用独立HasRoll、AboveMidpoint条件，失败后由Default提交。
- 字段来源：Strong.ProjectileId读取Crown.Projectile.Strong.Id，Default读取Crown.Projectile.Normal.Id；条件继续读取HasDamageRoll、DamageRoll与DamageMidpoint，输出节点只有ProjectileId。
- Blackboard来源：调用端从动作ProjectileId及表中StrongProjectileId填入两行ID，随后写入已结算事实，表不能覆盖CombatEvent或端点；Context保留原参与者与ProjectileStart/End。
- 关联图：无。样式复制后Context回池，原池化飞行对象持有快照。

原CrownProjectileTowerArrow/Musket/GreekFire三份模板已归档到Assets/Editor/ArchivedProjectileTasks，保留GUID供追溯，不参与Resources加载；三类箭塔改为共享表行并走本通用入口。
