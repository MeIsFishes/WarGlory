# 英雄成长规则

## 1. 核心数据来源

英雄头像与成长模型独立：CrownUnitCsvData.AvatarKey保存英雄简版全身头像，统一以当前5级正常Idle为参照；CrownHeroCsvData.PortraitKey保存手绘招募身份头像。征募列表和名册读取英雄 PortraitKey。招募页和右侧悬浮详情按候选英雄的有效外形显示普通待机预览。英雄身份、成长、升级与存档关联ID保持原规则。


### 1.1 Component

CrownBattleComponent.State中的CrownUnitState保存等级、经验、升级点和已学集合。预测、AI与表现快照通过CopyProgression深拷贝；单位回池时清理。英雄成长不维护独立UI状态。

招募名额按招募方的在场英雄、阵亡英雄及待部署订单计算，部署时排除本订单的预占。英雄创建时的单位 ID 决定栏位顺序。HeroRecruiter 记录最初招募方，控制权变更仍保留该方名额。旧战局快照缺少招募方字段时，按现存英雄的所属玩家还原栏位。CrownBattleState.Units 持有在场单位，FallenHeroes 持有已离场英雄的完整单位记录，两者互斥。战局快照保存阵亡记录及阵亡时招募方的回合数，读回后用原 ID 恢复名册与报价。

### 1.2 Csv和ScriptableObject配置项

英雄的基础 SP 上限和恢复量分别取自单位表的 SpMax 和 SpRecovery。英雄的 StartWithZeroSp 均关闭，默认生成时在所有属性来源结算后填满 SP。地图预设的 BirthSpMode 仍按显式配置覆盖。拥有成长被动的英雄按英雄之路或技巧娴熟的参数结算等级成长。

格里兹克GRIZZIK关联Goblin_Grizzik。升级 CSV 的 Row 从 0 开始。铁冠王使用配置的两行，同行按 UpgradeIds 顺序排列。其他英雄的 Row 留空，界面按 UpgradeIds 自动排布。GroupId/GroupCapacity同时约束购买、预设和绑定恢复，ComponentId交给正式召唤组合表。升级Attributes响应在已学集合提交后同步技能，首项解锁、后续替换并保留冷却；详见[受控召唤](../summon-control/summon-control.md)。


帝国英雄ROBINHOOD关联Empire_RobinHood，使用独立长弓Primary与佩剑Melee攻击；SkillIds授予robinhood-aim，升级CSV登记耐力、生命比例加伤、净优势加伤、狙击与乱箭授予、对远程优势、受击次数窗口和首次近战反击。五级外观通过等级条件选择，瞄准模型另要求RequiredStatusSkillId；身份胸像独立于等级预览。招募、经验与基础成长复用通用流程，关键入口为CrownHeroRules、CrownAttackProfile与CrownUnitModelRules。

艾略特的初始技能由单位CSV的SkillIds授予战场楷模，技能CSV以Activation=Passive、PassiveTask与PassiveBlackboard配置持久监听；旧战场楷模升级已移除，鼓舞和旌旗犹在无需该前置。艾略特、卡尔、罗宾汉和马丁的 UpgradeIds 均引用 `ELLIOTT-ENDURANCE`。耐力训练通过 Changes 修改当前英雄的生命和移动，购买记录和属性来源各自保存在英雄实例上。体质增强通过Changes修改生命及Regeneration；两者各有独立升级项与图标。

CrownHeroUpgradeCsvData.DisabledUpgradeIds 使用分号分隔升级ID，可一次禁用多项。UpgradesConflict 合并双方声明，使任一方向配置的禁用关系都不受购买顺序影响；目录校验拒绝自身、重复、跨英雄及直接前置冲突。UpgradeProblem、ApplyStartup 和单位绑定恢复均验证已选集合，不能同时保留互斥项。Description 从该关系读取名称，并用本地化模板追加红字，不在每个技能模板维护互斥对象副本。

CrownHeroProgressionData通过Crown数据组加载，配置等级门槛、升级点、经验奖励半径与成本系数；数值成长由技能配置承担。英雄表关联单位、等级外观及肖像、升级ID；CrownHeroUpgradeCsvData配置独立图标、名称和描述、全部前置、点数成本、购买次数与Task响应。

