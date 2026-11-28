# CrownSkillCatapult

## 1. Task图集概览

入口图：CrownSkillCatapult

入口配置为 `Assets/Resources/Crown/Task/CrownSkillCatapult.json`。绑定 TaskContextCrownSkill，作为公共攻击/治疗载荷桥接。主动攻击与治疗的 EffectTask 留空时由技能表加载器选用此图。投石车由外部 CastCellTask 与 TargetTask 确定范围及落点；治疗波和闪电链由 CrownSkillChainTargets 提供显式链规格，命中及同步回调后从上一足迹重新选择后继。攻击使用 CrownAttackGroup，治疗使用公共治疗结算；技能流程统一处理资源、冷却和死亡回收。标准攻击事件图的后续响应见 [CrownCombat](CrownCombat.md)。

## 2. 入口图与关联图

### 入口图：CrownSkillCatapult

- json 路径：`Assets/Resources/Crown/Task/CrownSkillCatapult.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownSkill。
- 节点摘要：TaskBtRoot_0（BbxCommon.TaskBtRoot）；TaskOnceCrownSkillAttack_1（HighLevelWar.TaskOnceCrownSkillAttack）。
- 字段来源摘要：无自定义节点字段，使用 Context 输入。
- Blackboard 来源摘要：未读取 Blackboard。

- 哥布林臼炮复用本效果图，范围由CrownSkillCrossCells提供，落点由CrownSkillAreaTargets提供。随机散射落点对己方、同盟和敌方占用者均结算伤害；地图可见性与单位隐蔽规则继续生效，空格记录落空。冷却、SP及行动由统一技能入口提交。

### 关联图：CrownAttackGroup

- json 路径：`Assets/Resources/Crown/Task/CrownAttackGroup.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownAttack。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Attack（HighLevelWar.TaskOnceCrownAttack）。
- 字段来源摘要：无自定义节点字段，使用 Context 输入。
- Blackboard 来源摘要：未读取 Blackboard。
