# 受控召唤与组合技能

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent.State中CrownUnitState保存技能槽身份、各技能冷却、已学升级与UsedFirstAttackModes；CrownSummonState保存生成者、固定召唤定义、完成状态和到期所属回合。技能槽和首次机会沿单位快照复制与回池清理；不存在UI侧权威副本。

### 1.2 Csv和ScriptableObject配置项

CrownHeroUpgradeCsvData的GroupId/GroupCapacity限定升级组，ComponentId声明组合类型；Row用于布局。CrownSummonRecipeCsvData通过Components无序集合选择SkillId，两槽复用同一目录。技能的SummonId关联CrownSummonCsvData，ControlMode 区分自动行动和受控召唤。InheritLevel 控制等级继承，OwnerState 限定存续形态，SeparationSource 和 SeparatedAttacks 配对声明分离期间主人的武器来源。CrownCompanionRules 负责分离、关联击杀治疗与召回。CanActOnSpawn 默认关闭，仅允许零施工的受控单位开启。铁冠王的所有配方均开启。两种召唤均从 CrownUnitCsvData 读取占地，以技能施放格图和召唤定义的可选 AllowedTerrains 复验完整落点。描述占位符Summon.Hp/Armor/Move/FootprintWidth/FootprintHeight由召唤定义关联的单位读取，升级文案可使用Skill.<技能ID>.Summon.<字段>跨表展示当前值。单位属性、攻击和模型仍由原CSV维护。融合单位与攻击表保存基底及各组件固定增量。召唤生命描述读取单位天生属性投影。食人魔配方通过天生属性被动登记生命倍率及近战和已有远程的伤害倍率，武器伤害按攻击标签筛选，和其他属性修正一起结算并取整。成品技能的 SpCost 决定实际消耗，CastCellBlackboard 的 Range 决定施法距离。技能说明读取 {SpCost}，升级说明通过关联技能读取单独召唤的费用。

## 2. 逻辑驱动

### 2.1 System

CrownBattleSystem驱动正式指令与回合，CrownProjectileSystem驱动表现时钟；CrownProjectileCsvData.TetherKey可选链节资源沿Style与Flight传递，CrownCombatEffectsController复用Prefab预建链节，清屏与回池均清理，CrownCombatEffectsView仅持引用；控制模式不另建驱动循环。

#### 2.1.1 重要的System顺序依赖

效果先重验落点再生成单位，技能入口随后统一提交费用、行动和冷却。CrownSummonRules.Create 按 CanActOnSpawn 决定初始 Acted，SpawnControlled 在记录入场快照前同步设置 Moved。铁冠王的部队保留完整移动力，出场回合计入存续期。本人回合开始先处理到期撤离；Controlled跳过炮塔自动攻击分支，正常移动与攻击守卫允许其操作。

### 2.2 StageListener

沿CrownBattleStage既有初始化与销毁入口，无独立监听器。

### 2.3 关联Task启动入口

英雄Attributes响应选择CrownHeroSummonSkills，绑定TaskContextCrownTechnology，保留原来源声明后根据已提交升级同步技能；Describe只读。主动技能选择CrownSkillCastCells与CrownSkillSummonUnit，分别绑定独立黑板的TaskContextCrownSkill。散兵沿CrownPassiveAttributes登记正式优势属性。

### 2.4 调用链路梳理

升级提交后由组合表替换技能槽，施放时通过正式召唤入口生成固定组合并登记到期状态。关键入口：CrownHeroSummonRules.Synchronize、CrownSummonRules.SpawnControlled、CrownSkillRules.SetActiveSlot。替换保留槽内冷却和顺序；已生成部队保留原配方。即时召唤进入场地时完成，施工召唤在引导结束时完成。两者均在完成时确定从召唤者继承的属性、武器及到期回合。范围与效果共用完整占地校验，覆盖边界、地形、可见性、建筑和单位。

受控召唤位置以CrownSkillAreaRules统一编码：宽高均为奇数时有中心单元格，记录中心格；否则记录左下格。Cells、Context.Cell、行动Destination及AI均使用此记录格，生成末端还原Anchor，不能把记录格直接当单位位置。鼠标以几何中心最近吸附，合法候选提示也放在几何中心，选中区域展开为完整占地格。

范围阶段使用几何中心到施法者占地的横纵距离之和；多格形状的共享边相邻位置有保底，角接触不算，且保底不绕过更大的最小距离限制。中心射程读取本阶段配置，不在空间检查中固定距离。可用性查询扫描正式范围；效果阶段重跑同一范围和空间查询，拒绝已失效的预览。几何入口为CrownSkillAreaRules.RecordedCell/FromRecordedCell/InCastRange，技能入口为CrownSkillRules.CastArea/SnapCastCell，空间检查为CrownSummonRules.PlacementProblem。

首次近战/远程优势由攻击者属性投影声明结构化Factors；正式攻击组完成后消费对应位，治疗与失败请求不消费，多击共用同一组资格。计数不按回合重置。

## 3. 所属GameStage

CrownBattleStage，沿Crown数据组加载配置与正式资源索引；退出战场时回收单位、Task、表现和对象池资源。
