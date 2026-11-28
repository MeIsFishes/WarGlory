# TaskContextCrownAttack

## 1. TaskContext声明

类名：`TaskContextCrownAttack`；全名：`HighLevelWar.TaskContextCrownAttack`。

## 2. 使用场景

承载同步主动、反击或散射组。状态与单位为借用对象，回调完成前参与单位不回收；死亡记录为值快照。回池清空引用和结果，无注册的可配置字段。

## 3. 字段列表

- `Weapon`，`CrownAttackProfile?`，当前攻击组已确认可用的武器，可空。默认为空时按当前战局选择，已确认的武器仅供本次攻击组消费。

- `State`，`CrownBattleState`，战局；不可空，默认null。
- `Attacker`，`CrownUnitState`，攻击者；不可空，默认null。
- `Target`，`CrownUnitState`，单体目标；条件可空，散射允许null，默认null。
- `Center`，`CrownCell`，散射中心；条件可空，非散射忽略，默认(0,0)。
- `Scatter`，`bool`，散射组；可空，默认false。
- `Counter`，`bool`，反击组；可空，默认false。
- `AttackId`，`string`，选定攻击方式；条件可空，自动选择时可空，默认null；指定时必须属于攻击者并满足攻击类型；技能显式提供 SelectedCells 时距离由外部施放格查询确定，其他入口继续检查攻击距离。
- `Deaths`，`List<CrownAttackDeath>`，真实死亡结果；不可空，默认空。记录ActorId、ActorOwner、TargetId、TargetOwner与死者Tags值快照。
- `ReceivedAttackTargets`，`HashSet<int>`，本攻击组实际命中的单位标识去重集合；不可空，默认空。同组重复命中只保留一次，用于整组结束后累计受攻击轮次，提交及回池清空，不暴露为可配置字段。

- `Skill`，`bool`，该组是技能载荷；可空，默认false；true允许技能专用攻击并由技能调用方处理动作消耗，false遵守普通攻击资格。

- SelectedCells，IReadOnlyList<CrownCell>，已经确定的技能目标格集合；条件可空，普通攻击、召唤物与反击为空，默认 null；非空时只借用，不重新抽样，回池解除引用。

- PoseSteps，IReadOnlyList<CrownSkillPoseStep>，与SelectedCells同序的姿态声明值；条件可空，默认null表示普通攻击，非空时逐步验证目标、占格去重并只为有效命中占用时段，回池解除引用。
- Pose，CrownActionPose，当前有效命中的正式动作组、帧、保持时间、显示朝向与恢复规格；条件可空，默认空规格，回池清空。
- PoseTime，float，当前有效姿态累计开始时刻；可空，默认0，随成功的姿态保持时间累加，无效项不增加，回池归零。
- DamageScale，double，护甲前攻击系数；默认1，必须正且有限，最终伤害前保留小数。
- `FacingBeforeAttack` 保存本组开始前的朝向。方向攻击用该朝向作为动作完成后的状态，`DirectionalAttack` 记录本组执行了方向攻击，`PreserveTargetFacing` 允许对应反击保留目标的朝向。
