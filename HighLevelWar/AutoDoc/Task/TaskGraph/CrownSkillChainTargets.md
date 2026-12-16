# CrownSkillChainTargets

## 1. Task图集概览

入口CrownSkillChainTargets，绑定TaskContextCrownSkill；用于确定性单位链的目标查询。正式目标阶段与显式只读预览使用相同节点和参数，输出规格、Id顺序、足迹/来源值及目标格，不结算或抽随机。链效果仍复用CrownSkillCatapult的公共载荷桥接，逐击回调后重新查询后继。

## 2. 入口图与关联图

### 入口图：CrownSkillChainTargets

- 路径：Assets/Resources/Crown/Task/CrownSkillChainTargets.json，由同名.task.setting转换。
- 驱动：BehaviorTree；BindingContext：TaskContextCrownSkill。
- 节点：Root（BbxCommon.TaskBtRoot）、Chain（HighLevelWar.TaskOnceCrownSkillChainTargets）。
- 结构：Root.Tasks→Chain，无多入口或共享节点实例。
- 字段来源：Chain.MaxTargets←Blackboard.MaxTargets；Chain.BounceRange←Blackboard.BounceRange；Chain.Policy←Blackboard.Policy。
- Blackboard：目标黑板提供 MaxTargets、BounceRange 和 Policy。预览复用相同任务且未另配输入时读取同一组初值，各自生成独立结果。预览不执行普通随机选格图。

### 复用图：CrownSkillCatapult

- 路径：Assets/Resources/Crown/Task/CrownSkillCatapult.json。
- 驱动：BehaviorTree；BindingContext：TaskContextCrownSkill。
- Root→TaskOnceCrownSkillAttack，无新增配置字段。
- 输入：本次固定首目标、显式ChainSpec/目标格；链执行按Id去重并保留死亡起点，公共Resolve负责每目标效果，统一技能流程负责一次消耗/冷却/行动及最终回收。
- 新增 LowestCurrentHealthOwned 选项，首目标允许友方满血单位，后跳在本方活单位中按当前生命值、足迹距离、Top、Left、Id 排序。可选 MaxTargetsModifier、BounceDecayPercent 和 BounceDecayModifier 从目标阶段参数注入，缺省保持原目标数和无衰减。
