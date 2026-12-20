# Task 节点总文档

## 1. Task节点索引

### 底层Task节点索引

| 节点文档 | 节点类全名 | 节点类型 | 用途分类 | 说明 |
| --- | --- | --- | --- | --- |
| TaskOnceCrownRecruitmentPriceSource.md | HighLevelWar.TaskOnceCrownRecruitmentPriceSource | TaskOnceBase | 招募 | 入伍时按兵种登记具名招募价格来源，离队时注销该单位登记的来源。 |
| TaskOnceCrownSkillAreaEffects.md | HighLevelWar.TaskOnceCrownSkillAreaEffects | TaskOnceBase | 主动技能 | 按施法区域或移动落点筛选单位，可排除中心，对每个单位结算一次物理或真实伤害、治疗、疲劳和限时属性。 |
| TaskOnceCrownPassiveRandomAlly.md | HighLevelWar.TaskOnceCrownPassiveRandomAlly | TaskOnceBase | 战斗被动 | 从周围存活友军中随机选择一个单位，可优先伤员，随后给予治疗或限时属性。按实际选中的友军播放可选的投送表现。 |
| TaskOnceCrownFixedRetaliation.md | HighLevelWar.TaskOnceCrownFixedRetaliation | TaskOnceBase | 战斗响应 | 符合攻击过滤的直接受击可以触发固定反伤，反伤按护甲计算。 |
| TaskOnceCrownSkillUnitSource.md | HighLevelWar.TaskOnceCrownSkillUnitSource | TaskOnceBase | 主动技能 | 添加、替换或撤销施法者的属性来源，支持延至后续己方回合执行。可随技能动作播放摆摊表现。 |
| TaskOnceCrownSkillWeaponLoadout.md | HighLevelWar.TaskOnceCrownSkillWeaponLoadout | TaskOnceBase | 主动技能 | 按单位和指定模型的映射，将模型的攻击组设置为目标单位的独立属性来源。可追加目标单位叠层。 |
| TaskOnceCrownDeathRecovery.md | HighLevelWar.TaskOnceCrownDeathRecovery | TaskOnceBase | 战斗被动 | 从死亡批次筛选范围内死亡或当前监听者的击杀，经技能点通用规则恢复。 |
| TaskOnceCrownDeathPathDamage.md | HighLevelWar.TaskOnceCrownDeathPathDamage | TaskOnceBase | 战斗被动 | 监听当前单位直接击杀，按受击方向逐格提交效果伤害，对各目标去重。 |
| TaskOnceCrownDeathNextAttackBonus.md | HighLevelWar.TaskOnceCrownDeathNextAttackBonus | TaskOnceBase | 战斗被动 | 响应范围内友军击杀，为监听者和存活的击杀者登记最多持续一回合、下次攻击时消耗的可叠加伤害来源。 |
| TaskOnceCrownRollSpellCount.md | HighLevelWar.TaskOnceCrownRollSpellCount | TaskOnceBase | 主动技能 | 自配置上限向下判定已获得的多重施法修正，首个命中即返回并写入 SpellCastCount。 |
| TaskOnceCrownSelectSpellTarget.md | HighLevelWar.TaskOnceCrownSelectSpellTarget | TaskOnceBase | 主动技能 | 首重取原目标。 |
| TaskOnceCrownSpellEffect.md | HighLevelWar.TaskOnceCrownSpellEffect | TaskOnceBase | 主动技能 | 读取当前重的目标，提交施法动作，调用一次标准伤害或状态结算。 |
| TaskOnceCrownSpellFortune.md | HighLevelWar.TaskOnceCrownSpellFortune | TaskOnceBase | 主动技能 | 获得傻人傻福后，每一重独立抽取四个判定。 |
| BbxCommon/TaskNodeWaitForTime.md | BbxCommon.TaskNodeWaitForTime | TaskBase | 流程控制 | 等待指定时长后成功，顺序声明可读取固定等待间隔。 |
| TaskOnceCrownLifeDrain.md | HighLevelWar.TaskOnceCrownLifeDrain | TaskOnceBase | 主动技能 | 同步登记单位间生命汲取。 |
| TaskOnceCrownSkillForestPropagation.md | HighLevelWar.TaskOnceCrownSkillForestPropagation | TaskOnceBase | 主动技能 | 查询连续树林及按最短传播深度提交伤害。 |
| BbxCommon/TaskOnceFrameAnimationSound.md | BbxCommon.TaskOnceFrameAnimationSound | TaskOnceBase | 通用动画音效 | 提交可配置循环、音高及声像的音效请求，由输出作用域持有并停止。 |
| TaskOnceCrownUnitTags.md | HighLevelWar.TaskOnceCrownUnitTags | TaskOnceBase | 单位身份 | 为单位实例登记动态身份标签，可限定召唤定义。 |
| BbxCommon/TaskBtRoot.md | BbxCommon.TaskBtRoot | TaskBase | 流程控制 | 驱动首个子节点。 |
| BbxCommon/TaskNodeSelector.md | BbxCommon.TaskNodeSelector | TaskBase | 流程控制 | 顺序尝试分支并选择首个成功项。 |
| BbxCommon/TaskNodeSequence.md | BbxCommon.TaskNodeSequence | TaskBase | 流程控制 | 顺序执行并要求全部子项成功。 |
| BbxCommon/TaskConditionCompare.md | BbxCommon.TaskConditionCompare | TaskConditionBase | 数值条件 | 比较两个数值，支持相等、不等与大小关系。 |
| BbxCommon/TaskOnceBlackboardNumber.md | BbxCommon.TaskOnceBlackboardNumber | TaskOnceBase | Blackboard | 设置、累加或乘算有限浮点数，支持负值减分。 |
| BbxCommon/TaskOnceRandomInteger.md | BbxCommon.TaskOnceRandomInteger | TaskOnceBase | Blackboard | 在含两端的整数范围随机取值，可排除指定值，写入整数黑板键。 |
| BbxCommon/TaskOnceRandomNumber.md | BbxCommon.TaskOnceRandomNumber | TaskOnceBase | Blackboard | 抽选连续或按步长量化的浮点数并写入黑板。 |
| BbxCommon/TaskNodeLoop.md | BbxCommon.TaskNodeLoop | TaskBase | 流程控制 | 重复执行首个子节点，可发布每轮迭代编号。 |
| BbxCommon/TaskOnceRunImmediate.md | BbxCommon.TaskOnceRunImmediate | TaskOnceBase | 流程控制 | 同步调用共享上下文的有限决策子图。 |

