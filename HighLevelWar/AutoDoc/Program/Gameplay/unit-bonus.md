# 单位加成规则

## 1. 核心数据来源

### 1.1 Component

Battle singleton 的 State 保存建筑完成阶段、AssignedBonusUnitId、军队 BonusCapacities 与属性来源。每座建筑只服务一个普通兵种，占用一个来源槽，同兵种不能重复占用相同类别。英雄与召唤物不参与。

### 1.2 Csv和ScriptableObject配置项

CrownUnitCsvData.BonusCapacity 的负值使用按兵种需求等级确定的容量，非负值覆盖；开局冻结至军队。地图 SettlementMenu.BonusKind 标识加成类别，阶段 Effects 规定效果与建造费用。BonusKind=None 沿原据点效果，不进入单位选择。

## 2. 逻辑驱动

### 2.1 System

CrownBattleSystem 执行正式 Construction 或 AssignUnitBonus 命令，建造前选择只保存在 UI，不修改玩法权威状态。CrownAiSystem 对已完成且尚未分配的来源仍使用正式 AssignUnitBonus 命令。

#### 2.1.1 重要的System顺序依赖

建造命令在扣费前完成阶段、资源和目标校验，然后把 AssignedBonusUnitId 与完成阶段一并提交，既有属性来源管线按目标生效。建造当前即时完成，不新增长期在建预留。UI 在 Changed 通知后清理页面和 blocker。

### 2.2 StageListener

当前无独立加成 StageListener。战局变化沿现有 Battle Changed 与 Controller 的 ModelWrapper Show 监听。

### 2.3 关联Task启动入口

CrownSettlementEffectRules.ReplaceBuildingSources 继续通过原 CrownAttributeSourceSet 属性来源入口维护建筑命名空间。来源 UnitId 指向已选兵种，升级替换同一来源，Clear 移除来源并清空目标。生命上限变化沿原属性钳制，不额外治疗；征召费用使用原玩家属性预览与支付。

组合发布校验复用属性结构的未取整基数与乘区，按每座建筑的可达状态及建筑对的固定值与百分比交叉项构造保守上界，避免漏掉跨建筑放大导致的区间反转，不指数枚举所有建筑组合。

所有来源的固定属性增量先与基础值相加，再应用成长、普通倍率与建筑百分比乘区；建筑固定值不在百分比之后另加，人口沿同一顺序最终向下取整。

### 2.4 调用链路梳理

建造前选择通过一条正式命令完成目标绑定与即时建造；关键入口为 CrownUnitBonusRules.RequiresConstructionSelection/CandidateProblem、CrownSettlementConstructionRules.Start、CrownActionRules.Execute。Construction 命令的 RecruitId 保存所选兵种，ConstructionStageId 保存阶段。没有目标、目标锁定或满槽、同类重复、资源不足均在扣费前拒绝。升级保持原目标，重复旧修订命令不再次收费。

容量检查复用现有池化分配流：先假设目标占用本类别与槽位，再确认其他待分配来源仍可分配。已完成但未分配来源保留原补选规则：待选顺序来自地图建筑顺序，正式入口和调度优先处理 AssignUnitBonus，避免其他指令挡住补选。新建加成建筑已在下单时指定目标，完成后不会新增待选弹窗。

攻击加成排除 Healing/Skill 上下文。CrownAttackCsvData.EffectiveTags 在 SkillOnly 时派生 Skill，CrownAttackProfile 沿 DamageSourceAttackId 保留技能上下文，CrownTaskInputs 的白名单与匹配支持同一上下文；其他科技和技能来源按原过滤规则执行。

界面选择、预览与重入说明见[战场界面](../UI/crown-board/crown-board.md)。

## 3. 所属GameStage

BattleStage。BattleLoad 初始化容量，战斗卸载沿现有组件、列表与来源生命周期释放。