升级和主动技能的描述共用CrownTechnologyText。中英文本地化以命名占位符引用CSV实际效果黑板；Changes.<属性>.Flat、SummonChanges.<属性>.Flat读取属性增量；GrowthChanges.<属性>.Percent读取倍率相对单位倍率的增量，RollRules.Advantage及IncomingRollRules.Disadvantage读取明确的掷值规则，普通参数直接读取同名输入。Amount按原修正配置格式化；百分比由原倍率格式化，不保存第二份数值。固定伤害增益从 DamageMin.Flat 与 DamageMax.Flat 读取上下限。解锁项可以通过 Skill 前缀引用关联技能的攻击、目标、持续和冷却参数。说明保留升级对施放费用的修正，实际施放费用由技能图标显示。

主动技能还可引用SpCost、Cooldown、Cast、Target、Effect各阶段输入、Summon.ConstructionTurns及Summon.Lifetime。Attack.DamageMultiplier读取关联攻击CSV倍率，飞锤解锁说明通过跨技能路径引用同一字段。Skill.<技能ID>.<参数路径>读取另一技能原配置，嵌套CallbackBlackboard仍由统一注入解析器读取。缺失或歧义参数抛出格式错误。正文只包含战斗效果与触发条件，不包含动画、画面和发射时序。

Attack.Build.<参数名>直接读取关联攻击的BuildBlackboard；带前缀的Changes描述沿同一属性声明解析，不维护显示数值副本。狙击缺血阶梯取目标当前生命与最高生命，阶梯先按整数计算，再用普通攻击倍率的取整规则缩放范围。TargetHealthDamagePercent、AdvantageDamage、DodgeAttackRounds与FirstMeleeCounterDamage为默认不生效的标准属性来源通道。

CrownUnitStartupData配置初始等级、当前级经验及升级集合；拒绝非法经验、重复或未知升级、缺少前置和点数超支。普通单位不投射英雄成长。

## 2. 逻辑驱动

### 2.1 System

既有战场System驱动命令队列与表现；成长逻辑随正式战斗结算执行，没有独立成长System。

#### 2.1.1 重要的System顺序依赖

CollectDead 在攻击与反击完成后结算击杀奖励和死亡经验，再将阵亡英雄移交 FallenHeroes，回收普通单位。阵亡结束持续施法、驻留及战场临时效果。技能槽、冷却、已学升级、永久属性来源、个人累积进度与当前 SP 随英雄保留。

### 2.2 StageListener

战场Stage初始化时加载Crown数据与英雄配置；单位创建、卸载和回收沿原战场生命周期执行。

### 2.3 关联Task启动入口

马丁的治疗波通过链式目标规格登记弹射次数、射程、衰减与优先规则。最低当前生命策略只在后续跳选择施法者所属玩家的单位，命中预览与结算共用选取规则和倍率。传送在技能命令的 Target 保存单位 ID，在 Destination 保存独立落点，依照召唤占地规则检查完整足迹。曳光弹的状态节点在攻击后读取已结算命中记录，目标状态在其后续本人回合结束时移除。辩经按实际扣除的 SP 计算返还。近战护佑按战局轮次记录消耗，伤害预览读取同一记录。指引之光、信仰的苦修和信心拷问使用既有 PrerequisiteIds。见[马丁配置索引](../../../Project/Units/republic/rep-martin.md)。

摩根通过 CrownSkillLifeDrain 在权威 Channel 登记单位间连接，CrownLifeDrainRules 在己方回合结束且连接仍然有效时消耗行动，按目标实际生命损失恢复生命。移动、攻击或成功改施其他技能会中断连接。死亡结算事件 DeathsSettled 由 CrownSkillRules 分发，CrownKillGrowth.Settle 读取持有技能的 GrowthKey、GrowthInterval 和 GrowthCap 并累计击杀，按 CrownAttackDeath.IsEnemyKillBy 筛选持有者亲手击杀的敌军，同批按目标去重。永久 Buff LifeDrainProgress 记录计入成长的击杀数，汲取结算和状态说明共用同一加成计算。CrownChannelRules 在位置更新与死亡回收前验证连接和撤回目标属性来源。燃烧术通过共享树林搜索完成预览和按深度伤害；魔法屏障监听 SkillCompleted，精通按攻击载荷标签筛选。见[摩根图集](../../../Task/TaskGraph/CrownMorganSkills.md)。