| `BbxCommon/TaskNodeParallel.md` | `BbxCommon.TaskNodeParallel` | `TaskBase` | 流程控制 | 并行执行分支，可跳过进入条件不成立的分支。 |

### 业务Task节点索引

| 节点文档 | 节点类全名 | 节点类型 | 用途分类 | 说明 |
| --- | --- | --- | --- | --- |
| TaskOnceCrownAttackDynamicDamage.md | HighLevelWar.TaskOnceCrownAttackDynamicDamage | TaskOnceBase | 动态伤害构建 | 按目标生命、最终优势和首次近战反击条件构建本击加伤。 |
| TaskCrownPassiveListener.md | HighLevelWar.TaskCrownPassiveListener | TaskBase | 单位被动 | 在单位挂载作用域中持续监听事件并执行参数化同步效果。 |
| TaskOnceCrownPassiveAttributes.md | HighLevelWar.TaskOnceCrownPassiveAttributes | TaskOnceBase | 单位被动 | 一次性登记单位实例属性及按等级重算的成长来源，描述模式只返回来源。 |
| TaskOnceCrownIncomingDamage.md | HighLevelWar.TaskOnceCrownIncomingDamage | TaskOnceBase | 受击响应 | 根据攻击来源标签累计本次减伤，不修改战局。 |
| TaskOnceCrownAiBranch.md | HighLevelWar.TaskOnceCrownAiBranch | TaskOnceBase | AI规划 | 按通用属性尝试一种策略分支。 |
| TaskOnceCrownListenCombatEvent.md | HighLevelWar.TaskOnceCrownListenCombatEvent | TaskOnceBase | 战斗Buff | 在本次同步图内按事件匹配效果图并注入回调黑板。 |
| TaskOnceCrownDispatchCombatEvent.md | HighLevelWar.TaskOnceCrownDispatchCombatEvent | TaskOnceBase | 战斗Buff | 同步派发本次战斗事件，无匹配订阅时直接成功。 |
| TaskOnceCrownBuff.md | HighLevelWar.TaskOnceCrownBuff | TaskOnceBase | 战斗Buff | 按固定或实际武器回合数施加装填，或移除到期装填Buff。 |
| TaskConditionCrownRecruit.md | HighLevelWar.TaskConditionCrownRecruit | TaskConditionBase | AI生产 | 生产阶段、候选身份、数量与整批后比例条件。 |
| TaskOnceCrownRecruitUnit.md | HighLevelWar.TaskOnceCrownRecruitUnit | TaskOnceBase | AI生产 | 经可选资格子树过滤，指定兵种或按资源比较真实需求候选。 |
| TaskOnceCrownUpgrade.md | HighLevelWar.TaskOnceCrownUpgrade | TaskOnceBase | AI生产 | 安全且满足门槛的升级候选。 |
| TaskOnceCrownAssignStrategy.md | HighLevelWar.TaskOnceCrownAssignStrategy | TaskOnceBase | AI战略 | 应用并消费已准备的单位任务。 |
| TaskOnceCrownFindStrategyTarget.md | HighLevelWar.TaskOnceCrownFindStrategyTarget | TaskOnceBase | AI战略 | 搜索目标候选，保持持久任务不变。 |
| TaskConditionCrownStrategy.md | HighLevelWar.TaskConditionCrownStrategy | TaskConditionBase | AI战略 | 判断基地危机、成员职责与锚点、小队阶段和驻防需求。 |
| TaskOnceCrownUnitAction.md | HighLevelWar.TaskOnceCrownUnitAction | TaskOnceBase | 战棋单位AI | 按策略选择技能、攻击、治疗或实际移动，无可用行动时失败。 |
| TaskOnceCrownAttack.md | HighLevelWar.TaskOnceCrownAttack | TaskOnceBase | 战斗结算 | 按条件伤害抽样规则结算一个主动、反击或散射组。 |

