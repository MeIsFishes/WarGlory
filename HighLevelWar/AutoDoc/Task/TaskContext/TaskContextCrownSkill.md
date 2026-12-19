# TaskContextCrownSkill

## 1. TaskContext声明

TaskContextCrownSkill；HighLevelWar.TaskContextCrownSkill。

## 2. 使用场景

承载一次单位技能的施放格查询、目标选取或即时效果输入与结果，包含施放者、可选目标、目标格及技能定义。状态与单位为同步借用对象，效果及完成回调结束前不回收参与单位；共享列只复用不可变的输入值，各阶段黑板与结果集合随 Context 回池清空；技能同步监听通道归当前 Context 所有，回池时回收。回池解除引用并清除生效标记。没有注册的可配置Context字段。

共享恢复为每名受益者借用独立上下文，内层普通恢复和外层技能各自提交结果并分别回池。预知未来按选择时的指令资格查询，执行时再次检查。

## 3. 字段列表

- `GridSource`，`TaskContextCrownSkill`，同一施法者、技能与盘面的范围查询，可空。默认为空，借用只持续到本次施放格任务结束。
- `GridKey`，可空元组，记录有效射程和单位筛选条件。默认为空表示尚无可复用范围。
- `GridCells`，`List<CrownCell>`，通用范围节点在选格前生成的原始可选格，不可空，默认空列表。

- `State`，`CrownBattleState`，当前战局；不可空，默认null。
- `Unit`，`CrownUnitState`，技能施放者；不可空，默认null。
- `Target`，`CrownUnitState`，单位目标；条件可空，Self为施法者，SelfCell与默认模式的Instant为null，Enemy/Friendly需要目标，Cell可空，默认null。
- `Cell`，`CrownCell`，效果位置；不可空（值类型），自动施放使用施法者当前格，手选单位或地格使用已选位置；受控召唤的请求格为有中心单元格时的中心格，否则为左下格，回池默认(0,0)。
- `AimArea`，`CrownUnitFootprint?`，已选中的完整侧边区域值；可空，默认null表示非侧边区域，未按地图边界裁切；结算后复制至本次战斗事件，不借用集合，回池归空。
- `Skill`，`CrownSkillCsvData`，当前技能定义；不可空，默认null。
- `Resolved`，`bool`，效果实际生效标记；不可空（值类型），默认false；true与图成功共同允许资源和冷却结算，false表示未生效、不扣费。

- TargetUnitId、ExcludedTargetSourceId，string，可选的单位身份和排除来源。空值不参与匹配，回池清空。
- TargetType，ECrownSkillTarget，施放格目标模式；不可空，默认 Instant。
- MinimumRange，int，应用有效属性修正后的最小距离；不可空，默认零。
- MaximumRange，int，应用有效属性修正后的最大距离；不可空，默认零。
- GridColor，Color，格子提示颜色及透明度；不可空，默认透明。
- Cells，List<CrownCell>，可施放的可见范围格；不可空，默认空集合；受控召唤保存统一记录格，供鼠标、行动与AI直接使用。
- HintCells，List<CrownCell>，悬停位置按配置几何裁切后的地图内区域格；不可空，默认空集合；受控召唤由记录格还原完整占地，提示裁切不代表越界位置可以生成。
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
- ScanPreview，bool，只读查询标记；可空，默认false。施放条件图设置为true，方向查询节点借用true并在finally恢复，通用位移和伤害提交拒绝true；回池清零，不作为跨阶段继承输入。
- FilterAiCells，bool，是否使用查询输出的AI候选名单；可空，默认false，true时AI只选AiCells，false保持原AI选格；回池清零。
- AiCells，List<CrownCell>，本次查询允许AI选取的可见方向；可空（集合始终存在），默认空，FilterAiCells=true时生效，不改变玩家Cells；回池清空。
- RelocationCell，CrownCell?，选中单位位移的权威落点记录格。非位移技能为空，回池清空。落点的记录格沿受控召唤规则还原目标完整占地。

- `SpellCastCount`，int，效果阶段读取的本次多重施法重数，查询阶段为零，回池清零。
- `SpellTarget`，CrownUnitState，当前单重结算指定的存活单位，按槽位更新，回池清空。
- `FriendlySpellTargetCounts`，Dictionary<int,int>，本次技能按单位 ID 记录友方方形策略的选择次数，回池清空。
