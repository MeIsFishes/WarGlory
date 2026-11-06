# TaskContextCrownSkill

## 1. TaskContext声明

TaskContextCrownSkill；HighLevelWar.TaskContextCrownSkill。

## 2. 使用场景

承载一次单位技能的施放格查询、目标选取或即时效果输入与结果，包含施放者、可选目标、目标格及技能定义。状态与单位为同步借用对象，效果及完成回调结束前不回收参与单位；各阶段结果集合随 Context 回池清空；技能同步监听通道归当前 Context 所有，回池时回收。回池解除引用并清除生效标记。没有注册的可配置Context字段。

## 3. 字段列表

- `State`，`CrownBattleState`，当前战局；不可空，默认null。
- `Unit`，`CrownUnitState`，技能施放者；不可空，默认null。
- `Target`，`CrownUnitState`，单位目标；条件可空，Enemy/Friendly需要目标，Instant固定null，Cell可空，默认null。
- `Cell`，`CrownCell`，效果位置；不可空（值类型），Enemy/Friendly使用目标当前格，Cell使用请求格，Instant使用施放者当前格，回池默认(0,0)。
- `Skill`，`CrownSkillCsvData`，当前技能定义；不可空，默认null。
- `Resolved`，`bool`，效果实际生效标记；不可空（值类型），默认false；true与图成功共同允许资源和冷却结算，false表示未生效、不扣费。

- TargetType，ECrownSkillTarget，施放格目标模式；不可空，默认 Instant。
- MinimumRange，int，应用有效属性修正后的最小距离；不可空，默认零。
- MaximumRange，int，应用有效属性修正后的最大距离；不可空，默认零。
- GridColor，Color，格子提示颜色及透明度；不可空，默认透明。
- Cells，List<CrownCell>，可施放的可见范围格；不可空，默认空集合。
- HintCells，List<CrownCell>，悬停位置对应的地图内区域格；不可空，默认空集合。
- TargetCells，List<CrownCell>，本次正式效果已经确定的目标格；不可空，默认空集合，其他类技能允许为空。
- CombatEvents，TaskContextCrownBuff，本次技能效果的同步事件通道及回调输入；条件可空，查询和选取阶段为空，效果阶段有效，默认 null。
- EffectEventStart，int，本次即时效果的战斗事件起始位置；条件可空，读取本次真实命中时不可省略，默认0，必须在当前State.Events范围内；回池归零，不表示同步事件通道的计数。

- PoseSteps，List<CrownSkillPoseStep>，有序的目标格、动作请求组、正式帧、保持时间及恢复规格；不可空，默认空表示普通选格，回池清空；实际命中时跳过无效目标并压紧开始时刻。
- PoseSteps中的AlternateFrame，int?，每项可选的第二候选帧；可空，默认null保留固定帧；非空时按本次有效挥击序号交替，首击使用原Pose.Frame，候选必须位于同一正式姿态库内。无效目标不推进相位，最终事件仅保留选定的单一帧。
- Recovery，CrownPoseRecovery，本次姿态序列的恢复组、表现图、类型化参数及保持时间；条件可空，姿态序列必须有效，默认空规格，回池清空。
- FacingLeft，bool，施放时实际显示朝向；可空，默认false表示朝右，true表示横向镜像；不随首个命中目标重算，回池清零。
- DeclaringPoses，bool，当前为姿态声明子Context；可空，默认false，true只允许追加纯声明，拒绝随机选格与递归构建，回池清零。
- Problem，string，只读收益限制原因；可空，默认null；无效收益由统一技能入口拒绝且不扣费。
- OwnerOnly，bool，单位首目标仅同玩家；可空，默认false保留队伍关系。
- WoundedOnly，bool，单位首目标必须生命未满；可空，默认false。
- ChainSpec，CrownSkillChainSpec，本次单位链的数量、后跳距离及策略值；可空，默认零规格表示非链技能。
- ChainSteps，List<CrownSkillChainStep>，当前预览或本次已命中的Id、足迹及来源值序列；不可空，默认空，回池清空，不包含可回收单位引用。
- ChainVisited，HashSet<int>，本次链已经命中的单位Id；不可空，默认空，回池清空。

- `CheckTargetCell`，`bool`，是否执行目标格依赖合法性检查；可空，默认false。QueryCells目标查询设true，全局可用性/最大范围/瞬发查询设false，回池重置。