| TaskOnceCrownTechnology.md | HighLevelWar.TaskOnceCrownTechnology | TaskOnceBase | 科技属性 | 登记或描述玩家永久来源，并按配置技能ID赋予受益单位技能。 |

| TaskOnceCrownTechnologyEffect.md | HighLevelWar.TaskOnceCrownTechnologyEffect | TaskOnceBase | 科技事件 | 执行死亡收入、治疗溅射、SP恢复、破甲和出生移动及到期。 |

| TaskOnceCrownResource.md | HighLevelWar.TaskOnceCrownResource | TaskOnceBase | AI资源管理 | 发展图调度、事实与预算计算、研发及储蓄候选。 |
| TaskOnceCrownDevelopmentGoal.md | HighLevelWar.TaskOnceCrownDevelopmentGoal | TaskOnceBase | AI发展 | 选择指定发展目标并计算未付前置成本。 |
| TaskOnceCrownDevelopmentWeight.md | HighLevelWar.TaskOnceCrownDevelopmentWeight | TaskOnceBase | AI发展 | 配置目标权重调整及等待回合增长。 |
| TaskConditionCrownDevelopment.md | HighLevelWar.TaskConditionCrownDevelopment | TaskConditionBase | AI发展 | 查询可见情势、军力及权重阈值。 |
| TaskOnceCrownSquadSelection.md | HighLevelWar.TaskOnceCrownSquadSelection | TaskOnceBase | 兼容 | 仅识别旧图，执行返回 Failed。 |
| TaskOnceCrownArmyBudget.md | HighLevelWar.TaskOnceCrownArmyBudget | TaskOnceBase | AI总体战略 | 设置保留已消费金额的回合征兵额度与编成规模。 |
| TaskOnceCrownArmyPosture.md | HighLevelWar.TaskOnceCrownArmyPosture | TaskOnceBase | AI总体战略 | 应用明确选定的全军态势。 |
| TaskOnceCrownMilitaryPlanning.md | HighLevelWar.TaskOnceCrownMilitaryPlanning | TaskOnceBase | AI军事 | 执行显式观察、刷新、编成、命令、姿态或成员调度阶段。 |
| TaskOnceCrownThreatAnalysis.md | HighLevelWar.TaskOnceCrownThreatAnalysis | TaskOnceBase | AI危机 | 显式扫描、观察、标记建筑危机或选择响应总部。 |
| TaskConditionCrownThreat.md | HighLevelWar.TaskConditionCrownThreat | TaskConditionBase | AI危机 | 查询当前建筑已观察的占领、到达和力量事实。 |
| TaskOnceCrownEmergencyResponders.md | HighLevelWar.TaskOnceCrownEmergencyResponders | TaskOnceBase | AI危机 | 先按候选图筛资格，再按地形成本和可配置人数选响应名单。 |
| TaskOnceCrownTaskMaintenance.md | HighLevelWar.TaskOnceCrownTaskMaintenance | TaskOnceBase | AI军事 | 对当前旧任务执行显式维护操作，不选择策略转换。 |
| TaskOnceCrownGarrison.md | HighLevelWar.TaskOnceCrownGarrison | TaskOnceBase | AI军事 | 按名额、类别和距离偏好选择基地驻守候选。 |
| TaskOnceCrownMilitaryObjective.md | HighLevelWar.TaskOnceCrownMilitaryObjective | TaskOnceBase | AI军事 | 选择已定战线、最近可达据点或明确无目标。 |
| TaskOnceCrownDefenseLine.md | HighLevelWar.TaskOnceCrownDefenseLine | TaskOnceBase | AI军事 | 按配置几何、评分与成员职责准备分散防区及前后排槽位。 |
| TaskOnceCrownFrontCandidates.md | HighLevelWar.TaskOnceCrownFrontCandidates | TaskOnceBase | AI战线 | 收集可达路线、地形、据点及可见军力事实。 |
| TaskOnceCrownFrontScore.md | HighLevelWar.TaskOnceCrownFrontScore | TaskOnceBase | AI战线 | 按可配置指标权重累加候选评分。 |
| TaskOnceCrownSelectFronts.md | HighLevelWar.TaskOnceCrownSelectFronts | TaskOnceBase | AI战线 | 选择战线并按重合度与支点距离鼓励分散。 |
| TaskOnceCrownUnitFlag.md | HighLevelWar.TaskOnceCrownUnitFlag | TaskOnceBase | 标签效果 | 累加单位标签派生能力标志。 |
| TaskOnceCrownVillageIncome.md | HighLevelWar.TaskOnceCrownVillageIncome | TaskOnceBase | 村庄经济 | 按已完成科技的繁荣门槛修正本次两种资源产出。 |
| TaskOnceCrownPermanentVillageIncome.md | HighLevelWar.TaskOnceCrownPermanentVillageIncome | TaskOnceBase | 持久经济 | 为玩家按稳定来源登记普通据点持久收益修正。 |

