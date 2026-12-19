# 通用Task子图总文档

## 1. 通用子图索引
| Task图 | 图类型 | 绑定Context | 作用 |
| --- | --- | --- | --- |
| FrameAnimationSound | BehaviorTree | TaskContextFrameAnimationEvent | 向通用动画音效输出作用域提交一次播放请求。 |
| CrownSkillPreparedAttack | BehaviorTree | TaskContextCrownSkill | 单体伤害前提交可配置的施法者姿态或独立叠层，随后走公共攻击和原表现队列。 |
| CrownAnimationSound | BehaviorTree | TaskContextCrownAnimationEvent | 复用事件 Audio.Key/Audio.Volume，图内声明其他播放选项并提交至业务声音作用域。 |
| CrownPassiveAttributes | BehaviorTree | TaskContextCrownPassive | 从被动黑板注册单位实例属性、按等级重算成长及条件因素，或只读声明来源。 |
| CrownIncomingDamage | BehaviorTree | TaskContextCrownIncomingDamage | 根据攻击来源标签累计本次减伤，供伤害规则及快照估算复用。 |
| CrownProjectileStyle | BehaviorTree | TaskContextCrownAnimationEvent | 根据已结算伤害与动画黑板参数返回带挂点微调的普通或强击投射样式，并按配置重力和稳定随机时间倍率求解端点弹道；不拥有飞行时钟。 |
| CrownShaderFromConfig | BehaviorTree | TaskContextCrownAnimationEvent | 从配置黑板提交解析后的战斗 Shader 参数，供投射物和受击复用。 |
| CrownGlobalIncome | BehaviorTree | TaskContextCrownGlobalIncome | 累计玩家收入增量，可复用于提供相同输入的配置调用处。 |
| CrownVillageIncome | BehaviorTree | TaskContextCrownVillageIncome | 按门槛累计村庄产出倍率。 |
| CrownTechnologyModifier | BehaviorTree | TaskContextCrownModifier | 按种类与单位筛选返回只读修正。 |
| CrownTechnologyApply | BehaviorTree | TaskContextCrownTechnology | 从参数描述或登记永久属性来源，并按技能ID赋予受益单位技能。 |
| AiSharedCommonStrategicPoints | BehaviorTree | TaskContextCrownAi | 发现战略点、关联最近据点与路线并保存完整目录和活动数量。 |
| AiSharedCommonDispatchCandidate | BehaviorTree | TaskContextCrownAi | 当前派遣资格排除防守和医疗使命。 |
| AiSharedCommonMilitaryPressure | BehaviorTree | TaskContextCrownAi | 按原始维护净收支累加推进权重。 |
| AiSharedCommonDevelopmentPressure | BehaviorTree | TaskContextCrownAi | 按相同经济压力调整发展权重。 |
| AiSharedCommonNeutralCaptureDemand | BehaviorTree | TaskContextCrownAi | 按实际已派军力与配置守军倍率计算0/1增援需求，空村至少需要一支实际小队。 |
| AiSharedCommonCaptureSquad | BehaviorTree | TaskContextCrownAi | 保持占领目标直至己方或盟友易主；之后评分选择下一目标。 |
| AiSharedCommonTacticsModifiers | BehaviorTree | TaskContextCrownAi | 按命令权重和局部态势写三项姿态分数。 |
| AiSharedCommonTargetScore | BehaviorTree | TaskContextCrownAi | 按收益、克制、有效盾、疲劳、职责与姿态选敌，零分拒绝。 |
| AiSharedCommonPositionScore | BehaviorTree | TaskContextCrownAi | 单个合法站位的进展、支援、射程和疲劳邻敌评分及Allowed/KeepCurrent。 |
| AiSharedCommonAssemblyExpansion | BehaviorTree | TaskContextCrownAi | 为当前集结队选择或维护临时中立村庄目标，不解除生产绑定。 |
| AiSharedCommonVillagePreference | BehaviorTree | TaskContextCrownAi | 累加邻近中立点奖励和近己方、远敌方主城的敌村奖励。 |
| `CrownAttributeSourceSet` | BehaviorTree | `TaskContextCrownAttributeSourceSet` | 原子替换或撤回限定命名空间的持续属性来源集，不补即时生命和护盾。 |
| CrownAttackGroup | BehaviorTree | TaskContextCrownAttack | 同步结算普通、反击、散射及技能攻击载荷，复用正式伤害与科技回调。 |
| `CrownKillRecovery` | BehaviorTree | `TaskContextCrownBuff` | 整体真实击杀后按参数回复存活主体。 |
| `CrownKillAura` | BehaviorTree | `TaskContextCrownBuff` | 捕获队友并发放即时治疗及下一本人回合基础伤害。 |
| CrownFactionCastCells | BehaviorTree | TaskContextCrownFactionCells | 无施法单位的全局技能查询，可直接施放、选敌军、友军或地格。 |
| CrownSkillCastCells | BehaviorTree | TaskContextCrownSkill | 由独立黑板参数生成范围、目标模式、区域和颜色。 |
| CrownSkillRequireWounded、CrownSkillRequireSpentAction | BehaviorTree | TaskContextCrownSkill | 检查施法者是否受伤或已经用过行动。 |
| CrownSkillFindUnits | BehaviorTree | TaskContextCrownSkill | 按中心、欧氏半径与单位过滤条件查询。 |
| CrownSkillAreaTargets | BehaviorTree | TaskContextCrownSkill | 从既有区域无放回抽取确定目标格。 |
| CrownSkillDirectionalCells | BehaviorTree | TaskContextCrownSkill | 只读生成完整占地四侧配置矩形候选和选中侧区域，裁去界外格。 |
| CrownSkillDirectionalTargets | BehaviorTree | TaskContextCrownSkill | 独立重算四侧配置区域，AllCells按稳定次序去重选取，不耗随机。 |
| CrownSkillChainTargets | BehaviorTree | TaskContextCrownSkill | 只读查询按最低生命比例或最近距离排序的确定性链，按单位Id去重并保留足迹值。 |
| CrownSkillCatapult | BehaviorTree | TaskContextCrownSkill | 保留原 key 的公共技能攻击与治疗效果桥接，不重新抽样。 |
| CrownAttackRangedPhysical | BehaviorTree | TaskContextCrownAttackBuild | 纯构建统一攻击数据，供预览、正式结算与估算复用。 |
| CrownAttackMammothSweep | BehaviorTree | TaskContextCrownAttackBuild | 按攻击者占地确定横扫范围，两端各延伸一格，共用方向动作键和物理攻击构建流程。 |
| CrownAttackMeleePhysical | BehaviorTree | TaskContextCrownAttackBuild | 纯构建统一攻击数据，供预览、正式结算与估算复用。 |
| CrownAttackMagical | BehaviorTree | TaskContextCrownAttackBuild | 纯构建统一攻击数据，供预览、正式结算与估算复用。 |
| CrownAttackHealing | BehaviorTree | TaskContextCrownAttackBuild | 纯构建统一攻击数据，供预览、正式结算与估算复用。 |
| CrownAttackArmorPiercing | BehaviorTree | TaskContextCrownAttackBuild | 构建部分忽略护甲的攻击，并通过独立节点注册加成说明。 |
| AiFrontPositionFactors | BehaviorTree | TaskContextCrownAi | 对全部合法赶路落点，按到反向 B* 基准格的距离累计指数衰减奖励，并保留集结到位偏好；有攻击目标时调用机会因素，疲劳时按相邻敌军扣分。 |
| AiFrontSourceScore | BehaviorTree | TaskContextCrownAi | 目标确定后，按统一单格步兵 G 与兵员位置比较空闲己方前线；同时严格超过最近合法来源的配置倍数及平地步兵 G 换算下限时覆盖为强惩罚分；新提案和筹备迁移共用。 |
| AiFrontProductionSupportScore | BehaviorTree | TaskContextCrownAi | 比较为集结点产兵或不参与生产，累计 G 接近度、前线与已分配因素；新提案及归属变化后的支援复核共用。 |
| AiMayorRecruitScore | BehaviorTree | TaskContextCrownAi | 镇长普通、扩编及应急征兵共用，读取本角色兵种基础分和黄金奖励，不评估通用战斗力或资源性价比。 |
| AiConsulRecruitScore | BehaviorTree | TaskContextCrownAi | 执政官普通、扩编及应急征兵共用；基础与黄金奖励独立配置，持剑民兵可按已观察敌方步兵战力占比获得应对奖励。 |
| AiAttackOpportunityFactors | BehaviorTree | TaskContextCrownAi | 累计无反击、有利交换、主目标期望损耗比例及筹备成员耽误集结推进的有限代价；供选敌、实际攻击落点及赶路后攻击共享。 |
| CrownAnimationActionPresentation | BehaviorTree | TaskContextCrownAnimationEvent | 为普通攻击随机选取候选帧并解析位移和虚影；显式技能姿态固定索引。 |
| CrownAnimationHitPresentation | BehaviorTree | TaskContextCrownAnimationEvent | 为受击主体解析推远与虚影，致死筛选由图条件控制。 |
| CrownChannelAnimation | BehaviorTree | TaskContextCrownChannelAnimation | 持续施法期间按配置间隔轮换模型双姿态，不触发音效或特效。 |
| CrownPassiveMovementModel | BehaviorTree | TaskContextCrownPassive | 监听自身移动表现起止，启用既有模型表配置的移动外观。 |
| CrownAnimationPairedOverlayPresentation | BehaviorTree | TaskContextCrownAnimationEvent | 播放主体特效、互动方前景与底层，分别配置挂点微调、时序和渐隐，底层支持等比例缩放。 |
| CrownAnimationOverlayPresentation | BehaviorTree | TaskContextCrownAnimationEvent | 为角色动作声明独立特效叠层、挂点微调、延迟、速度和透明度。 |
| CrownAnimationAimedOverlayPresentation | BehaviorTree | TaskContextCrownAnimationEvent | 支持挂点微调的定向叠层，复用既有特效节点和时钟。 |
| CrownAnimationImpactFootprint | BehaviorTree | TaskContextCrownAnimationEvent | 目标 Impact 取占地宽高的较小值作为倍率，并启用脚底对齐。 |
| CrownGroundImpactPlacement | BehaviorTree | TaskContextCrownAnimationEvent | 目标 Impact 锚定结算格，并随攻击者朝向镜像。 |
| CrownAnimationAreaOverlayPresentation | BehaviorTree | TaskContextCrownAnimationEvent | 主体持帧与可微调喷口至捕获区域的独立特效，支持末帧渐隐。 |
| AiRepublicTechnologyScore | BehaviorTree | TaskContextCrownAi | 由角色科技优先级、受益及净收入事实评分，供共和国角色研发共用。 |
| AiPriestAfterMarchScore | BehaviorTree | TaskContextCrownAi | 牧师赶路后比较有效治疗与严格超过阈值的补刀机会，保留抽样竞争。 |
| AiStrategicTargetDirectionScore | BehaviorTree | TaskContextCrownAi | 保留候选排除结果，按职责方向、占领驻留、伤势、有效盾和疲劳调整目标分数。 |
| CrownSkillTimedAttributes | BehaviorTree | TaskContextCrownSkill | 将标准临时属性来源施加给自身，并按所属回合配对到期，成功标记Resolved。 |
| CrownSkillCrossCells | BehaviorTree | TaskContextCrownSkill | 只读查询施放格并按 Shape 和 AreaRadius 生成鼠标中心提示区。 |
| CrownAnimationChargePush | BehaviorTree | TaskContextCrownAnimationEvent | 从正式位移事件输出地面后退与可缩放的施放者随行虚影；参数由动画资产注入。 |
| CrownDamageSplash | BehaviorTree | TaskContextCrownBuff | 将借用攻击完成事件的税前伤害按比例施加于主目标周围其他敌军。 |
| CrownSkillAllCells | BehaviorTree | TaskContextCrownSkill | 原顺序去重复制已提供的范围格，不重算几何或抽随机数。 |
| CrownSkillTimedWeaponAttributes | BehaviorTree | TaskContextCrownSkill | 配对登记同期限的普通来源和Weapon前缀筛选来源。 |
| CrownSkillChargeScan | BehaviorTree | TaskContextCrownSkill | 预览与执行共享的平地直线扫描配置，输出Charge前缀距离和碰撞事实，不提交效果。 |
| CrownSkillPounce | BehaviorTree | TaskContextCrownSkill | 从敌方目标推导落点、移动施法者并执行技能攻击。 |
| CrownSkillKillCooldown | BehaviorTree | TaskContextCrownBuff | 按当次技能击杀归属调整已写入的冷却。 |
| CrownSkillShareRecovery | BehaviorTree | TaskContextCrownSkill | 按范围筛选受伤友军，每名受益者独立结算免费恢复。 |
| CrownSkillRefreshAlly | BehaviorTree | TaskContextCrownSkill | 恢复己方非英雄单位已用的移动和攻击机会，保留装填、SP 与冷却。 |
