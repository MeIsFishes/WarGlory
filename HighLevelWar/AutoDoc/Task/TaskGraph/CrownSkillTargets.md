# CrownSkillTargets

## 1. Task图集概览

入口图：CrownSkillAreaTargets

入口配置为 `Assets/Resources/Crown/Task/CrownSkillAreaTargets.json`。绑定 TaskContextCrownSkill，供投石车、哥布林臼炮与牵引式投石机的 TargetTask 从已经确定的区域格子无放回抽取。基础数量由 TargetBlackboard 提供，散射类型的攻击在注入本次目标上下文时应用施法者的 ScatterCount 修正。范围可来自方形或正交距离区域。区域不足时取全部，空区域失败，成功后输出TargetCells。不启动关联图。

## 2. 入口图与关联图

### 入口图：CrownSkillAreaTargets

- json 路径：`Assets/Resources/Crown/Task/CrownSkillAreaTargets.json`。
- 驱动类型：行为树。
- 绑定 Context：TaskContextCrownSkill。
- 节点摘要：Root（BbxCommon.TaskBtRoot）；Select（HighLevelWar.TaskOnceCrownSkillTargets）。
- 字段来源摘要：Select.Count <- Blackboard.Count。
- Blackboard 来源摘要：Count 由当前阶段对应的 CSV 黑板提供基础值。CrownSkillRules.ApplyTargetInputs 将本次修正值写入目标上下文，共享配置保持原值。

### 入口图：CrownSkillAllCells

- json路径：Assets/Resources/Crown/Task/CrownSkillAllCells.json；行为树，绑定TaskContextCrownSkill。
- 结构及节点摘要：Root → Targets（TaskOnceCrownSkillTargets）；原顺序去重复制调用方提供的全部HintCells，无关联图。
- 字段来源摘要：Targets.AllCells固定为true，不重新计算区域、不抽随机数。
- Blackboard来源摘要：未读取Blackboard。HintCells由技能范围阶段生成后显式复制到目标Context；当前乱箭使用CrownSkillCrossCells的十字区域。