| TaskOnceCrownGlobalIncome.md | HighLevelWar.TaskOnceCrownGlobalIncome | TaskOnceBase | 玩家经济 | 累计本次全局粮金收入。 |
| [TaskOnceCrownHitStatus](TaskOnceCrownHitStatus.md) | HighLevelWar.TaskOnceCrownHitStatus | TaskOnceBase | 命中状态 | 登记附伤和眩晕，并处理命中流血和双向施毒。 |
| [TaskOnceCrownAttackLifesteal](TaskOnceCrownAttackLifesteal.md) | HighLevelWar.TaskOnceCrownAttackLifesteal | TaskOnceBase | 攻击恢复 | 将指定攻击实际造成的伤害按比例转为自疗。 |
| TaskOnceCrownModifier.md | HighLevelWar.TaskOnceCrownModifier | TaskOnceBase | 修正查询 | 筛选目标并返回只读参数。 |

| TaskConditionCrownUnitTags.md | HighLevelWar.TaskConditionCrownUnitTags | TaskConditionBase | 单位标签 | 只读指定参与方的任意/全部标签匹配。 |
| TaskOnceCrownProjectileStyle.md | HighLevelWar.TaskOnceCrownProjectileStyle | TaskOnceBase | 动画投射物 | 按投射物ID读取独立配置表并提交完整样式，叠加挂点微调后按端点与重力求解弹道。 |
| TaskOnceCrownShader.md | HighLevelWar.TaskOnceCrownShader | TaskOnceBase | 战斗特效 | 读取字符串并提交着色器材质、形态和时长配置。 |
| TaskOnceCrownSquadFront.md | HighLevelWar.TaskOnceCrownSquadFront | TaskOnceBase | AI战线 | 重置、评分并选择当前小队的战线。 |
| TaskConditionCrownSquadSituation.md | HighLevelWar.TaskConditionCrownSquadSituation | TaskConditionBase | AI小队 | 判断使命、存活成员职责、健康、受压与掩护容量。 |
| TaskOnceCrownSquadTarget.md | HighLevelWar.TaskOnceCrownSquadTarget | TaskOnceBase | AI小队 | 搜索可见敌人或友军候选。 |
| TaskOnceCrownSquadOrder.md | HighLevelWar.TaskOnceCrownSquadOrder | TaskOnceBase | AI小队 | 提交小队命令及目标来源。 |
| TaskConditionCrownMilitaryTarget.md | HighLevelWar.TaskConditionCrownMilitaryTarget | TaskConditionBase | AI军事 | 在独立候选作用域查询职责、健康、身份和距离事实。 |
| TaskOnceCrownMilitaryTargetScore.md | HighLevelWar.TaskOnceCrownMilitaryTargetScore | TaskOnceBase | AI军事 | 累加可见候选指标与配置权重，供目标搜索稳定排序。 |