格奥里的主动法术、射程和多重施法概率由英雄升级表授予。`CrownSkillRules` 统一完成首次目标校验、SP 与行动结算。各法术的即时 Task 图以 `TaskContextCrownSkill` 记录本次重数和当前效果目标，逐重选择目标并结算效果和吉运。`CrownBuffRules` 在回合边界处理眩晕、引燃和嗜血状态，治疗入口处理引燃解除。见[格奥里图集](../../../Task/TaskGraph/CrownGeoriSpells.md)。

嗜血术的友方选目标策略在当前技能上下文内记录各目标被选次数。额外重次在合法候选中优先抽取次数最低的友军，原目标计入次数，上下文回池时清空计数。

格奥里每级的三种法术共用对应的单帧施法姿态。技能效果同步结算并在战斗日志上记录各重目标，`CrownPresentation` 在同一条战斗轨道按固定间隔回放，`CrownBoardController` 叠加各重尚未结束的表现。

引燃的表现快照在弹道到达时接收灼伤，扣血与治疗事件同步更新该快照；眩晕与灼伤的持续表现由单位状态驱动。嗜血术从受术单位的占格推算光环位置，三招沿用战斗轨道的观察者可见性及音效游标。

火焰爆轰的 `FireLight` 受击沿用元素材质的轮廓着色和火花，`CenteredFireBurst` 在同一命中时点叠加中心爆发。战场复用区域表面池绘制目标当前可见占格上的热浪，位置来自命中事件的目标锚格。关键入口为 `CrownBoardController.DrawEventTarget` 和 `CrownBoardController.RenderFireblastCells`。

约翰的普通攻击使用既有破甲构建图，初始技能包含洗礼、英雄之路与英雄坚韧。洗礼沿技能范围与效果图执行，主治疗采用正式治疗载荷，魔法溅射读取实际恢复量并复用区域伤害结算。英雄升级通过原属性来源和单位修正控制治疗、邻域、SP、射程及受疗；原罪通过已学技能在正式普攻命中后设置疲劳。异端审判在具备战场位置的攻击载荷构建阶段加入标准劣势因素，结算、预览和目标估算消费同一因素。主要入口为 `TaskOnceCrownSkillBaptism.OnExecute`、`TaskOnceCrownAttackFatigue.OnExecute` 和 `CrownAttackData.BuildForTarget`。[洗礼图集](../../../Task/TaskGraph/CrownSkillBaptism.md) · [约翰配置索引](../../../Project/Units/empire/imp-john.md)。

英雄升级逐级调用CrownSkillRules.LevelChanged，从已拥有被动的CrownSkillCsvData.LevelChangedTask读取同步入口，绑定TaskContextCrownPassive并复用PassiveBlackboard。英雄之路、技巧娴熟、英雄坚韧与具装甲胄均重算并替换同一skill来源；初始等级走相同PassiveTask构建，恢复后按当前等级重挂，描述不写入。格里兹克、格奥里、马丁、摩根和索菲亚共用技巧娴熟（`morgan-proficiency`）。该被动使用同一入口，将 `Changes.SpMax.Flat` 的固定加成与 `UpgradeChanges.SpMax.Flat` 的逐级加成登记在同一来源中。CrownHeroProgressionData仅保留经验、等级范围与升级点，不再声明属性成长。


CrownHeroUpgradeCsvData.Responses读取CSV的ResponseTargets、TaskKeys与TaskBlackboard。Attributes使用TaskContextCrownTechnology生成限定本单位的属性来源；DeathsSettled使用TaskContextCrownBuff执行个人击杀恢复；UnitModifiers使用TaskContextCrownModifier读取半径、恢复量、召唤寿命和施工费用修正；SummonAttributes向所属塔投射配置来源。通过TaskApi执行，Context均按调用方责任回池。约翰的「信心考验」由 Attributes 登记生命上限，由 UnitModifiers 提供受疗修正，治疗结算按受治疗者查询该修正。

