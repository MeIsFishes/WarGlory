# CrownSkillPounce

## 1. Task图集概览

入口图：CrownSkillPounce

Assets/Resources/Crown/Task/CrownSkillPounce.json 绑定 TaskContextCrownSkill。为飞行单位选择距出发点最近的合法敌军相邻空位，按行列顺序打破平局。无空位时失败，后续位移和伤害均跳过。

## 2. 入口图与关联图

### 入口图：CrownSkillPounce

- json 路径为 Assets/Resources/Crown/Task/CrownSkillPounce.json。
- 驱动类型为行为树。
- 图内职责与节点摘要。TaskBtRoot → TaskNodeSequence 串行执行 TaskOnceCrownAdjacentLanding 求落点、TaskOnceCrownSkillMove 位移、TaskOnceCrownSkillAttack 按当前攻击载荷命中。
- 字段来源。移动者 UnitId 取 -1 表示施法者，X 和 Y 读取自动落点，AnimationGroup 使用 Pounce，命中类型继承攻击配置。
- Blackboard 来源。首节点写入 double 类型的 Landing.X、Landing.Y，移动节点读取这两个值。猎杀的 EffectBlackboard.RefreshActionOnKill 由技能提交阶段读取。
- 无额外直接启动的关联图。

### 关联图：CrownAnimationCharge

- Assets/Resources/Crown/Task/CrownAnimationCharge.json，行为树。由位移事件选中的 Pounce 动画在表现阶段触发。
- 顺序节点调用 TaskOnceCrownAnimationDisplacement 计算位移，TaskOnceCrownAnimationEcho 绘制虚影。位移使用 InCubic。
- Blackboard 的 Charge.Duration、Charge.Delay、Echo.Scale、Lift.Seconds、Lift.Height 由动画表现参数提供。终点为位移事件落点，无后续图。
