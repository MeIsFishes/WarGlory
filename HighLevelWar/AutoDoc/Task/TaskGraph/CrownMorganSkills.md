# 摩根技能图集

## 1. 启动入口

技能行经 CrownSkillRules 的选格、目标及实际结算阶段执行。持续动作由 CrownMorganChannelAnimation 采样，魔法屏障由 CrownPassiveDamage 监听技能完成。

## 2. 图与节点

| 图 | 类型与 Context | 职责和节点 |
| --- | --- | --- |
| CrownSkillLifeDrain | BehaviorTree / TaskContextCrownSkill | TaskOnceCrownLifeDrain 只登记权威连接；黑板提供持续结算次数、断链距离、初始汲取量、每次成长所需击杀数和加成上限。 |
| CrownMorganChannelAnimation | BehaviorTree / TaskContextCrownChannelAnimation | 复用 TaskNodeCrownChannelAnimation，每 0.5 秒切换一张持续施法帧。 |
| CrownSkillForestCells | BehaviorTree / TaskContextCrownSkill | TaskOnceCrownSkillCells 选格，TaskOnceCrownSkillForestPropagation 限制树林并返回传播提示格。 |
| CrownSkillForestDamage | BehaviorTree / TaskContextCrownSkill | TaskOnceCrownSkillForestPropagation 在 Resolve 模式重算传播后逐单位提交魔法载荷。 |
| CrownSkillLineCells | BehaviorTree / TaskContextCrownSkill | TaskOnceCrownSkillCells 按 SideRectangle 和技能黑板的 AdjacentLaneDepth 枚举完整占地四边的紧邻格，提示由选中格向外延伸。 |
| CrownSkillLineTargets | BehaviorTree / TaskContextCrownSkill | 从 CastTargetBlackboard 读取与范围查询相同的初值，同形状选格后通过 TaskOnceCrownSkillTargets 的 AllCells 由近及远提交，同一多格单位由攻击结算过滤。 |

每张图的作者文件为对应同名 `.task.setting`，运行产物与编辑器图由 ConvertTaskSetting 生成。图内的查询与提交不跨帧持有上下文。

## 3. 清理与复用

CrownChannelRules 验证目标、距离及存活。死亡结算时 CrownKillGrowth 按技能效果黑板中的 GrowthKey 保存持有者的击杀进度。CrownLifeDrainRules 在每次汲取时读取成长加成，断链撤回对应的属性来源。四项精通由 CrownTechnologyApply 的载荷标签筛选实现。魔法屏障图沿原被动生命周期运行，触发技能身份与被动自身身份在回调中分别保留。
