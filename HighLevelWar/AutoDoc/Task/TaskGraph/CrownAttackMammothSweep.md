# CrownAttackMammothSweep

## 1. Task图集概览

行为树绑定 `HighLevelWar.TaskContextCrownAttackBuild`。半猛犸长矛的独立物理构建入口。输出伤害因素、横扫形状和方向动作组，预览与战斗结算复用。

## 2. 入口图与关联图

- 配置位于 `Assets/Resources/Crown/Task/CrownAttackMammothSweep.task.setting`，生成同名运行与编辑 JSON。攻击表 `Northern_HalfMammoth_Spear` 的 `BuildTask` 指向本图，基础伤害由同一行的 `DamageMin`、`DamageMax` 提供。
- 结构为 Root（`TaskBtRoot`）→ Sequence（`TaskNodeSequence`）→ Build（`TaskOnceCrownAttackBuild`）、Sources（`TaskOnceCrownAttackSourceFactors`）。两个任务从 Context 借用 `AttackData`。数值因素和护甲策略沿普通物理攻击，来源因素复用共用节点。
- Build 从 Value 读取 `DirectionalWidth=4`、`DirectionalDepth=1`、`DirectionalUp=SweepUp`、`DirectionalDown=SweepDown`、`DirectionalSide=Primary` 和 `DirectionalMirrorLeft=true`。动作组短键由单位模型表映射至正式动画资产，帧、时长和声音由该资产配置。
- 本图无 Blackboard 输入，也无直接关联调用。收到伤害完成事件时，横扫被动通过 [CrownDamageSplash](CrownDamageSplash.md) 读取本击方向矩形和税前伤害。该被动的 `UseAttackArea` 为真，`Multiplier` 为1。
