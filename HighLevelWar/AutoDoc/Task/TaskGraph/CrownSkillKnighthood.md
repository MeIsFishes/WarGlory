# CrownSkillKnighthood

## 1. Task图集概览

入口图：CrownSkillKnighthood

`Assets/Resources/Crown/Task/CrownSkillKnighthood.json` 绑定 `HighLevelWar.TaskContextCrownSkill`。两种授勋共用入口，为合法目标登记持续属性来源并标记效果成功。技能配置的 AnimationGroup 指定受勋单位的叠层表现。技能统一入口在成功后扣除对应的 SP。

## 2. 入口图与关联图

### 入口图 CrownSkillKnighthood

- json 路径为 `Assets/Resources/Crown/Task/CrownSkillKnighthood.json`。
- 驱动类型为行为树。
- Root 是 `BbxCommon.TaskBtRoot`，Tasks 连接 Apply。Apply 是 `HighLevelWar.TaskOnceCrownSkillKnighthood`。
- Apply 从 Context 读取目标和施法者，CastEffectBlackboard 提供 TargetUnitId，EffectBlackboard 提供 Changes 与 UpgradePrefix。遍历施法者已学升级的 TaskBlackboard，按前缀合并 Changes、ShareDefense、ShareRollRules、ArmMagic。
- 图同步完成。
