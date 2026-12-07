# CrownTechSkillCompletedAttributes

## 1. Task图集概览

入口图：CrownTechSkillCompletedAttributes

配置位于 Assets/Resources/Crown/Task/CrownTechSkillCompletedAttributes.json，绑定 TaskContextCrownBuff。青春永驻在甘露成功完成后应用当前回合的攻击属性来源，重复施放更新同一来源。

## 2. 入口图与关联图

### 入口图：CrownTechSkillCompletedAttributes

- json 路径 `Assets/Resources/Crown/Task/CrownTechSkillCompletedAttributes.json`。
- 驱动类型为行为树。
- 节点摘要为 Root → TaskOnceCrownTechnologyEffect。
- 字段来源为 Operation 为 SkillCompletedAttributes。
- 运行输入由下列配置提供。CompletedSkillIds 和 Changes 来自科技 CSV，SkillId 来自 SkillCompleted。
- 同步结束，无关联图。