| TaskOnceCrownDispatchFronts.md | HighLevelWar.TaskOnceCrownDispatchFronts | TaskOnceBase | AI战略 | 依战略点优先级派遣距离最近的合格小队。 |

| TaskOnceCrownMobilization.md | HighLevelWar.TaskOnceCrownMobilization | TaskOnceBase | 兼容 | 仅识别旧图，执行返回 Failed。 |

| `TaskOnceCrownAiPlan.md` | `HighLevelWar.TaskOnceCrownAiPlan` | `TaskOnceBase` | AI | 运行独立战略支点规划并输出一个普通行动。 |
| `TaskOnceCrownAttributeSourceSet.md` | `HighLevelWar.TaskOnceCrownAttributeSourceSet` | `TaskOnceBase` | 属性来源 | 原子替换限定命名空间的来源集，空集合撤回且不补生命护盾。 |
| TaskOnceCrownSkillAttack.md | HighLevelWar.TaskOnceCrownSkillAttack | TaskOnceBase | 技能效果 | 将既定目标交给共享攻击或治疗结算并派发技能局部死亡回调。 |
| TaskOnceCrownSkillAnimation.md | HighLevelWar.TaskOnceCrownSkillAnimation | TaskOnceBase | 技能表现 | 复核资格后提交施法者姿态或独立叠层事件。 |
| TaskOnceCrownSkillFreezeHits.md | HighLevelWar.TaskOnceCrownSkillFreezeHits | TaskOnceBase | 技能效果 | 为本次真实命中的存活敌人去重附加标准冰冻。 |
| TaskOnceCrownSkillRemoveBuff.md | HighLevelWar.TaskOnceCrownSkillRemoveBuff | TaskOnceBase | 技能效果 | 移除指定Buff及其关联临时属性，实际移除才标记生效并请求配置动画。 |
| `TaskOnceCrownKillReward.md` | `HighLevelWar.TaskOnceCrownKillReward` | `TaskOnceBase` | 击杀奖励 | 按击杀归属或死亡范围筛选后发放本人回复或队友即时治疗与延期基础伤害。 |
| TaskOnceCrownModelFacts.md | HighLevelWar.TaskOnceCrownModelFacts | TaskOnceBase | 模型条件 | 读取等级、科技、升级及施工状态，不改游戏状态。 |
| TaskOnceCrownSummon.md | HighLevelWar.TaskOnceCrownSummon | TaskOnceBase | 持续施工 | 同步登记或取消施工，持久状态由单位拥有。 |
| TaskOnceCrownSummonTarget.md | HighLevelWar.TaskOnceCrownSummonTarget | TaskOnceBase | 召唤行为 | 在可见合法敌人中等概率选目标。 |
| TaskOnceCrownSummonAttack.md | HighLevelWar.TaskOnceCrownSummonAttack | TaskOnceBase | 召唤行为 | 将选定目标交给正式攻击结算。 |