单位被动由CrownSkillRules.Grant按技能Id幂等挂载TaskContextCrownPassive，经TaskApi.AttachTask进入监听图。Buff事件沿既有派发链转发，DeathsSettled在移除死者前转发给存活单位；监听节点用独立TaskContextCrownBuff注入PassiveBlackboard并同步执行效果。技能身份参与保存，监听Context不序列化，复制或读取后在首次事件前重建；单位回池时DetachTask退出、退订并归还Task与Context。被动不参与施放、AI技能候选或SP恢复资格。

被动也可通过CrownPassiveAttributes一次性登记单位属性来源，成功图立即回收，技能去重记录保留；已登记来源随单位保存和复制，重建按skill:身份替换。科技优势使用该方式，原战场楷模的监听图保持独立，不强迫一次性参数创建空监听。Describe模式只返回来源声明，避免只读科技分析改变单位。

hero-road、hero-tenacity与morgan-proficiency的IconKey分别绑定Crown_Skill_HeroRoad、Crown_Skill_HeroTenacity与Crown_Skill_HeroProficiency，使用独立的被动图标资源；参数与等级回调沿原配置。

图标职责按显示对象区分：全部升级项与被动技能使用浅蓝，只有实际主动技能使用深蓝。共享主体的升级与主动技能使用独立IconKey。召唤技能图标沿SummonId关联召唤定义的UnitId，复用对应AvatarKey主体制作独立深蓝版本；不覆盖单位透明头像。

穆萨的技能使用 CrownSkillCsvData 的 CastCellTask 与 EffectTask，均绑定 TaskContextCrownSkill。甘露赐福的 CrownSkillCrossCells 按实例修正后的距离返回全部可选格。CrownSkillShareRecovery 在选定的十字范围内收集伤员，空名单也视为施法成功，由 CrownSkillRules.Execute 统一结算费用、行动和冷却。有伤员时先写入涌泉属性来源，再按受益者分别运行 CrownSkillRestore 并派发技能完成事件。多名受益者的甘露通过 CrownBattleLog.CompleteAreaBurst 组成同一批表现事件。施法动作先播放，分甘返还在本批之后单独播放。预知未来由 CrownSkillCastCells 筛选可恢复行动的单位，CrownSkillRefreshAlly 复核指令资格后调用 RefreshAction，保留装填和技能资源。

甘露赐福按每个目标的实际结果传递涌泉、分甘与前定论标志。TaskContextCrownSkill 回收时清空 HealingPresentation。前定论的致命伤保护由 CrownTemporaryShieldRules.ResolveHpLoss 返回是否生效，避免表现阶段再次查询状态。预知在施法事件中记录避祸，圣战在实际附加疲劳的攻击中记录。封印的先知在魔法攻击免伤事件中记录。表现层只读取战斗事件快照。

### 2.4 调用链路梳理

ReviveHero 命令按阵亡单位 ID 重新核对归属、据点、占地及黄金。CrownHeroRules.Revive 根据本人回合差计算费用，重新绑定属性及期间完成的科技，恢复原单位的生命和常规护盾，在选定落点按已行动状态通知战场。已有消耗型护盾保留剩余额度。再次阵亡会重新记录计费回合。

英雄招募沿既有经济入口结算，CrownHeroRules.RecruitProblem 校验名额及大本营阶段，CrownAttributeRules.ForPlayer 每次返回玩家投影时刷新 CrownUnitStats 的英雄招募报价；CrownEconomyRules.RecruitProblems 与 Recruit、AI 和界面读取同一投影。CSV 黄金保存首名基础值，ValidateCatalog 校验配置一致性；普通折扣不覆盖英雄阶梯报价。

动态伤害攻击图先构建基础与全部优劣势因素，再调用TaskOnceCrownAttackDynamicDamage；生命比例固定加伤、净优势加伤及首次近战反击加伤进入同一攻击载荷，沿原护甲、伤害事件与反击减伤处理。后续连击及依赖生命的击杀概率重新构建；具体目标预览和AI观察估算消费相同属性与生命事实，预览不修改真实单位计数。

