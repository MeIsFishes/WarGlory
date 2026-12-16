# CrownSkillBuildWatchtower

## 1. Task图集概览

入口图：CrownSkillBuildWatchtower

入口配置：`Assets/Resources/Crown/Task/CrownSkillBuildWatchtower.json`。绑定 `HighLevelWar.TaskContextCrownSkill`。登记施工者持续施法及召唤塔架；同步返回是否成功，跨回合状态由单位保存。根流程同步结束，不启动关联图。施工状态保存当前SkillId；持续施法表现由技能表ChannelTask声明的[独立入口](CrownChannelAnimation.md)随单位状态挂载，不在同步效果图内等待。

## 2. 入口图与关联图

### 入口图：CrownSkillBuildWatchtower

- json 路径：`Assets/Resources/Crown/Task/CrownSkillBuildWatchtower.json`
- 驱动类型：行为树
- 图内职责：登记施工者持续施法及召唤塔架；同步返回是否成功，跨回合状态由单位保存。
- 节点摘要：
  - `Root`：`BbxCommon.TaskBtRoot`；Tasks -> Begin。
  - `Begin`：`HighLevelWar.TaskOnceCrownSummon`。
- Begin.SummonId 绑定黑板 SummonId，技能入口从技能表同名独立列写入。Cancel 固定为 false，登记施工。
- 可能打开的关联图：无。