| TaskOnceCrownFactionTerrain.md | HighLevelWar.TaskOnceCrownFactionTerrain | TaskOnceBase | 玩家效果 | 设置或撤销施放玩家的地形外观，可在过渡期间锁定单位操作。 |
| TaskOnceCrownFactionModelState.md | HighLevelWar.TaskOnceCrownFactionModelState | TaskOnceBase | 玩家效果 | 在阵营能力上下文设置玩家级模型条件，刷新单位模型和属性，切换最大生命时保留已损生命。 |
| TaskOnceCrownFactionSettlementIncome.md | HighLevelWar.TaskOnceCrownFactionSettlementIncome | TaskOnceBase | 玩家效果 | 设置玩家据点产出抑制状态，供结算和预算共用。 |
| TaskOnceCrownFactionFatigue.md | HighLevelWar.TaskOnceCrownFactionFatigue | TaskOnceBase | 玩家效果 | 对指定单位、落点占用者或己方全军施加疲劳。 |
| TaskOnceCrownFactionCleanUnitSources.md | HighLevelWar.TaskOnceCrownFactionCleanUnitSources | TaskOnceBase | 玩家效果 | 撤销当前玩家单位持有的指定属性和状态来源。 |
| TaskOnceCrownFactionCells.md | HighLevelWar.TaskOnceCrownFactionCells | TaskOnceBase | 技能查询 | 按玩家关系和地格边界生成全局技能候选目标。 |
| TaskOnceCrownSkillCells.md | HighLevelWar.TaskOnceCrownSkillCells | TaskOnceBase | 技能查询 | 只读查询技能施放范围、方形或正交距离提示区域与颜色。 |
| TaskOnceCrownSkillTargets.md | HighLevelWar.TaskOnceCrownSkillTargets | TaskOnceBase | 技能选取 | 抽取目标格或构建含可选交替帧的有限姿态声明。 |
| TaskOnceCrownSkillChainTargets.md | HighLevelWar.TaskOnceCrownSkillChainTargets | TaskOnceBase | 技能选取 | 只读生成确定性单位链规格、Id顺序和命中足迹值。 |
| TaskOnceCrownAttackBuild.md | HighLevelWar.TaskOnceCrownAttackBuild | TaskOnceBase | 攻击数据 | 构建攻击数值，合并图配置和属性破甲比例，不消耗战斗随机数或修改盾血。 |
| TaskOnceCrownAttackFactor.md | HighLevelWar.TaskOnceCrownAttackFactor | TaskOnceBase | 攻击数据 | 向攻击数据追加条件优势或劣势及其本地化键。 |
| TaskOnceCrownAttackSourceFactors.md | HighLevelWar.TaskOnceCrownAttackSourceFactors | TaskOnceBase | 攻击数据 | 透传攻防来源的条件优势/劣势、生命阈值及背后声明，保存来源ID与科技、升级或技能名称键。 |

| TaskOnceCrownAttackExplanation.md | HighLevelWar.TaskOnceCrownAttackExplanation | TaskOnceBase | 攻击说明 | 仅注册本地化说明与加成、减成或中性颜色，不修改攻击计算。 |
| TaskOnceCrownSkillRestore.md | HighLevelWar.TaskOnceCrownSkillRestore | TaskOnceBase | 战斗技能 | 恢复自身生命或已经消耗的行动，支持给甘露附加独立受疗表现。 |
| TaskOnceCrownRequireWounded.md | HighLevelWar.TaskOnceCrownRequireWounded | TaskOnceBase | 战斗技能 | 检查施法者存活且当前生命值低于有效上限，满足时成功，其余情况失败。 |
| TaskOnceCrownRequireSpentAction.md | HighLevelWar.TaskOnceCrownRequireSpentAction | TaskOnceBase | 战斗技能 | 检查施法者本回合是否已经移动、消耗移动点或使用攻击行动，满足任一条件即成功。 |
| TaskOnceCrownFindUnits.md | HighLevelWar.TaskOnceCrownFindUnits | TaskOnceBase | 战斗技能 | 检索欧氏半径内的存活单位，按候选占地离中心最近的单元格计算距离。 |
| TaskOnceCrownDamageCritical.md | HighLevelWar.TaskOnceCrownDamageCritical | TaskOnceBase | 战斗技能 | 在本次护甲及减伤后的准备阶段独立判定暴击，修改同一事件伤害和强化显示，不产生第二次命中。 |
| TaskOnceCrownRetainHealth.md | HighLevelWar.TaskOnceCrownRetainHealth | TaskOnceBase | 战斗技能 | 目标即将受到致死净损失时，按监听技能的就绪回合限制损失并消费实例冷却。 |
| TaskOnceCrownQueueImpact.md | HighLevelWar.TaskOnceCrownQueueImpact | TaskOnceBase | 战斗技能 | 命中效果实际触发时，把表现图登记到本次命中记录。 |
| TaskOnceCrownDamageShield.md | HighLevelWar.TaskOnceCrownDamageShield | TaskOnceBase | 战斗技能 | 合法攻击命中或存活受损且低于生命比例时获得临时盾，触发冷却保存在拥有者技能实例。 |

