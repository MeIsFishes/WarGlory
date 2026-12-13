# 按战斗格方向选择攻击姿态

`CrownAnimationDirectionalAttack` 用 `TaskContextCrownAnimationEvent` 选择当前主体的单张姿态。索引 0 为横向，1 为朝战场上方，2 为朝战场下方。显式指定的技能姿态沿用原候选索引。

编辑源在 `Assets/Resources/Crown/Task/CrownAnimationDirectionalAttack.task.setting`，由标准 Task 转换器生成同名运行时与编辑器 JSON。动画资产通过 `PresentationTaskKey` 引用。图复用比较条件、选择器和 `TaskOnceCrownAnimationFrame`，帧停留时间取表现上下文。

方向以动作单位当前格与已结算事件格计算，横纵距离相同沿用横向。持剑军士狼形态的作者资源引用此图，已在编辑器执行四个方向的选帧检查。其动画组当前处于独立的作者资源分组。
