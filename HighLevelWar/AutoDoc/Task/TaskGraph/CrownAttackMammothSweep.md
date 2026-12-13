# CrownAttackMammothSweep

## 1. Task图集概览

入口图：CrownAttackMammothSweep

`Assets/Resources/Crown/Task/CrownAttackMammothSweep.json` 绑定 `HighLevelWar.TaskContextCrownAttackBuild`。半猛犸与持剑军士共用这棵行为树。图按顺序构建伤害因素、横扫范围和方向动作键，补充来源因素后结束。预览和结算使用同一份范围定义。

## 2. 入口图与关联图

### 入口图：CrownAttackMammothSweep

- 攻击表 `CrownAttackCsvData.csv` 的 `BuildTask` 启动本图。半猛犸的 `Northern_HalfMammoth_Spear` 与持剑军士换装人形和狼形的 `Werewolf_SwordSergeant_Wolf_Primary` 各自提供基础伤害和加成。
- 结构为 Root（`TaskBtRoot`）→ Sequence（`TaskNodeSequence`）→ Build（`TaskOnceCrownAttackBuild`）、Sources（`TaskOnceCrownAttackSourceFactors`）。两个任务从 Context 借用 `AttackData`。数值因素和护甲策略沿普通物理攻击，来源因素复用共用节点。
- 本图未读取 Blackboard。解析横扫范围时，取攻击者面向目标的占地边长，两端各延伸一格。向上或向下取占地宽度，向左或向右取占地高度。
- Build 从 Value 读取 `DirectionalDepth=1`、`DirectionalUp=SweepUp`、`DirectionalDown=SweepDown`、`DirectionalSide=Primary` 和 `DirectionalMirrorLeft=true`。动作组短键由单位模型表映射至正式动画资产，帧、时长和声音由该资产配置。
- 本图不直接调用其他图。收到伤害完成事件时，横扫被动通过 [CrownDamageSplash](CrownDamageSplash.md) 读取本击方向矩形和税前伤害。该被动的 `UseAttackArea` 为真，`Multiplier` 为1。
