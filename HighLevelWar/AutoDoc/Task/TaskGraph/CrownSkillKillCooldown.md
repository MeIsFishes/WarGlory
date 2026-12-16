# CrownSkillKillCooldown

## 1. Task图集概览

入口图：CrownSkillKillCooldown

Assets/Resources/Crown/Task/CrownSkillKillCooldown.json 绑定 TaskContextCrownBuff。指定技能完成并写入冷却后，检查本次死亡记录。施法者亲自击杀敌军时缩短该技能冷却，包含扩散。同一施法只调整一次，下限为当前回合。不匹配时原样成功。

## 2. 入口图与关联图

### 入口图：CrownSkillKillCooldown

- json 路径为 Assets/Resources/Crown/Task/CrownSkillKillCooldown.json。
- 驱动类型为行为树。
- 图内职责与节点摘要。TaskBtRoot 调用 TaskOnceCrownSkillKillCooldown，按施法技能和击杀者过滤。
- 字段来源。无注册字段。事件、单位、触发技能和死亡记录来自本次技能完成事件。
- Blackboard 来源。RequiredSkill 与 Reduction 来自监听被动的 PassiveBlackboard，分别表示要求命中的技能 ID 和冷却减量。
- 无额外直接启动的关联图。