| TaskOnceCrownDelayedArea.md | HighLevelWar.TaskOnceCrownDelayedArea | TaskOnceBase | 技能效果 | 同步预览或提交可注入的延迟区域。 |

| TaskOnceCrownOperationCandidates.md | HighLevelWar.TaskOnceCrownOperationCandidates | TaskOnceBase | 战线规划 | 根据策略评分图生成尚未提交的多目标与多路线提案。 |
| TaskOnceCrownCommitOperation.md | HighLevelWar.TaskOnceCrownCommitOperation | TaskOnceBase | 战线规划 | 复核并原子提交军事提案和独立规划随机记忆。 |
| TaskOnceCrownAnimationFrame.md | HighLevelWar.TaskOnceCrownAnimationFrame | TaskOnceBase | 角色程序表现 | 同步提交主体候选帧索引及本击/末击保持时间，校验范围与唯一输出。 |
| TaskOnceCrownAnimationMotion.md | HighLevelWar.TaskOnceCrownAnimationMotion | TaskOnceBase | 角色程序表现 | 同步提交方向、距离、时钟、缓动与结束行为可配置的视觉位移。 |
| TaskOnceCrownAnimationEcho.md | HighLevelWar.TaskOnceCrownAnimationEcho | TaskOnceBase | 角色程序表现 | 同步提交独立比例、透明度、延迟、时长和缓动的虚影。 |
| TaskNodeCrownChannelAnimation.md | HighLevelWar.TaskNodeCrownChannelAnimation | TaskBase | 持续施法表现 | 单帧保持、多帧按配置间隔轮换，保持循环相位，无音效或特效。 |
| TaskCrownMovementModel.md | HighLevelWar.TaskCrownMovementModel | TaskBase | 移动外观表现 | 监听自身移动起止，启用配置移动模型，结束或卸载撤回输出。 |
| TaskOnceCrownAnimationOverlay.md | HighLevelWar.TaskOnceCrownAnimationOverlay | TaskOnceBase | 独立特效表现 | 同步提交主体或互动方特效、挂点微调、延迟、速度、透明度、末帧渐隐和喷口至区域布局。 |
| TaskOnceCrownImpactFootprintScale.md | HighLevelWar.TaskOnceCrownImpactFootprintScale | TaskOnceBase | 目标命中特效 | 按附着单位占地短边提交等比缩放与脚底定位样式。 |
| TaskOnceCrownGroundImpactPlacement.md | HighLevelWar.TaskOnceCrownGroundImpactPlacement | TaskOnceBase | 目标命中特效 | 提交命中格内偏移和射击朝向镜像。 |
| TaskOnceCrownSkillKnighthood.md | HighLevelWar.TaskOnceCrownSkillKnighthood | TaskOnceBase | 授勋 | 为合法友方骑兵登记持续授勋来源。 |
| TaskOnceCrownSkillTimedAttributes.md | HighLevelWar.TaskOnceCrownSkillTimedAttributes | TaskOnceBase | 主动限时属性 | 为自身、命中单位或选定友军登记限时属性、施法者和图标并按配置到期。 |
| TaskOnceCrownPrayer.md | HighLevelWar.TaskOnceCrownPrayer | TaskOnceBase | 持续治疗 | 同步登记友方单体祷告，跨回合由单位Channel维护。 |
| [TaskOnceCrownSkillHornCells](TaskOnceCrownSkillHornCells.md) | HighLevelWar.TaskOnceCrownSkillHornCells | TaskOnceBase | 技能查询 | 只读抓取区与完整轴对称落点。 |
| [TaskOnceCrownSkillContactCharge](TaskOnceCrownSkillContactCharge.md) | HighLevelWar.TaskOnceCrownSkillContactCharge | TaskOnceBase | 技能效果 | 沿正交路线提交冲锋和接触交锋。 |
| [TaskOnceCrownSkillHornToss](TaskOnceCrownSkillHornToss.md) | HighLevelWar.TaskOnceCrownSkillHornToss | TaskOnceBase | 技能效果 | 重验后提交强制位移与一次冲击。 |
| TaskOnceCrownScan.md | HighLevelWar.TaskOnceCrownScan | TaskOnceBase | 路线扫描 | 按可配置地形、单位标签、队伍条件扫描并输出距离和命中事实。 |
| TaskOnceCrownScanDirections.md | HighLevelWar.TaskOnceCrownScanDirections | TaskOnceBase | 技能查询 | 四向候选调用共享扫描子图并生成提示及AI候选。 |
| TaskOnceCrownSkillMove.md | HighLevelWar.TaskOnceCrownSkillMove | TaskOnceBase | 技能效果 | 复验占位并提交位移、正式动画及可选黑板数值快照。 |
| TaskOnceCrownSkillDamage.md | HighLevelWar.TaskOnceCrownSkillDamage | TaskOnceBase | 技能效果 | 验证或提交载荷命中、抽样及固定伤害并输出结果。 |
| TaskOnceCrownAnimationDisplacement.md | HighLevelWar.TaskOnceCrownAnimationDisplacement | TaskOnceBase | 位移表现 | 从已提交事件输出延迟、缓动与弧高。 |
| TaskOnceCrownAnimationFollowEcho.md | HighLevelWar.TaskOnceCrownAnimationFollowEcho | TaskOnceBase | 虚影表现 | 施放者姿态虚影随交互方位移，按配置缩放并渐隐。 |
| TaskOnceCrownDamageSplash.md | HighLevelWar.TaskOnceCrownDamageSplash | TaskOnceBase | 伤害结算 | 按主击减伤前的伤害结算横扫、贯穿、霰弹扩散与连环爆炸。支持按攻击 ID 筛选、按主目标朝向选择背后格和允许友伤。副目标归入原攻击组去重。 |