受击组计数复用疲劳Buff，近战反击首组消费保存在独立MeleeCounterRounds Buff；组内多击不重复消费，本人回合开始清空。CrownUnitStats只投射计数，不持有单位引用。瞄准效果用普通来源和Weapon前缀来源配对登记，分别约束移动与远程射程/对盾优势；到期同时撤回，模型缓存重新选择。正式模型CSV只改变待机组，其余动作共享本级资产。

威尔塔相关选项在升级CSV及英雄名册内连续排列。火枪和希腊火由 DisabledUpgradeIds 互斥；召唤表默认及备用武器映射选择基础攻击，升级通过SummonAttributes叠加伤害、射程、次数与防御来源，继承记录避免重复叠加，塔在施工完毕时锁定继承结果。完成模型沿现有动作映射引用箭矢、火枪或希腊火的投射物CSV行，模板替换不改写攻击数值；各组合不再复制独立攻击行。原投石升级已从英雄与攻击配置移除。

经验结算捕获死者位置与KillExperience。单位CSV可填写非负整数覆盖值，显式0有效；空值才按基础食物/黄金系数与生产人数均摊计算。显式奖励不随生产人数、招募地点、贡品、实际付款或维护变化。各存活且满足距离条件的英雄独立获取。允许连续升级，满级停止累积。全部固定属性先与基础值相加，再应用Growth、Legacy与Settlement百分比乘区；Growth与Settlement各自将百分比增量相加，常规整数属性最终统一取整，人口最终向下取整。升级只补新增生命/护盾上限差，不重置SP、移动及行动。

飞锤通过攻击CSV的DamageSourceAttackId引用威尔普通攻击；CrownAttackProfile先取得普通攻击的当前投影，再按DamageMultiplier缩放，成长和普通攻击分类增益只计入一次。预览、AI与正式攻击构建继续共用这一投影。

BuyHeroUpgrade经单位命令队列重新校验玩家、控制权、阶段、阻挡、存活、点数、前置及已学集合；来源限定本单位，不登记为军队科技。皮糙肉厚通过普通Shield增量提高可再生护盾上限，购买时按原属性刷新补新增上限差，本人回合开始正常恢复，不使用一次性授盾。

个人击杀奖励仅接受最终存活英雄亲自击杀的敌军，按死者ID去重；治疗沿ApplySingle的再生入口，不递归治疗完成事件，不修改护盾。战场楷模由单位持有的被动Task监听整体死亡结算后执行CrownKillAura，不再从英雄升级事件列表调用；鼓舞与旌旗仍提供同一效果的治疗和范围修正。延迟伤害来源按叠加键、受益者及本人回合保存，同期同名不叠加；到本人回合开始激活、结束移除，移动、后进入范围或迟学强化不追溯。

屹立不倒使用目标侧IncomingRollRules，将骑兵身份与近战攻击标签共同匹配；多标签不重复计算。随机、预览和AI期望使用同一不可变可见防御投影，隐藏后不返回隐藏单位或定义信息。

战场Controller在技能列表为空前刷新英雄栏；升级项沿UiList池与原预加载映射复用，独立加号提交购买，图标悬浮显示说明并预览将锁定项。未学习图标灰度，已学习恢复彩色。描述与属性投影读取同一配置，UI不改权威状态。表现阶段读取旧成长快照，回到可操作阶段后切换当前外观和肖像。

HeroFeedbackMessage只反映观察者所属英雄成长，不暴露隐藏死者；Controller按Revision捕获消息，模态或非可操作阶段取消旧可见消息，尚未展示的结算消息延后显示。隐藏、关闭和重置时清理提示、悬停、回调及目标。

CrownTemporaryShieldRules.Absorb 在护盾消耗后限制前定论的致命生命损失。CrownBuffRules 在来源玩家回合开始时移除保护并复用普通甘露。圣战由 CrownAttackData 在主动命中时消耗。飞沙从实例修正生成相邻弹射，封印的先知使用 MagicalDamageReduction，来源全免时预计与实际伤害均归零。

## 3. 所属GameStage

CrownBattleStage通过既有Crown数据组和战场初始化、结算、UI流程使用英雄成长；离开战场后由框架卸载状态并回收对象。
