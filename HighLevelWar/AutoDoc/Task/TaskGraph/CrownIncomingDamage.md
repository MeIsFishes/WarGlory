# 受击科技响应图集

## 1. Task图集概览
入口图：CrownIncomingDamage

配置 `Assets/Resources/Crown/Task/CrownIncomingDamage.json`，绑定 `TaskContextCrownIncomingDamage`。匹配本次实际攻击的ECrownAttackTag标签并返回本次减伤。科技目标筛选决定哪些受击单位拥有监听响应；输出用于实战、预览和 AI 伤害估算，基础单位没有减伤属性。

## 2. 入口图与关联图
### 入口图：CrownIncomingDamage
- json 路径：`Assets/Resources/Crown/Task/CrownIncomingDamage.json`。
- 驱动类型：行为树。
- 图内职责：来源匹配后累计减伤；不匹配成功返回，非法比例失败。
- 节点摘要：Root（BbxCommon.TaskBtRoot）驱动 Reduce（HighLevelWar.TaskOnceCrownIncomingDamage）。
- 字段来源摘要：Reduce.SourceTags <- Blackboard.SourceTags；Reduce.Reduction <- Blackboard.Reduction。
- Blackboard 来源摘要：科技 CSV 的 TaskBlackboard，经 IncomingDamage 响应注入；AllTags 在收集受击方监听时筛选，SourceTags 在图内筛选本次攻击；物理副武器不继承攻击者魔法师身份。
- 关联图：无。