| TaskOnceCrownHeroSummonSkills.md | HighLevelWar.TaskOnceCrownHeroSummonSkills | TaskOnceBase | 召唤 | 根据本单位已学升级按组匹配召唤组合，并通过正式技能槽入口幂等替换。 |
| TaskOnceCrownSummonUnit.md | HighLevelWar.TaskOnceCrownSummonUnit | TaskOnceBase | 召唤 | 读取技能的零工期受控或自动召唤定义，完整复查目标占地并调用正式生成入口，登记到期回收和表现事件；实际生成成功才设置Resolved。 |
| TaskOnceCrownSkillBaptism.md | HighLevelWar.TaskOnceCrownSkillBaptism | TaskOnceBase | 技能效果 | 按实际主治疗量结算邻域魔法溅射，并配置溅射受击的播放方式。 |
| TaskOnceCrownAttackFatigue.md | HighLevelWar.TaskOnceCrownAttackFatigue | TaskOnceBase | 疲劳 | 指定普通攻击命中时立即触发既有疲劳。 |
| TaskOnceCrownSkillRelocate.md | HighLevelWar.TaskOnceCrownSkillRelocate | TaskOnce | 单位技能 | 提交选中友军的合法位移与可选治疗。 |
| TaskOnceCrownSkillDrainSp.md | HighLevelWar.TaskOnceCrownSkillDrainSp | TaskOnce | 单位技能 | 扣减目标 SP 并返还施法者。 |

| TaskOnceCrownSkillAreaBarrier.md | HighLevelWar.TaskOnceCrownSkillAreaBarrier | TaskOnce | 单位技能 | 为范围友军施加护盾及疆域治疗。 |
| TaskOnceCrownAdjacentLanding.md | HighLevelWar.TaskOnceCrownAdjacentLanding | TaskOnceBase | 技能结算 | 为飞行单位选择距出发点最近的合法敌军相邻空位，按行列顺序打破平局。 |
| TaskOnceCrownSkillKillCooldown.md | HighLevelWar.TaskOnceCrownSkillKillCooldown | TaskOnceBase | 技能结算 | 指定技能完成并写入冷却后，检查本次死亡记录。 |
| TaskOnceCrownSkillShareRecovery.md | HighLevelWar.TaskOnceCrownSkillShareRecovery | TaskOnceBase | 单位技能 | 区域内受伤友军逐人结算免费恢复并同步播放甘露，区域内无伤员也能施放。 |
| TaskOnceCrownSkillRefreshAlly.md | HighLevelWar.TaskOnceCrownSkillRefreshAlly | TaskOnceBase | 单位技能 | 恢复己方非英雄单位已用的移动和攻击机会，保留装填、SP 与冷却。 |
