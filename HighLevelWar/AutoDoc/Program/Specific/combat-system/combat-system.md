# 战斗规则与对局状态

配置nD 
MP-MnL`（征召农兵，英文Peasant）由生产通过CrownFactionCsvData.Unitnds关联，按等级及表内顺序排序；角色An另受限定生产清位约束。兵种属性与费用读取配置。

动画参数直接维护在 CrownAnimationData 资产中，声音由帧事件 Task 及黑板参数配置。通用图片导入和精度处理由 CrownAnimationResolutionAssets 承担；Editor 正向规则烟测由 CrownRulesVerification.Run 执行。



## 1. 核心数据来源

CrownUnitCsvData.csv 的 Supply 严格按整数读取，拒绝小数配置；ICrownUnitStats.Supply 与 ECrownAttribute.Supply 的基础值和固定加值均以整个人口为单位。科技 Changes 使用该属性，最终合并 Legacy/Growth/Settlement 修正后向下取整一次并限制为非负整数，不套用战斗整数属性的最小变化规则。ProductionCount 仍由通用属性系统决定，招募订单快照保存 ProductionTotal/ProductionRemaining；补给统计存活单位与本人订单剩余人数，产出时将预占转为存活占用，取消和死亡自然释放。粮金造价仍按一次订单扣除。公民义务通过固定 Supply 减值作用于民兵，募兵制通过 Supply 倍率作用于筛选通过的部队。募兵制与职业军人通过同一单位筛选排除 Militia、Construct、Hero 或 Summon，筛选包含被动技能与创建流程赋予的标签；供给只修正步兵 Food/Gold 倍率，不再修改 Supply。英雄使用 CrownHeroRules 的固定人口，召唤物沿原规则保持零人口。CrownEconomyRules.SupplyUsed/SupplyCapacity 统一汇总整数，SupplyText 负责无小数显示。AI 前线 MinimumReserveSupply/MaximumReserveSupply 也使用整个人口，重复投入惩罚按新单位同步换算。

当前队伍关系由CrownTeamRules集中提供，Team与Faction/ColorRgb相互独立。控制与经济仍按Owner；中立位位不归任何友军队伍。
### 1.1 Component

战局用 `CrownBattleComponent.UnitEntities` 按单位 ID 索引战场实体。`CrownPlayerEntities.Initialize` 为场上单位（含中立单位）挂载 `CrownUnitBuffComponent`，生成与离场经 `UpdateUnits` 维护。死亡先移出玩家名册，移出战场时销毁实体，战局释放时统一清理。组件通过只读接口访问 `CrownUnitState.Buffs` 的同一行，回收时解除引用。推演单位与演出快照使用各自的副本。

`CrownArmyState.Progression.AttributeCache` 按玩家与兵种复用 `CrownUnitStats`，战场实例通过 `CrownUnitState.Attributes/AttributesReady` 保存含个人修正的投影。`CrownAttribute.Value` 在修正列表为空且额外倍率为单位倍率时直接按基础值和最低值返回。普通取整的零基础值按最低值处理，向下取整仍比较下限。其他查询缓存最终整数结果，查询键包含最低值、额外倍率、有效基础值、攻击标签及向下取整模式；相同条件复用结果，不再重复遍历修正。首个查询直接使用属性内字段，额外条件保存在有容量上限的数组中。属性内部遍历原修正列表，外部调用仍通过只读集合访问。

最终值缓存按基础值、下限、倍率、攻击标签和舍入方式匹配。标签使用整数编码，空选择器与零标签分开。首个查询值单独保存，另外最多缓存 16 组查询，未命中时按原公式计算。通过属性包装器改动基础值或修改修正列表时清除缓存。按行复制基础值时，无修正的属性按实际基础值匹配已有查询结果。修正列表只读暴露，写入集中在属性内部。科技、Buff、成长和建筑修正继续沿原属性重建入口应用，重建、快照复制及单位回池沿用相同的分层计算、舍入和攻击分类条件。地形与建筑位置等查询外部情境继续由原规则结算。关键入口：`CrownAttribute.Value`、`CrownUnitStats.CopyFrom`、`CrownAttributeRules.ForUnit`。

`CrownUnitStats` 按 `ECrownAttribute` 存放连续基础值。无修正的直接读取走整数分支，添加修正或读取明细时按需创建共享该值的 `CrownAttribute`。实例复制按行复制基础值，修正列表各自持有。疲劳、近战反击轮数和下一击魔法化从 Buff 列表一次读取。更新这些状态、绑定投影或回收时清除派生记录，列表长度变化也会触发重读。已绑定单位的占地查询直接读取尺寸。

`CrownBattleState.UnitById` 按实例 ID 索引单位列表序号，命中时校验当前 ID。单位增删使索引失效，首次查询按当前列表重建，超出数组范围的稀疏 ID 回查原列表。`CrownBattleOccupancy` 按列表序号保存占地矩形，格位记录序号加一，重叠格回查原序。移动、出生、死亡和移除在通知前使占用失效。索引和派生记录不写入存档。

普通游戏和独立模拟器共用 `CrownUnitTable`。生命与护盾、位置与朝向、行动状态分别按战场单位顺序紧凑排列，基础属性和修正对象索引按行连续存放。单位列表保留实例引用，供技能、策略和规则上下文使用。出生和归队经 `CrownBattleState.AddUnit` 绑定行，离场经 `RemoveUnitAt` 按原顺序前移后续行并重绑属性。预览、演出副本和离场英雄独立持有数据。

在场单位的 Buff 按单位行存放，攻击数值按同时持有的攻击数据对象分配槽位，攻击修正和说明按同一槽位读取。缓冲区扩容时保留各行内容，攻击数据回池时释放槽位，战场回收时清空持有的引用。

`JsonUtility` 写出单位时，`CrownUnitState` 将在场数值和 Buff 复制到原字段名对应的快照，保留原有 JSON 结构。读入时按单位列表顺序重建战场表，离场英雄保留独立数据。表引用、行号及派生属性缓存不写入快照，运行时属性按原有规则重新绑定。

`CrownBoardRules.FillReachable` 在池化工作区内按格序号维护距离和待访问顺序。AI 使用 `ReachableCells` 枚举首次发现的坐标，结束查询后回收工作区。需要字典的界面和规则调用方通过 `ReachableCosts` 取得独立结果。`MarchPositions` 对同一单位、同一棋盘的一批候选落点共用 B* 阻挡数组，每格分别标记不可停留与不可通过。每次查询独立设置保留格、目标和搜索标记，重算通道路径后再次校验路径。

`CrownArmyState.Economy.Resources` 是每玩家独立的 `ListenableVariable<CrownResourceTotals>`，保存粮食、金币、整数人口占用/上限以及下回合收入、维修和期末库存预测。既有 Food/Gold 字段仍是运行时余额权威，通知值由真实战局生成，不从演出知识快照生成。派生资源在每次战局初始化后重建。人口汇总使用宽整数中间值并检查转为 int 的范围。

资源快照由库存、供给和收支预估的变动触发。命令成功本身不触发重算。复合操作通过 `Batch` 合并变动，最外层结束时只对快照值有变化的玩家发送 Dirty。初始化入口为 `CrownResourceRules.Initialize`，发布入口为 `CrownResourceRules.Changed`，界面监听入口为 `CrownBoardController.InitListeners`。单位生成、死亡、归属、人口修正、技能扣费、击杀奖励、订单、建筑及科技结算会影响资源。有据点时，移动、受伤、治疗和延迟区域变化还会影响维修或村庄预估。无据点时跳过维修预测，仍结算收入、人口和维护费。稳定状态的人口与预测查询读取缓存，事务中规则验证仍读取当前真实状态，避免用旧缓存校验招募。单纯演出推进不重算资源；本地玩家或观战对象变化由 ResourceObserver 通知换绑。战斗回收时使每玩家资源变量与观察者变量失效，单位回池清空经济归属引用。

`CrownArmyState.Info.Identity` 是战斗入口创建的名称、头像资源键、队伍、颜色与玩家槽位快照。`CrownBattleComponent.AnnouncedTurnPlayer/AnnouncedOwnTurn` 仅记录表现确认，`TurnBannerPending` 比较当前己方回合，终局自动解除；不改变回合规则或新增战斗阶段。UiBlockers继续暂缓指令；TurnBannerUiBlockers记录横幅份额，MapNavigationBlocked只把其他UI份额视为镜头阻挡，Component回收清零。

`CrownUnitState.Channel/Summon` 保存跨回合施工与召唤实例，使用SerializeReference保留空状态。Channel记录来源定义、目标单位、原点和完成己方回合；Summon记录施法者、完成/到期/最近行动回合、攻击Id、寿命增量及已继承升级。HeroRules.CopyProgression同步复制到预测与表现快照，回池清空。`GrantedShieldRemaining/Capacity`保留一次性护盾的状态支持，伤害扣除剩余量；当前皮糙肉厚沿普通Shield属性来源提高可再生上限，不使用一次性授盾。购买时由既有属性刷新补上新增上限差，回合开始恢复至新上限。
`CrownBattleComponent` 持有对局聚合状态、玩家 Entity 索引、全局逐格玩家疆域、指令队列、变化通知、页面输入锁与表现游标。玩家数据按 `CrownArmyState.Info/Economy/Progression/Ai` 分组，与每个启用玩家 Entity 的对应组件共享记录；单位和个人疆域分挂独立组件。详见[玩家实体与疆域](../../Gameplay/player-territory/player-territory.md)。位位以Moved记录当回合是否已移动、Acted记录行动是否结束，两者参与表现快照复制和回池清理。位位通过项目 `ObjectPool<CrownUnitState>` 分配，死亡和Stage卸载时回收。表现使用独立池化单位快照，按已提交事件逐击更新；页面不持有权威状态。
### 1.2 Csv和ScriptableObject配置项

阵营表的 `GlobalSkillIds` 按分号分隔并保持顺序，留空表示无全局技能。每个 ID 指向 `CrownFactionSkillCsvData` 的一行。该表定义本地化键、方形图标、施放格与效果图、可选结束图、各阶段独立黑板及可选的施放音效图 CastSoundTask。持续技能必须配置结束图，冷却从施放回合起算且不短于持续期。即时技能可省略结束图。

`CrownFactionCsvData` 以阵营枚举为键，维护名称、国徽、顶部旗帜、`UnitIds`、`StartingUnitId` 和单个 `HeadquartersId`。`HeadquartersId` 引用 `CrownHeadquartersCsvData.Id`；大本营表每种一行，`Faction` 校验所属阵营。

| 大本营字段 | 当前语义 |
| --- | --- |
| `Id`、`Faction` | 大本营类型 ID 与所属阵营 |
| `LevelIds` | 按等级排列的稳定等级 ID |
| `DisplayNames` | 同序的名称本地化 key |
| `TemplateIds` | 同序的建筑模板 ID；几何、占地和遮挡仍由 `CrownMapCatalogData` 提供 |
| `ModelKeys` | 同序的完整建筑模型资源 key |
| `UpgradeAnimationKeys` | 按源等级排列的升级动画资源 key；最高级对应空项 |

数组以分号分隔并保持等长，末级空项必须保留尾部分号。例如帝国的 `HeadquartersId=Empire`，其 `ModelKeys=Crown_HQ_1;Crown_HQ_2;Crown_HQ_3`，`UpgradeAnimationKeys=CrownAnimation_HQUpgrade_Empire_1_2;CrownAnimation_HQUpgrade_Empire_2_3;`。动画 key 为不带扩展名的资源文件名，区别于动画业务 `Id`；必须引用 `Presentation` 类型。表在 `ReadLine` 中检查空项、重复等级 ID、数组长度及末级动画，跨表引用在按阵营取配置时检查，因此两表读取顺序不影响解析。

运行时通过 `CrownHeadquartersCsvData.Get` 获取缓存的等级描述，模型入口为 `ModelSprite`；Editor 的 `CrownHeadquartersAssets.ReadConfiguration` 使用同一 CSV 解析器读取保存后的配置、按表依赖哈希缓存，并恢复原有 DataApi 对象。

CrownAttackCsvData的DamageSourceAttackId可引用所属单位拥有的普通攻击，DamageMultiplier配置最终投影倍率，空值维持原伤害。DamageBasis集中校验引用存在、非治疗、非技能专属且不再引用其他伤害来源，拒绝链式或循环来源。CrownAttackProfile先读取普通攻击的当前成长、属性及分类加成，再缩放伤害区间和标签伤害加成；按既有四舍五入规则处理并钳制整数上界。飞锤使用该来源，攻击分类、范围、优势规则及演出仍读取飞锤本身配置。建筑来源和组合校验同样按DamageBasis的基础值与攻击标签检查伤害区间。技能及解锁描述以Attack.DamageMultiplier或跨技能路径读取同一CSV倍率，不维护独立描述数值。

主动技能从 `CrownSkillCsvData` 读取基础 SP、黄金与食物费用。食物费用列可选，空值或旧表缺少该列时费用为零。`CrownSkillRules` 在施放前检查实际 SP 和所属玩家的粮金库存，技能生效后统一扣费并结算冷却。中毒与流血共用回合开始的生命损失入口，同种状态合并结算。食腐由死亡结算触发，按单位占地之间的距离筛选死亡者。穿行通过标签派生地面通行标志，移动入口仍检查终点是否空闲。

CrownSkillCsvData.Description与CrownHeroUpgradeCsvData.Description共用CrownTechnologyText。中英文描述保存命名占位符，直接读取CSV原效果黑板的Changes、SummonChanges、RollRules、IncomingRollRules及Amount等字段；描述还可用 Upgrade.<升级Id>.<字段> 引用升级黑板。主动技能可引用SpCost、Cooldown、Cast/Target/Effect黑板与Summon配置，跨技能的Skill.<id>引用用于读取原回调奖励参数。嵌套CallbackBlackboard经统一TaskBlackboardInjection解析，不维护展示数值副本。模板仅描述战斗属性与触发机制，视觉时序仍由原演出配置负责。

`CrownUnitModelCsvData.csv`是单位表现的统一选择入口。Id为模型规则标识，UnitId为兵种，Priority决定最高匹配行；ConditionTask/Blackboard读取等级、科技、个人/召唤升级和施工状态。每单位恰有一个默认行，最高优先级并列和缺少动作组拒绝加载。CrownUnitStats.VisualId返回模型行Id，行VisualId关联原CrownPresentationData布局和动画候选。Idle/Move/Hit及ActionGroups显式关联动作；自身被动Task监听移动表现起止后启用MoveVisualId与MoveGroup，结束恢复当前人物。可选的 `DisplayNameKey` 覆盖显示名称，空白时读取基础单位名称。授勋外形在此列设置本地化键，单位详情读取当前模型名称，战报在事件发生时记录当前名称键。只有缺少该列的旧表才从 Blackboard 读取旧式名称覆盖。兵种 ID 继续用于科技匹配。MovementOverride仅决定玩法移动类别。Hero表不再保存等级外观数组，属性来源不再覆盖外观或肖像；塔盾、英雄成长和商队均走条件表。

`CrownSummonCsvData.csv`配置召唤单位、允许地形、施工与寿命、BehaviorTask及基础/替代攻击；`CrownSkillCsvData`通过SummonId、CancelChannel、SpCostModifier连接技能，并由ChannelTask与ChannelAnimationGroup声明持续施法双姿态Task。单位表StartWithZeroSp配置默认出生取零或最终SP上限，IsSummon区分合法零补给且不可招募的实例定义，普通单位继续要求正补给。Attack表VolleyInterval控制同组投射物间隔；动画ActionSettings的ReturnProjectile与ProjectileSpinSpeed控制返回轨迹和自转；返回工具只保存单张脱手姿态，不依赖接取帧。

CrownRulesData.HeadquartersSupply 按等级保存主城提供的整数人口容量，各阵营共用该正式规则配置；CrownBuildingDefinition.SupplyCapacity 保存普通据点容量。CrownEconomyRules.SupplyCapacity 按当前归属汇总主城等级容量与据点容量，SupplyUsed 按存活部队及待部署人数计算整数占用；主城升级后读取新等级的容量。RecruitProblems 与 Recruit 使用 SupplyAllowed 拦截不足，取消与死亡不维护额外计数器。CrownBoardRules.BuildingArmor 在候选位置查询 GarrisonArmor，仅友方普通据点内且匹配民兵过滤时叠加护甲；CombatRules 和 AI 预估共用入口。


`CrownAnimationData` 是动画候选的运行时配置源，`Sequence.Frames` 只保存完整精灵键、登记偏移、缩放、逐帧时长和整图或图集视图区；`Sequence.Events` 保存帧节点、Task键和类型化参数。候选的选择条件、动作设置与事件流程共用既有 `CrownAnimationRules`、`CrownAnimationEvents` 和表现时钟。位位的身体、携物、脱手装备和离场坐骑已经合入完整帧；运行配置和播放器只消费普通逐帧图。

动画条件、完整帧键、配准、时长、事件和动作参数直接保存在正式 `.asset`，布局读取 CrownPresentationData。CrownAnimationResolutionAssets 只根据现有配置处理完整图片的精度与导入采样，保持动画参数；CrownUnitPreviewAssets 从完整原图和正式布局生成预览。历史部件描述不作为当前配置输入。

`CrownAnimationReviewAssets`在Edit Mode沿生产Controller和正式帧时序采集单位动画，使用固定镜头与共同地图尺度，不按各帧可见包围框适配。预览时间推进同时受片段最短帧时长约束，Editor繁忙时放慢采集，保留逐帧顺序与完整性检查；不修改运行时播放速度或作者时长。

`CrownUnitController.UnitStatus` 在模型或待机组改变后立即解析当前组的完整姿态，即使 `Idle` 与 `Channel` 共用同一布局也重新取得候选和图片。因此下一次 `Animate` 反馈或表现空档可直接应用该组首帧的尺度与偏移，避免暂用站立图的默认登记。正常呼吸仍由 `Breathe` 在新待机区间及循环边界选择原有候选。

`CrownUnitState.FacingLeft` 存储单位的唯一逻辑朝向。横向位移或目标横向差决定左右，差为零时沿用原朝向，固定朝向由模型布局控制。`CrownMovementRules` 在并发移动的表现路径上按相同规则逐段采样，结束时显示到达方向。`CrownUnitController.Face` 复用当前完整姿态的镜像和配准。


模型通过IdleGroup与MoveGroup关联正式CrownAnimationData。待机由CrownUnitController读取候选资产IdleFrameInterval的最小/最大停留秒数，每次进入帧时独立抽取；两端相同为固定间隔，不按Flying身份分支。进入帧时继续通过CrownAnimationEvents执行Events；跨帧及循环逐一触发，重复刷新不重复发声。CrownBoardController传入当前可见单位作为Actor，互动方为空，通过既有Board音频输出管理音效；待机结束或切换动作不停止已发出的声音。阻挡页面期间不推进待机，也不初始化声音事件。预览调用不提供音频输出，因此保持静音。

Move的完整图片、配准与逐帧Seconds由正式Sequence保存，CrownAnimationRules.MovementFrameAt按移动表现累计秒数和准备序列总时长返回循环帧游标，绘图与声音事件共用。逐格路径累计前段时间，跨格不重置；资源等待、阻挡页面及暂停期间不推进表现相位。CrownUnitController沿共用资源租约与时钟绘制，换模型释放旧租约并保持移动相位，到达、死亡和回收按各自生命周期清理。CrownUnitModelAssets的公开验证入口覆盖卡尔各级四相准备序列、双向绘图、跨格、暂停、冷资源、换级及回收；没有按卡尔单独实现的移动播放器。

长戟兵配置不含ShieldBearer，基础护甲由Armor字段提供。公民骑兵Republic_CitizenCavalry的Tags保留Militia、Cavalry与Polearm，不含ShieldBearer；基础护甲仍由Armor字段独立提供，材质接触Task按这些实际标签选择声音分支。

`Republic_PegasusKnight_Movement`同样使用完整持枪帧，制作时使用固定长枪、逐帧掌部遮挡和骑手头部比例参照，马髋作为主体定位点。移动条件及动作设置保持原值，位次羽翼声的完整黑板参数映射到新下拍帧；非均匀帧时长仍由通用Sequence播放。

`Republic_PegasusKnight_HitReaction_Light/Heavy`沿用相同配准及离线持枪姿态，受击后仰时仅改变握点和角度，保持枪长。原选择条件、动作字段、痛呼/材质接触事件及随机参数池保留，在对应下拍帧增加通用羽翼声事件；没有独立受击播放逻辑。


MP-WYV-Move`同样使用完整持剑帧，离线合成使用固定剑形和逐帧掌部遮挡，身体按龙髋至眼的解剖长度配准到ndle，展开的翅膀不参与主体缩放。移动选择任务及动作设置保留，下拍声音事件保留原黑板参数并映射到新下拍帧；逐帧时长仍由通用Sequence读取。


MP-WYV-Hit-Light/Heavy`使用相同的固定剑与掌部遮挡流程。轻受击按龙身解剖长度配准；重受击抬颈改变该测量距离，因此使用当前移动参考的骑手头盔轴长配准，并扩大透明画布容纳展翼。两者保留原痛呼与材质命中事件及随机池，在对应下拍帧追加通用翼声事件；没有飞龙专用受击播放器。

`CrownUnitCsvData` 只保存兵种定义，不含 `Faction` 或 `Shared` 归属字段；
CrownUnitStats` 与 `CrownUnitStats` 同样不提供这两个属性。`CrownFactionCsvData.Unitnds` 是阵营拥有兵种的唯一来源，`SupportsFaction`、招募资格与角色生产白名位校验均使用该名册。牧师只有 
MP-PRn` 定义，猎鹰只有 `Shared_Falcon` 定义，两阵营分别在自己的名册中引用同一个 nD。nD 前缀不参与阵营归属判定。

共享牧师统一引用`Shared_Priest_Healing`、`Shared_Priest_HolyBolt`和`Shared_Staff_MeleeAttack`，两阵营名册及相关科技目标引用同一兵种Id。科技由Owner所属军队决定。帝国圣餐礼通过 CrownTechnologyApply 以 Shared_Priest 为目标登记生命上限加成，供现有单位和招募投影读取。双方牧师通过同一默认模型行关联动画、配准与预览，不建立独立播放分支。

`CrownUnitCsvData.AttackIds` 与模型 `AttackIdsOverride` 按顺序只关联普通攻击和常规治疗，单位没有普通方式时允许留空。`CrownUnitModelRules.ValidateCatalog` 校验两处都不能引用 `SkillOnly`。攻击表配置目标、DamageType、伤害区间、次数、距离、装填、散射、网格颜色、动画组、Tags及BonusTags/BonusValues。Tags使用分号分隔，ECrownAttackTag分别保存近战/远程和物理/魔法/治疗分类，仅用于分类及通用筛选；未知标签拒绝加载，不强制与DamageType或射程配对，不据此推导结算策略。单位Tags只保留身份，法师配置Mage，手枪骑兵配置Firearm，弩车配置Crossbow。基础加成使用 BonusTags/BonusValues 对应数组：BonusTags 用分号分隔加成组，组内用逗号分隔任一匹配标签；含逗号的整个单元格按标准 CSV 加双引号。BonusValues 仅用分号分隔，与组数一一对应。单标签组直接写标签名，多标签组内部取 OR，同组只贡献一次，不同匹配组仍可累计。两列均空表示无基础加成；组数不等、空组、空标签、组内重复身份、重复标签组、未知标签、负数和治疗伤害加成拒绝加载。ArchersOrMages是Archer|Crossbow|Mage的目标集合别名，不是额外单位身份；还支持其他已定义身份标签及其 OR 组合。CrownAttackProfile以选中攻击的Tags筛选每项数值和抽样来源，面板默认属性按默认攻击投影，各攻击说明显示各自标签和有效值。行动与事件携带AttackId。

单位身份表使用独立的 `ECrownUnitTag.Ranged` 位。没有普通攻击的单位仍可具有远程身份。沙漠弓箭手和骆驼骑射手的主攻击使用单组 `RangedOrFlying`，经 `CrownAttackRules.MatchesBonusTag` 匹配任一身份。单位详情通过 `CrownAttributeRules.Tags` 展示单体身份，攻击说明沿 `BonusTargetTags` 展示组内任一条件。

攻击表的BuildTask为必填构建入口，BuildBlackboard为TaskBlackboardInjection。每项攻击通过TaskContextCrownAttackBuild.AttackData传入池化CrownAttackData。基础图分别处理通用物理、持盾劣势物理远程、忽略护甲、部分忽略护甲与治疗；构建写数值、护甲策略和带LocKey的Factors，不消耗战斗随机或触发伤害。


攻击行可以独立配置施法叠层、投射物与目标受击效果。AttackEffectTask 使用 AttackEffectBlackboard 的类型化参数，动作提供发射点配准。ProjectileId 指向独立投射物 CSV，留空跳过飞行，Inherit 读取选中动作的投射物。ImpactAnimationGroupId 和 ReactionShaderTask 或 ReactionShaderConfig 分别提供目标命中动画与着色器，留空时不加对应的自定义层。

巨弓射手、食人魔伏击者、食人魔猎手和食人魔巨弩兵的远程攻击使用动作接触时钟直接命中。ImpactAnimationGroupId 选择对应的预裁切弹体，命中动画调用 CrownGroundImpactPlacement，将贴图锚定到事件格并按记录的攻击者朝向镜像。MuteHitSound 抑制目标原受击声，插地动画首帧通过 CrownAnimationSound 播放脱手短音。食人魔伏击者和巨弓射手共用插地动画。追猎者的远程攻击继承动作资产的专用投射物配置，复用标枪贴图。召唤物的天生溅射模式由 CrownUnitCsvData 的 SkillIds 决定，被动按攻击标签触发。重建存档中的召唤物被动时，CrownSkillRules.EnsurePassives 根据当前定义恢复或清理远程爆破。

食人魔战锚手复用同一命中 Task。攻击姿态的 TetherOriginOffset 和命中特效的 GroundTetherAttachment 分别标定持链手和锚环。持链手沿用发射时的 Task 偏移与模型镜像规则。战斗特效控制器沿两点铺设链节，使用 GroundTetherLinkSize 设置重复间距和绘制高度，并与战锚共用命中时钟。

战锚手的远程攻击在命中首帧通过 CrownAnimationSound 播放 Crown_Sfx_AnchorImpact。攻击行启用 MuteHitSound，以该落地声替代目标普通受击声。

牵引式投石机的狼人投射动作通过 `ActionSettings.ProjectileId` 引用 `Projectile_Werewolf_FurBall`。动画依赖随动作准备，投射物表提供灰度图、显示尺寸和自转速度，目标当前模型的 `CrownUnitModelCsvData.TossTint` 提供毛色。飞行时间和落点来自抛投事件。`CrownSkillPullAndLand` 先移动狼人，再以落点为中心匹配正交距离为 1 的敌我单位，每个单位结算一次 7 点真实伤害。`ExcludeCenter` 排除占据落点的单位。`TrueDamage` 使用无物理或魔法标签、零护甲且跳过伤害准备修正的效果伤害，保留通用护盾吸收及死亡结算。`CrownAnimationChoices.PrepareCurrent` 按位移事件的目标模型预加载 `TossLanding` 单帧动作，与抛投动作共用表现时钟和资源生命周期。落地首帧的两条 `CrownAnimationSound` 事件分别播放 `impactSoft_heavy_003`（音量 0.74）和 `footstep_snow_002`（音量 0.36），均为 `CrownEffects` 组的一次性声音。

投射物以 VisualMode 选择 Frames 或 Shader。Frames 从 SpriteKey 或 AnimationId 取得显示资源。Shader 依照配置字符串键通过 Task 解析材质和参数。CSV 黑板存为 TaskBlackboardInjection，Shader JSON 解析后的材质和属性表按原字符串缓存。帧与 Shader 共用 CrownProjectileStyle 的弹道计算、资源准备及抵达时钟。

返回型工具的`RotationAt`按完整往返时长取整圈自转，并用同一表现时钟平滑起收，不因速度切线在返程处反向而翻转图片。MirrorSprite来自施法者布局朝向，连同自转方向一起镜像，回收时清空；绘制显式恢复图像缩放。飞锤各等级只有一张锤子已脱手的正式姿态，首帧发射；CrownPresentation.SampleActionPose在实际往返期间保持该姿态，返回后恢复当前Idle，总演出覆盖往返与命中反馈。无独立接取帧或旧序列回退。

骑兵统一使用 Cavalry，飞马另外具有 Flying。CrownTagEffectCsvData 将 Flying 关联到 CrownTagFlying。攻击表按组配置克制伤害，组内任一标签匹配即结算一次，独立组分别结算。飞马长枪对 Cavalry 或 Flying 加 6。Archer 同时匹配弓手和弩手。科技和临时属性通过 CrownAttackProfile.BonusForTag 投影到攻击。剑士与持剑民兵的默认攻击对步兵有加成。
遭遇战操作者选项由CrownSetupRules.SelectableRoles枚举角色CSV的Enabled行，按DisplayOrder稳定排序；名称、头像、介绍、难度提示与阵营均来自配置。选中与点击按同一动态角色列表映射，关闭项索引为角色数加一。默认第二位玩家选择首个启用角色；没有启用角色时为本地玩家，不保留任何特定角色nD要求。

运行时统一使用完整战术判断，不再按简位/普通难度分流；角色差异由兵种名册、支点策略、开局配置和单位战术黑板决定。控制类型保留Local=0、Closed=3、RoleAi=4，旧难度控制值不再有效。DifficultyKey仅由选择界面通过LocApi读取，不影响策略或资源规则。

CrownTerrainPlacement只保存Cell和Terrain。CrownTerrainAdapter依据当前地图类型、邻接及稳定坐标散列生成CrownTerrainLayout，不消耗战斗随机流。只有建筑Decorations保存Artnd和旋转；BuildingOnly素材继续校验地形、重复格及建筑范围。普通地形画笔不再选择底图。

`Assets/Resources/Crown/Data/CrownUnitCsvData.csv` 保存双方兵种配置，按字符串nD注册DataApi。Foot类兵种Move读取兵种配置。攻击表以DamageMin/DamageMax保存基础伤害闭区间，位位的Attack为主攻击派生均值。`CrownRulesData.asset` 保存经济、升级、VillageArmor、VillageRegeneration、治疗和ScatterCells；指挥资源字段已移除，历史Command枚举位置保留且执行时拒绝，An不再产生该命令。`CrownMapCatalogData.asset` 保存林岭争途与安塞列岛地图、村庄放置锚点与完整占地集合及出生部队。数据组均为 `Crown`。

科技CSV的效果仅使用ResponseTargets、TaskKeys、TaskBlackboard描述。ECrownTaskResponse是可被配置调用方复用的全局枚举，覆盖属性登记、玩家全局收入、位位修正查询、村庄收入及攻击前后/治疗/出生事件。多个目标与key按分号位置对应，黑板采用框架Key,Type,Value格式；目标筛选与属性变化同样由黑板提供。基础展示、费用、时间和建筑归属保留为元数据。角色研发校验在匹配明确要求技能攻击或装备增伤的科技时，除普通攻击外还检查与当前形态匹配的主动技能载荷。召唤、治疗和物理伤害仍按各自标签筛选。

科技的条件优势与反标签伤害加成改由Attributes响应通过SkillId授予被动，原受益筛选保留在科技端，规则和数值归CrownSkillCsvData.PassiveBlackboard；CrownPassiveAttributes绑定TaskContextCrownPassive一次性登记skill:来源，按Id替换、不在玩家全局来源重复叠加。反魔法训练的独立IncomingDamage减伤仍沿原科技响应。科技Source描述只读取得被动来源，供组合校验使用；ForPlayer用池化临时单位沿出生授予流程生成只读投影，不修改真实战局。单位属性攻击悬停及攻击预览从同一真实来源读取加减成，skill:来源解析为技能名称。

CrownTaskResponseBinding按响应目标选择配置key，注入有类型参数后同步执行。全局收入使用独立池化TaskContextCrownGlobalnncome，每个已完成科技按玩家结算一次，预览与实际结算同入口，不放进村庄循环。UnitModifiers图返回只读修正供生产数量、驻军护甲、阵型等查询。战斗事件先执行基础装填/到期图，再按位位所属玩家已完成科技派发配置的事件Task；各响应独立池化上下文，避免跨科技黑板串值。

CrownBuildingTemplate.Roads 保存模型 UV 路径点、Links、Exits、地面剔除多边形和道路宽度。CrownBuildingRoadAssets 为 18 个模板提供初始标记，已有标记不覆盖；CrownBuildingRoadEditor 编辑并验证节点、连通性及多边形边数。配置由 Unity Editor 序列化。

CrownTerrainAdapter.Build 创建布局持有的 CrownBuildingRoadLayout，生成内部连线，将占地四邻接的 Road/Bridge 按四向连通关系分组；每组选择最短可达的出口连线，连续邻路共用接入口，分离组各自保留出口。路径优先直连，允许经过建筑下方；仅地图边界和不适合铺路的逻辑地形约束外接路径，必要时进行局部搜索。支路栅格化后按路宽执行灰度闭运算，合并相近道路间的细窄草缝，新增覆盖只允许落在 Plain/Road/Bridge；四次滑动极值扫描使用复用缓冲与位调队列，耗时随纹理面积线性增长。ConnectedExits 统计实际连接组，ConnectedRoadCells 统计这些组覆盖的邻路格。道路纹理 R 表示路径覆盖，G 抑制建筑占格的旧整格铺地；不改写逻辑地形、通行、占地或选择规则。纹理只在加载或显示模型变化时重建内容，随布局释放。

战斗加载在 nnitializeBattle 后执行 PrepareBattleRendering，通过正式 Board 完成初始构建及实际 GPU 绘制/同步回读；StageGroupReady 前战斗、An、投射物系统保持休眠。具体加载与释放见 [CrownBattleStage](../../GameStage/crown-battle/crown-battle.md)。

Crown_BuildingGround.cginc 按各多边形独立覆盖取并集，避免重叠遮罩内部边缘露出原路面；共享地面剔除遮罩，村庄前景和大本营升级图集材质均应用模型标记；升级图集先将帧 UV 换算回模型 UV。Crown_RoadField.cginc 收窄自由末端，内部道路继续使用现有路面纹理。

**位位技能配置**

`Assets/Resources/Crown/Data/CrownSkillCsvData.csv` 在 Crown 数据组按 Id 注册 DataApi。身份与本地化仍由 Id、NameKey、DescriptionKey、IconKey 提供；CastCellTask/CastCellBlackboard、TargetTask/TargetBlackboard、EffectTask/EffectBlackboard 分别配置施放格、目标选取及效果的同步图与有类型参数。SkillType 为 Attack、Heal、Other；攻击与治疗必须配置匹配的 AttackId，其他类禁止攻击载荷和目标图。空 TargetTask 使用施放格选定的单位目标；其他技能直接运行效果图。旧 TargetType、MinRange、Range、HintOffsets、GridColor 和 Blackboard 列已经移除，目标模式、距离、区域形状与颜色由施放格图输出。SpCost、Cooldown、UsesAttackAction、RequiredBuff、AnimationGroup、SummonId、SpCostModifier、CancelChannel 保留各自消耗和资格职责。

按技能 Id 读取参数时，先使用各阶段原始列，再把下表指定的共享输入合并到对应阶段。黑板使用带类型的键值条目，单元格由 TaskBlackboardInjection 解析，同一阶段禁止重名。省略值和显式零值需区分。

| 运行输入 | CSV 来源及边界 |
| --- | --- |
| 选格 | CastCellBlackboard、CastTargetBlackboard、CastEffectBlackboard。TargetType 按 Instant、Enemy、Friendly、Cell 的枚举顺序编码，Shape 按 HoverDistance、SideRectangle、ManhattanDistance 的枚举顺序编码。 |
| 目标与预览 | TargetBlackboard 加 CastTargetBlackboard。显式指定同名预览图且 PreviewTargetBlackboard 留空时复用目标初值。独立预览列存在时仅取预览列。 |
| 效果 | EffectBlackboard 加 CastEffectBlackboard。入口另将 SummonId 与 RequiredBuff 独立列按字符串和枚举整数注入，二者为保留键。 |
| 资格与被动 | CastConditionBlackboard 单独供资格图。PassiveBlackboard 供挂载、等级变化与对应的事件回调，EffectTask 键选择回调图。 |
| 载荷与召唤 | AttackId 或效果中的载荷键关联 CrownAttackCsvData。基础区间、伤害类型、次数、缩放源取自攻击行。SummonId 指向 CrownSummonCsvData 的对象、建造期和寿命。 |
| 英雄修正 | 技能指定修正名与前缀，当前英雄已学的 CrownHeroUpgradeCsvData.TaskBlackboard 提供修正。授勋按 UpgradePrefix 读取追加属性、共享投骰规则及魔法攻击标记。多重施法按 MaxCasts 自高向低检查启用的概率修正。 |

同一份共享配置由 CrownSkillCsvData.ReadLine 在加载时解析，CrownSkillRules.ValidateInputs 按图入口分派范围和效果参数校验，各阶段独立注入。范围与命中共用药水和护盾的 Shape、AreaRadius，抛投读取抓取宽度和深度。食腐回调读取 DeathRadius 和 SelfHeal。洗礼治疗载荷的 BuildBlackboard.HealingSkillId 回指技能，预览与实际治疗按同一 CriticalAllyHpPercent 判定。冻结期限取目标所属回合，嗜血术的期限按施法方回合计算。祷告的 DelayOwnTurns 决定到期回合，选格与持续距离使用同一射程修正。

三个阶段使用独立池化 TaskContextCrownSkill 与独立黑板注入，阶段间只复制已确定的格子、目标及链规格/Id/足迹值输入。QueryCells为只读查询，不运行随机目标图；可选PreviewTargetTask/PreviewTargetBlackboard单独配置只读目标预览，旧技能为空时保留原范围查询。范围应用关联攻击的有效属性修正后，由施放格Task作为唯一距离校验来源。公共攻击组在接收已选格子时复用伤害、死亡、装填与动画事件，不重新随机选点，也不使用攻击表基础距离覆盖技能施放范围；链式效果则按链规格在每次同步命中回调后确定后继。普通攻击、反击与召唤物原有距离规则保留。
单位表SkillIds配置出生技能，StartWithZeroSp/SpMax/SpRecovery分别配置默认出生取零、上限和回合恢复；预置BirthSpMode可选择Default/Zero/Full。CrownUnitState.Sp/Skills保存SP、技能Id及ReadyOwnTurn并参与序列化，Grant按Id幂等赋予技能。HasSpResource要求SpMax>0且默认非零或拥有主动技能，决定SP显示与恢复；后续己方回合沿属性投影恢复并限制上限。技能射程应用所选AttackId的有效射程修正，范围计算使用checked检查溢出。

技能CSV通过Activation区分Active与Passive；被动仅有PassiveTask入口与PassiveBlackboard，不参与施放范围、主动执行或AI选技。Grant为单位挂载TaskContextCrownPassive，监听图由TaskApi.AttachTask/DetachTask管理，正式Buff事件同步触发独立效果Context；死亡整体结算在回收死者前向存活单位派发DeathsSettled。挂载不序列化，存取/复制后首次事件前按技能身份重建，单位回池退订并释放。战场楷模使用该入口监听本人击杀，复用CrownKillAura及升级提供的修正。技能栏保留被动图标与说明，禁止点击、选中及SP预览。

同一被动入口也支持一次性参数注册图：AttachTask使用allowCompleted，Succeeded立即回收图而保留技能去重记录；已登记单位属性来源参与序列化和快照，重新初始化按相同Id替换。持续监听被动仍保留Running图，二者都不加入帧队列。描述模式不修改单位或创建订阅。

`CrownSkillRules` 统一校验归属、存活、可见目标、敌友、射程、SP、冷却、必要Buff及配置的攻击动作。`TaskContextCrownSkill` 从池分配，效果图成功且Resolved才扣SP、设置冷却并按配置标记Acted；失效请求不扣费。不占动作的技能允许已行动位位使用，保留已有Acted。SkillStarted/SkillCompleted经Buff/科技响应派发，携带Skillnd；攻击载荷继续执行CrownAttackGroup的前后回调。效果与完成回调结束后才回收死亡位位。

`CrownSkillCsvData.PayloadId` 从技能的 `AttackId` 或效果任务黑板读取技能专用攻击。`CrownSkillRules.OwnsPayload` 检查当前单位已获得且形态匹配的技能，自动召唤物按当前选用的攻击核对。`CrownAttackProfile` 只投影数值，普通武器及技能引用的基础武器仍须归属当前单位。普通攻击、反击和普通散射均不能选取技能专用攻击。CrownAttackCsvData.ReceivesAttackTech 控制所有对局中攻击端基础攻击科技的增伤资格。该列生成 WeaponUpgrade 条件，不能手填到 Tags。基础攻击科技用 AttackAllTags 同时检查此条件与原有攻击类别，单位与形态筛选照常执行。技能借用普通攻击时，CrownAttackProfile 沿用技能自身的开关与技能标记，先计算基础攻击的修正结果再施加倍率。属性说明与战斗使用同一套伤害标签。护甲科技、专属科技和铸剑所的普通伤害攻击限制各自独立。TaskOnceCrownSkillAttack 是通用攻击与治疗效果节点；攻击复用 CrownAttackGroup，治疗复用 CrownHealingRules 和 HealCompleted，不另建伤害或表现播放器。投石车使用 CrownSkillAreaTargets 无放回抽取施放格图的区域格，空格保留落空，落点可以命中敌我单位。CrownSkillRules.ScatterTargets 把技能目标黑板的 Count 作为基础值，通过 CrownAttackProfile.ScatterCountFrom 应用施法者散射数量修正。投石车默认抽取 3 格，散射科技生效后抽取 4 格。招募和战场技能说明共用此投影。抽样只在正式施放时执行，结算沿用已选格子；动画、投射物和命中继续消费原战斗事件。飞锤图先通过既有 TaskOnceCrownListenCombatEvent 订阅本次技能的 DeathsSettled，再运行通用攻击。飞锤命中结算后，在效果图回收之前派发局部死亡事件；节点回收退订，Context回池清理通道，全局死亡奖励与经验仍由技能 finally 中的 CollectDead 结算一次。WILL-STRONG_THROW 只通过 Attributes 来源 AddedTags 授予 HeroHammerKillSp，移除旧 DeathsSettled 响应；CrownWillKillSp 按该标签判断并读取技能效果参数恢复SP，没有标签安全跳过。攻击与治疗技能在EffectTask留空时共用CrownSkillCatapult，重装填引用CrownSkillReload，没有按单位 ID选择效果的运行分支。共和国工业行会通过现有CrownTechnologyApply的SkillId黑板与单位筛选，在科技完成和出生时赋予技能；称义通过HealCompleted的CrownTechRestoreSp恢复SP，实际恢复量以SP恢复事件展示。

## 2. 战斗流程驱动

战报保留 CrownBattleEvent.Kind 的原始字符串。CrownEventKind 统一定义事件键和伤害分类。散射落空只参与投射物流程，疆域伤害计入伤害展示，普通攻击与反击还参与直接攻击姿态选择。

CrownBoardController的infoCell驱动左上格子提示及右侧CombatPanel；格子提示读取观察者nntel，空地、移出或模态状态按原逻辑刷新。UnitPanel仅为可见选中位位显示并保持左下锚定，地形详情文本分支和入口移除，nnspect快捷键只打开选中位位，CrownDetailsController拒绝无可见位位的格子。据点操作使用VillageActions，攻击预览使用右侧面板。

ClampMap按MapViewport及缩放后地图尺寸限位，每轴中心偏移范围由缩放后的金边半长、视口半长及按画布高度计算的留白上限共同决定。地图过小导致天然留白超过余量时该轴居中。CrownBoardUiBuilder将MapBorder序列化到Board底层，尺寸由地图格数、格尺寸和边框留白确定，Crown_MapBorder使用九宫格、Tiled与fillCenter=false，并设置九宫格倍率，不接收射线。ConfigureMapBorderSampling保持可重复导入配置。MapViewport下的MapOutside Rawnmage来自同一Builder并由View序列化引用，拉伸覆盖视口，位于Board之前且不接收射线。UpdateMapOutside将视口两角转换为Board局部坐标，以金边左下角为UV原点、设定的地图位位长度为纹样周期，使用Repeat纹理；ClampMap后和每帧演出完成后更新，平移、聚焦、缩放及视口尺寸变化均保持纹样与金边对应。CrownUiColors.MapOutside按底图底色到面板底色的通道比值再乘共享Panel染色，匹配当前Gamma项目的面板蓝色；不新增运行时对象或独立加载路径。CrownTile的UnitBadge字段、静态节点和运行时旗帜加载已移除，行动状态保留，中立位位不绘制菱形标记。
Board在原UiList额外借用一个CrownTileController绘制移动主体，静态棋格查找排除该主体，使穿越友军时两模型同时保留；与既有位位/建筑排序及池回收共用生命周期。点击选中不设置reframeSelection；显式聚焦仍走FrameSelection。StateMark及StateBacking不显示行动勾。

CrownAttributeSource.AddedTags保存永久新增位位标签。属性重建先从基础定义匹配来源并合并标签，再解析标签效果与数值来源，避免标签来源互相激活。塔盾复用CrownTechnologyApply和TaskOnceCrownTechnology配置AddedTags=ShieldBearer；标签可复制、保存，并进入实际伤害、预览、材质与An读取的有效属性。

### 2.1 System
`CrownProjectileSystem` 先推进事件与抛射物时钟；`CrownBattleSystem` 每帧最多取出一项指令调用 `CrownActionRules.Execute`；初始化未完成时休眠。`CrownAiSystem` 在允许An控制且无页面阻挡时调用 `CrownAiPlanner.Next`，把普通指令交回同一队列。An位次决策内复用同移动类型、同目标的反向距离图，不跨行动缓存。
#### 2.1.1 重要的System顺序依赖
GameEngine登记 nnputSystem → CrownAudioSystem → CrownPagennputSystem → CrownProjectileSystem → CrownBattleSystem → CrownAiSystem → TaskSystem；系统由Stage注册，标记DisableAutoCreation。页面返回输入记录已消费帧，棋盘不会在同帧再次打开暂停。
An生存评估复用CrownThreatRules.FillUnit的下一己方回合模式：只针对敌军，按公开地形/移动类别计算，排除届时仍装填、到期临时移动和被动中立守军；间接兵种同样计算移动后射程。未来位位可能腾位，因此该模式忽略位位占位作保守可达范围；Un原有Fill保持当前已知占位的范围示意。散射包含潜在落点，不预读随机数。

Planner对每个行动目的地按攻击次数、标签克制、护甲、护盾、地形和友方村庄护甲估计承伤；攻击后的评估使用正式预览剩余盾血并移除已击杀目标。风险不是敌方未来行动顺序模拟，可能高估多人集中攻击和随机散射。每次决策的威胁字典/格集合由现有SimplePool分配并在finally归还，不跨指令缓存。

#An逆向距离场只在移动类别、占地、目标类别、最小/最大射程全部一致时共享；争夺建筑的非射击目标统一使用零射程键。这样辅助、近战与远程混编不会复用不同的合法开火距离，缓存仍只存活于位次Next。

AI 与正式战斗使用相同的据点护甲规则，由 CrownBoardRules.BuildingArmor 读取当前位置的据点归属。

UnitAt、BuildingAt 和 Occupant 按存活状态、敌友关系及实际占地查询单位和据点。

Unity Profiler 的 `HighLevelWar.Logic.Commands` 覆盖战斗指令更新，包括移动推进和排队处理。`Logic.Movement`、`Logic.Reachable`、`Logic.Skill` 分别记录移动推进、可达范围搜索和技能结算。寻路也由棋盘预览和 AI 调用，读取耗时时按时间线上的父采样区分调用来源。

### 2.2 StageListener

`CrownTerritoryListener` 监听据点属权和繁荣度变化，维护独立玩家疆域与阵营外观；`CrownPlayerUnitsListener` 消费单位生命周期通知，维护各玩家的存活单位索引。二者由 `CrownBattleStage` 托管，不增加逐帧结算。
### 2.3 关联Task启动入口

四阵营共用的攻防科技和血统各按同级同 ID 登记。研究、AI 和组合校验通过 SupportsFaction 筛选科技，按玩家分别结算。狼人使用独立的利爪、厚皮、锻刃和锁子甲。

行当竞争由 `werewolf-trade-competition` 监听 ArmyJoined 和 ArmyLeft，按技能 ID 和单位实例 ID 增删招募价格来源。每份来源覆盖全部参与职业。

骑士和乔治共用 `empire-charge`。施放和 AI 估算用 CrownAttackProfile.ResolveAttackId 将 ImpactAttackId 的 `@melee` 解析为当前单位的近战普攻。半猛犸和持剑军士共用 `mammoth-splash`，ModelIds 限定半猛犸、狼形和换装的持剑军士。

狼人科技使用 CrownTechnologyCsvData 的响应图。CrownTechnologyApply 经 TaskContextCrownTechnology 写入属性来源及技能，IncludedModelIds 与 ExcludedModelIds 在模型切换时重新判定。CrownTechnologyModifier 经 TaskContextCrownModifier 只读查询技能增量。CrownSkillCsvData 的 EffectTask 以 TaskContextCrownSkill 运行 CrownSkillPounce，先求敌军占地外沿最近合法邻格，再移动并执行引用普攻的技能攻击。CrownPassiveDamage 通过 PassiveBlackboard.EffectTask 在 SkillCompleted 时以 TaskContextCrownBuff 运行 CrownSkillKillCooldown。

普通攻击的同步攻击组通过 Unity Profiler 的 `HighLevelWar.Attack.Resolve`、`Attack.Task`、`Attack.ExecuteGroup` 和 `Attack.ApplyStrike` 分别观察攻击结算、Task 调用、节点结算与逐击载荷。`BbxCommon.Task.Definition.Miss` 记录缓存未命中的定义加载，其下有 `Read`、`Parse` 与 `Bridge`。节点实例化、即时执行和退出回收对应 `BbxCommon.Task.Build`、`Task.Immediate.Execute` 和 `Task.Immediate.Release`。这些包含式采样在时间线上按调用层级读取。仅包含标准根和一个无条件一次性节点的即时图可直接租用子节点，仍按当次上下文绑定字段并执行节点完整生命周期。已有整树复用的图保留原路径。重新注册后按新定义识别结构。

主动技能可通过 `CrownSkillCsvData.CastConditionTask` 配置同步施放条件图。该入口以独立的 `TaskContextCrownSkill` 注入 `CastConditionBlackboard`，由 `CrownSkillRules.AvailabilityProblem` 读取结果，拒绝的施放不扣费用或进入冷却。施放格与区域提示继续由 `CastCellTask` 查询。自动施放模式从 `CastMode` 读取，`Self` 提供施法者作为单位目标，`SelfCell` 提供其当前格。正式执行重新解析施法者当前位置并校验施放条件。

CrownSkillRules.QueryCells 从技能表 CastCellTask 读取施放格入口，绑定 TaskContextCrownSkill；Execute 对攻击/治疗读取可选 TargetTask，再读取 EffectTask，各自只注入对应黑板。CrownSkillFlyingHammer 的监听回调通过 CrownWillKillSp 创建 TaskContextCrownBuff；EffectBlackboard 转发标准有类型注入，Unit 注册为 Context 对象字段供标签条件读取。CrownSummonRules.ValidateCatalog 的现有加载门槛同时验证技能各阶段即时图及攻击/治疗类型关联。

召唤技能沿CrownSkillCsvData.EffectTask创建TaskContextCrownSkill，即时TaskOnceCrownSummon登记或取消持久施工，Context随本次技能回收。CrownSummonRules.OwnTurnStarted读取召唤表BehaviorTask，创建TaskContextCrownSummon；CrownSummonWatchtower在Sequence中运行选可见合法目标与正式攻击节点，无候选安全完成。SummonAttributes响应读取升级行Task和Blackboard，复用TaskOnceCrownTechnology.InputPrefix描述实例属性，非空前缀不回退个人输入；不注册玩家全局来源。CrownModelMatch以TaskContextCrownUnitModel读取只读模型事实。

角色入口为 AiFiveLayerDecision。发展、资源、战略点、生产和单位决策及其配置、任务完成再分配与候选评分详见[AI 决策](../../Gameplay/ai-decision/ai-decision.md)。

CrownEconomyRules.Buildingnncome通过固定入口键CrownVillagenncome调用TaskApi.Runnmmediate，绑定TaskContextCrownVillagenncome。配置源Assets/Resources/Crown/Task/CrownVillagenncome.task.setting，经项目转换脚本生成运行与编辑器文件；每村两种资源共用一次回调，结束后finally回池。

`CrownTagEffectRules` 在属性重建时读取标签效果表，经池化 `TaskContextCrownTagEffect` 执行配置Task，再发布 ngnoreTerrain 标志；`CrownBattleSystem` 提供移动与地形收益结算。移除标签后重新构建可清除标志。

`CrownAnimationRules.Select` 按组和外观筛选动画表，再以池化 `TaskContextCrownAnimation` 执行各行 `ConditionTask`。上下文提供轻重攻击、轻重受击、致死和移动状态；现有比较、Selector及Sequence节点表达条件。对所有成功候选等概率随机选择，事件内由 `CrownAnimationChoices` 缓存，使用独立表现随机源，不改变战斗随机数。无合法候选报配置错误。
CrownAiPlanner.Next通过TaskApi.Runnmmediate执行角色GrandStrategyTask，总体战略最终调用AiSharedCommonDecision，只规划不结算；CrownAiSystem仍将输出交给正式ECS指令队列。图集见AutoDoc/Task/TaskGraph/CrownAi.md。

行为树每个节点（包括条件）入口最多一条连线；配置正反转译遇到重复入线直接报错，运行时在实例分配之前拒绝违规定义。评分图使用独立条件节点；TaskOnceBlackboardNumber 新增 Multiply，在浮点黑板原值上乘有限系数，缺键或非有限结果失败且不写入。Timeline 调度不受行为树连线限制影响。

候选顺序按位位nD和格坐标稳定排序；随机种子由对局初始种子、玩家、己方回合、位位标识和阶段组成，不消耗战斗RandomState。临时Context和列表finally回池，最终行动路径由正式parents生成。评分读取Task公开APn，权重来自CSV/DataApi，没有角色nD分支。

全局技能通过 `CrownFactionAbilityRules.QueryCells` 和 `Cast` 进行只读选取与命令复核，结束时由 `OwnTurnStarted` 结算。技能表的 CastCellTask 绑定 TaskContextCrownFactionCells。EffectTask 和 EndTask 绑定 TaskContextCrownFactionAbility。战斗命令 FactionAbility 携带 SkillId、Destination 和 Target，按当前玩家权限、战局版本、技能归属、冷却、落点和目标身份判定，不依赖单位行动。每个玩家的 CrownPlayerProgression.GlobalSkills 按施放记录保存目标、到期与可用回合、模型条件及收入抑制。演出帧按值复制记录。

市场摊主的主动效果通过 CrownSkillUnitSourceWithTimedAttributes 和 CrownSkillLocalAreaEffects 读取 TaskContextCrownSkill 的 Delivery。清理库存通过 CrownPassiveRandomPairedEffects 在 TaskContextCrownBuff 中按前缀读取 PrimaryDelivery 和 SecondaryDelivery，沿用各次随机选中的单位。技能动画事件保留施放格或友军格，CrownDeliveryEffects.Sample 依表现时间采样投掷物、命中和地表层，CrownBoardController.RenderDelivery 复用范围特效控件。水果和药瓶共用哥布林炸弹兵的 Crown_Sfx_BombRelease，飞行阶段首次绘制时播放，由当前表现事件的 SpellReleaseCues 去重。命中音由同一事件的 SoundedRevision 和 SoundedEvent 去重，与视觉切换共用 ImpactAt。十字标记按地图边界裁剪，空格也可显示。

摆摊姿态使用空桌画面。CrownDeliveryEffects.Stock 根据摊主拥有的药水技能、ReadyOwnTurn 和己方回合推导瓶位。CrownBoardController 优先读取结算后的单位状态，避免施放前的表现快照把已投出的药瓶画回桌面。AddStock 为可用的药水各生成一层，落桌时与木桌共用角色原点和下落位移，摆摊后跟随单位位置和朝向。水果发射点通过当前绘制模型的 RegisteredCenter 换算到待机身前。三种药水共用一张投掷帧，SpellFramePoint 按实际画幅换算出手点。Crown_MarketSurface 共用手绘瓶身贴图，按药水类型染色。Crown_MarketDelivery 的 fruitHit 根据投送物类型绘制治疗叶光或强化金弧。emblem 共用横向笔画轮廓绘制加减号，以像素覆盖范围控制切面过渡和纹理细节。位置与上升进度由采样层提供，符号在着色器内淡入淡出。

CrownBattleSystem 仅在 FactionAbility 命令成功后将 CastSoundTask 交给 CrownAudio.PlayTask，通过 TaskContextCrownAnimationEvent 输出。月圆的 CrownSoundFullMoon 播放一次 Crown_MoonRise，其中包含完整长啸、低鸣和寒风。只读选格、规则推演、重复刷新和到期图不触发该声音。月落回卷与单位换形的声音由战场界面按地形传播进度触发。

狼人通过 full-moon 引用[月圆之夜图集](../../../Task/TaskGraph/CrownFactionAbility.md)。TaskOnceCrownFactionTerrain 写入当前施放记录的 TerrainState，开始图设为 FullMoon，同时启用 LockUnitOrdersDuringTransition。结束图先对己方全体存活单位施加疲劳，再清理摊位来源、解除模型条件、恢复产出并清空地形键。收缩沿用原来源的锁选项。CrownActionScheduling.CanSchedule 在传播期间暂停指令调度。棋盘按玩家读取最近有效的地形变体。模型选择使用最后一个生效的非空形态，按已损生命切换属性，单位技能按 ModelIds 匹配。任一有效来源抑制据点收入时，预算和实际产出都归零。己方回合先清旧疲劳，再执行到期图，随后处理回合开始被动。

### 2.4 调用链路梳理

构装体被动通过 AddedTags 声明 Construct 单位标签。学徒制与轮轴技术的属性来源按有效标签筛选；轮轴技术还配置 MinimumBaseMove，按单位基础移动力筛选。招募属性投影先给临时单位授予定义中的初始技能，再应用玩家已完成的科技，与创建单位时的顺序一致。

科技属性通过 CrownTechnologyApply 登记永久来源。CrownAttributeSource 按单位身份与模型登记属性修正和附加标签，计算每次攻击时再按其实际标签筛选修正。普通武器缺少某个元素标签时，该元素的法术仍能获得对应精通加成。攻击限制只允许作用于攻击属性和RollRules，不能限制单位生命、护甲、费用或替换外观。CrownAttributeModifier复制攻击筛选，属性所有加法、倍率和极端数值回退分支仅计算匹配项；无攻击查询排除有攻击限制的来源。投影CopyFrom、来源Copy和AI 观察保持筛选语义，普通查询不创建临时集合。据点属性组合与区间校验、建筑效果数值预览亦传入当前攻击Tags。AI 按实际评估武器判断 ActorMelee。无普通攻击时，战术表留空 PrimaryAttackId，战力估算可按当前模型的天生攻击技能计算，行动仍由技能规划选择。抗魔训练保留AntiMage攻击加成，受击减伤通过IncomingDamage启动CrownIncomingDamage。监听快照不引用实时科技列表；SourceReduction接受CrownAttackProfile，TaskContextCrownIncomingDamage.SourceTags使用ECrownAttackTag，按本次实际攻击而非攻击者身份减伤。正式逐击、反击、散射、预览与AI 估算共享该入口。

俯冲与长弓的原远程目标加成统一使用AntiArcherOrMage及ArchersOrMages目标集合：弓手、弩手或魔法师任意身份匹配时该项只贡献一次，不涵盖其他仅拥有远程攻击的位位。AntiArcher继续合并Archer/Crossbow，AntiMage仅针对Mage。淬火各档对Melee|Physical攻击生效；宫廷法师对研发方Magical攻击生效，包括圣光，不影响物理法杖和治疗。锥头箭各档按Ranged|Physical攻击筛选，包括大本营和边境要塞解锁的普通据点射击；长弓射程科技仍按弓弩身份筛选。弩车通过Crossbow获得相关科技，不再通过AnyUnitnds位列。工业行会的AnyTags包括Crossbow|Firearm，通过科技触发Task的Skillnd赋予重装填技能；攻击后不再抽取被动装填概率。炼金事件仅对本次Magical攻击产生的死亡计奖并去重。

己方 BeginTurn 对存活位位在付费维修前应用 Regeneration，沿用 CrownHealingRules.ApplySingle 的血量封顶与治疗事件，固定恢复不抽取随机数、不消耗行动。经济预估先扣除这部分可恢复缺血，避免重复预计维修费。新位位使用所属军队的永久来源投影。

地块外观由CrownTerrainAdapter统一解析；战斗nnitializeBattle.Load在ActiveMap生成后构建布局，Component回收时Dispose。Board、CrownMapPreview和地图nnspector共用同一适配器；nnspector按配置变化重建并释放旧布局。CrownTerrainLayout.Bind校验地表必需纹理，避免缺失资源静默显示白色。预览即时生成，不存在CrownMapPreviewAssets.Build预生成入口；Capture仅用于Editor诊断导出。

`CrownBuildingEditing` 集中处理编辑操作：整体平移同步成员、守军和装饰，底图不动；旧式无模板数据的锚点编辑保留成员绝对坐标，装饰跟随；完整模型实例禁止独立修改锚点或增删成员。删格和删除建筑同时清理其装饰；普通地形画笔清除本格装饰。操作先校验后修改，并由 nnspector 记录 Undo。普通地形与村庄装饰分别保存，村庄移动继续同步其装饰。

战场字体由CrownUiEditor.SerifFont创建独立的CrownChineseSerifFont动态TMP资产，Board Builder保存引用；源字体NotoSerifCJKsc-Regular.otf，符号回退CrownChineseFont。其他页面的Font()保持原有Noto Sans。草地资源key未变，平原图导入最大256；CrownMapPreview在需要展示地图时根据当前配置绘制预览。

地图短右击在未选择技能时调用IssueOrder提交移动、攻击或治疗；选择技能后左键优先提交技能目标，否则左键通过ClickCell选择可见单位或在空单元格清除单位选择，空据点保留菜单入口；右键拖动继续用于地图平移。Tools移入ResourcePanel并在Summary右侧布局，UiGearncon使用nmage网格修饰显示八齿图标。Cellnnfo与ContextPreview正文保留四周留白，高度随正文增长，CaptureTrack固定留在框内。两个面板沿用位层Panel nmage，调整九宫格倍率以收细边框。独立Cellnnfo按 infoCell 查询当前据点和单位，HoverCell先刷新只读信息再判断是否允许行动预览；退出地图、模态时隐藏。村庄内点击单位只选择单位，不设置SelectedBuilding；没有可见单位的据点格打开据点菜单。普通移动、攻击、治疗及散射由HoverCell只读预览，合法Tile点击直接进入既有指令队列。攻击站位通过Reachable与AttackError选最低合法消耗，路径采用即时四邻 B* 直探、遇障分支与延迟恢复，不保证最低路径开销；原 A* 保留在 CrownBoardRules.PathAStar。ContextPreview独立接收射线并避让目标/HUD。ShowConfirmation仅在存在己方存活且未Acted的位位时确认结束回合，否则直接入队；预览不修改规则State或随机数。

`EnterBattleStageGroup` → `CrownStages.CreateBattleStage` 保存启动快照 → 
nitializeBattle.Load` 解析DataApi → Component → System → 行动、经济、棋盘和战斗规则。

**选择、群体指令与地图导航**

`CrownBoardController.nnteraction` 保存selectedUnits、selectedSkill及手势状态。左键只选中可见位位或清空选择，长按左键显示序列化SelectionBox并框选己方可见位位；非技能目标模式下右键短按提交订位，长按右键和中键拖动平移。释放在遮挡Un上不提交地图命令。`CrownMapNavigation.ScreenEdgeDirection` 从 UiApi.CursorEdgeDirection 读取实际鼠标约束最外沿方向，战斗与地图编辑器共用。范围包含顶部 HUD，屏幕最顶部触发上滚；底部最后可达热点像素触发下滚。框架比较系统热点坐标与实际 ClipCursor 矩形，避免 Unity 坐标取整及 Game View 缩放错位。普通 HUD 命中不阻止最外沿平移；文本焦点、模态阻挡及拖动/笔画仍阻止推进。导航只改变界面坐标，关闭重置手势与选择。

`CrownGroupOrderRules.MarchPath`调用既有Path的nearestReachable模式，在剩余移动预算内搜索可达且可停留的格子；以到鼠标目标格的曼哈顿距离为首要条件，同距依次按路径费用、行、列稳定选择。地形阻挡、断路、占位、终点保留或超出预算时均选择最近合法终点；原格最合适或完全无法前进时不生成移动。严格Path默认行为保留。Build按选择顺序生成池化CrownUnitOrderPlan，前一终点及已排队/在途终点进入保留集合；攻击或治疗优先寻找合法站位，不能进入射程时复用最近可达终点移动。占地由 CrownUnitCsvData.FootprintWidth/FootprintHeight 定义，CrownUnitFootprint 统一以左下格为 Anchor；编队保留完整终点占格，未知敌军不进入规划阻挡，真正移动仍经ValidatePath与原受阻链路校验。

预览和提交共用上述规划，绘制各支路径与终点虚影。提交保存Path，普通移动、攻击和治疗不设置SequentialIntent，BattleSystem扫描并同时启动不同单位的合法移动；移动完成的后续攻击返回原指令队列。技能仍使用SequentialIntent等待既有移动及表现结束。执行前复核回合、归属、目标和路径，死亡或失效目标跳过而不消耗攻击动作；历史和事件仍由CrownActionRules统一处理。

`CrownNavigationCache.MapInfo` 按地图、单元格、移动层和据点信息分层维护邻接、通行开销、最近可用锚点、连通分区及建筑逆向 G 场；某个覆盖格不可通行则该锚点不可通行，否则取覆盖格的最大成本。加载时按逻辑版本和内容指纹恢复或生成磁盘快照，详见[地图单元格与寻路缓存](../../Gameplay/map-navigation/map-navigation.md)。缓存不保存单位占位，地图地形或建筑占地变更时失效。`CrownBoardRules.Path` 从对象池借用 B* 工作区，每次重建可见占位投影；不可通行目标先查询同一连通分区的最近可用锚点，超出本次移动范围时在合法边缘结束搜索。自由直探、碰障分支与侧向恢复仍受预算和完整预留占地限制。已有建筑 G 场可由 `CachedLowerBounds` 借用以裁剪不可达分支，不为单次预览生成全图距离场。战略 `PathBStarQuery` 与 `MeasureBStar` 保留完整查询及最近终点排序；到达目标时允许直接返回有效非最优路线。数组与队列随工作区复用，回池清除战局、配置、预留格和 G 场引用。

`CrownUnitFootprint` 提供完整矩形的包含、相交、距离、边界与几何中心。地图 Y 向下递增，左下 Anchor 的占地向右、向上延伸。模型、移动虚影、编辑器预览与投射物挂点从该几何中心应用既有 MapOffset；占格不会再次缩放模型。攻击网格、威胁、治疗距离、技能扫描及可见性使用完整占地，位移路径仍保存锚点序列。生产先检查整个占地能否放入据点，失败后复用 DeploymentCell 的按圈挤出；宽单位位于地图边缘时也能从邻近合法锚点开始搜索。

源图等比重烘焙遇到紧边时，动画帧的 `RasterPadding` 登记原画幅四边额外的透明像素范围。生产单位与工作台按原画幅像素密度解释扩边后的运行图，保留现有 Scale 与 Offset。站立预览的 `PreviewRasterPadding` 同步到移动虚影和地图预览，并沿用原站立预览配准。重烘焙影响的射击交点写回 `CrownAnimationData.ActionSettings.LaunchOffset`，投射物系统与工作台沿同一镜像中心计算左右发射点。

## 3. 战斗结算链路
### 3.1 位场战斗开始与结束
CrownBattlePolishAssets通过CrownBuildingEditing.Translate将各地图出生主城向横向外侧平移，BattleLayoutRevision=1确保幂等；林岭中部配置Hill。Hill/Mountain的Cost统一-1，部署、寻路和An共用FootprintCost；地图与全部出生配置已验证，预览由共享适配器即时生成。

地图作者数据以SpawnPoint标记2×2出生村庄，Owner表示玩家槽位，Food/Gold是空槽位村庄的独立产出。CrownSetupRules.ActiveMap始终派生开局地图：启用槽位复制为Headquarters并绑定阵营/等级模板，关闭槽位复制为Owner=-1的普通村庄且保留产出；不修改原始作者数据。关闭玩家的初始部队不加入对局。出生村庄与实际主城均固定四格。

CrownMapCatalogEditor的PlaceSpawnVillage画笔放置village-spawn-4，支持Owner、Tier、Food、Gold配置及整体移动；CrownBuildingEditing拒绝重复槽位、越界、地形非法或不符合出生模型结构的配置。出生模板沿用稳定ID，唯一基础模型为Crown_Settlement_Unoccupied_Fort；所有地图读取CrownSettlementLayout_unoccupied_fort的中立及四阵营土堡外观，尺寸、偏移、染色与道路读取同一正式布局。CrownHeadquartersAssets.UpdateVillageAndIncome通过Editor序列化修正旧拐角模板，VillageIncomeRevision记录基础产出迁移；ApplyVillageIncomeReduction按迁移规则换算并取整，保持幂等，大本营不参与。大本营的基础产出和每级增量由 CrownRulesData.asset 提供，安装或更新大本营美术与村庄目录时沿用该配置。村庄新建时使用玩法模板的默认产出，地图实例可独立配置。CrownAdditionalMaps 给已迁移目录补建地图时同步换算种子收入。预览通过CrownMapPreview从真实模板即时绘制。

ApplyVillageIncomeReduction按版本顺序将目录迁移至修订3，重复调用不再次修改产出；ReducedVillageIncomeRevision3将降低后的基础产出四舍五入到相邻档位，中点向上取整。大本营不参与迁移，CrownAdditionalMaps对新生成的地图种子应用同一修订。

初始化地图位位和建筑状态；大本营失守、灭军、个人投降统一由CrownActionRules.Retire处理，回收该玩家部队、取消订位、剩余建筑中立化，保留玩家身份与历史。CheckVictory先处理所有个人退场，再计算存活队伍；一个队伍胜利，零队伍平局。按FirstPlayer循环序位越界完成整轮，关闭/败退者跳过，先手退场仍保留完整轮界。返回初始Group卸载BattleStage并移除Component。
全部兵种可占领。CrownBuildingState的CaptureOwner/CapturePoints为村庄进度权威，位位CaptureProgress/CaptureBuilding为现有An与界面的投影；RefreshVillagePresence只维护VillageArrival到达顺序和当前驻军的进度投影，不在移动、攻击或驻军更替时清除建筑进度。SettleVillageCapture统一在回合初检查驻军：原进度方已无同队驻军时清零；本方合格驻军独占且没有敌方或中立守军时推进；双方共存时保留进度。CaptureCandidate仍按同队最先到达者决定推进玩家，同玩家替换驻军接续，独占换方时由Capture重建进度归属。普通有主村庄直接拒绝占领；中立村庄且全村无敌军/中立守军时，己方BeginTurn调用SettleVillageCapture推进占领，达到阈值后易主，繁荣归零。敌方大本营沿用同一开始结算入口。

BeginTurn在延时区域效果后、SettleVillageCapture之前调用SettleVillageProsperity，结算所属玩家已有村庄繁荣；首次己方回合也执行，刚占领村庄保持归零，到下次己方回合开始才参与增长。EndTurn不再结算繁荣。本次收入读取回合开始更新后的繁荣度：有敌军时减少，否则增加，并限制在合法范围内；敌军驻留、繁荣耗尽且无友军才中立化并清订位。Foodnncome/Goldnncome对普通村庄按Prosperity乘CrownRulesData.ProsperitynncomePercent计算累加百分比，再作用于地图基础产出并整数取整；详情的总加成读取同一规则字段，大本营不受繁荣影响。Buildingnncome将繁荣加成后的粮金收入装入池化TaskContextCrownVillagenncome，按已完成科技的Villagenncome响应及其TaskKeys执行同步Task；TaskOnceCrownVillagenncome读取MinimumProsperity、FoodMultiplier、GoldMultiplier、FoodBonus、GoldBonus，分别累计通过门槛的倍率和固定加成。ProjectBuildingnncome先对倍率结果统一向下取整，再加固定加成；农业行会由CrownAgriculturenncome图配置普通村庄的繁荣门槛和食物加成。自由市的门槛和倍率来自有类型黑板。Task只写本次结果，结算统一入账；预览nsPreview=true，算法相同，不改变战局或RNG。大本营与中立建筑不触发村庄回调。建筑详情从当前据点状态读取繁荣度、占领点和占领方。

哥布林掠夺由 CrownActionRules 的正式繁荣与占领提交结算。繁荣奖励读取实际减少量，拆除奖励读取清除前的成品建筑数量。同次繁荣清理和中立化共用一次奖励。压力归属取仍驻留的最早敌对玩家部队，占领取执行者。CrownTechnologyRules.RewardPlunder 通过既有科技修正和资源批次更新黄金及战斗记录。

占领成功设置CaptureCelebration，SettleVillageCapture在每个据点的“占领完成”之后紧接生成该据点的“村庄庆典”，并清除庆典标记。CrownPresentation在插旗落地后让棋盘提交疆域传播，等待实际传播结束才推进到烟花；多个据点逐个完成插旗、蔓延、烟花，随后继续其他回合开始事件；每村庆典平滑平移镜头至占地中心并共用升本礼花与声音；主城升级演出保持当前取景。CrownBattleLog对无Actor的庆典按拥有者或事件格可见性设置ObserverMask。RestoreVillageState将旧占领进度按新旧阈值折算，初始繁荣清零。新字段随现有JSON状态序列化。

### 3.2 回合或阶段推进

独立争点采集实例在回合末效果结算后、下一方回合开始前检查场景独占资格。常规对局由 `CrownActionRules.CheckVictory` 结算阵营胜负；持有 `PointScenario` 的局部对局由争点裁判给出胜方。两种入口共用单位移动、攻击、治疗、技能及回合效果。[争点采集规则](../../Gameplay/point-simulator/point-simulator.md)

回合身份横幅沿 `InitializeConfiguredPlayers → CrownTurnBannerController → AnnouncedTurnPlayer/AnnouncedOwnTurn` 接入。新局和换回合先保持待播状态，已有回合开始事件照常演出，随后播放身份横幅。Board、BattleSystem与AiSystem在待播期间限制新指令；横幅等待和播放不额外阻断地图导航。播放保留UiBlockers并标记TurnBannerUiBlockers，完成或取消成对释放，镜头入口通过MapNavigationBlocked保留其他模态阻挡。回合结算与伤害事件不由横幅重跑。详见[回合开始横幅](../../UI/crown-turn-banner/crown-turn-banner.md)。

BeginTurn在现有经济、恢复、订单与行动重置流程内派发所属召唤物。先Validate施工，按单位Id排序；已到期先撤离，再完工并保留受伤生命，设置从完工回合起的寿命，释放施法者；随后每塔每己方回合最多执行一次行为Task，无目标亦消耗当次机会。敌回合和己方回合末不派发。完工、退场与攻击经原 CrownBattleEvent/Presentation 队列，保留玩家当前镜头；跳过只消费视觉事件，不重跑规则。本地换手的回合开始演出使用进入回合玩家的观察知识。

CrownObserver.nsSpectating按零本地参与者派生全 An 观战。观战Player始终返回CurrentPlayer，包括EndTurn进入的回合开始演出；本地模式仍遵循PresentationPlayer/HumanPlayer。该玩家编号决定资源栏和私有命令的归属，战场单位与据点取自当前战局或演出帧。Board顶部同步标明该玩家；CanControl持续为false，An沿原CrownAiSystem自动提交，模态沿UiBlockers暂停。所有控制方式均自然换回合；存在败退本地玩家时仍保持本地观察规则。
初始库存读取 CrownRulesData.InitialFood/InitialGold。首个己方回合保留库存，不结算收入与修复；后续回合由 SettleResources 结算。顶部资源栏读取 CrownArmyState.Economy.Resources 已提交的库存、NetFood/NetGold 与补给占用及容量。主城收入按基础产出与等级增量计算，普通村庄读取地图配置；预估使用已知归属与主城等级。本回合接受升级时立即刷新等级、补给和收入预测，实际收入仍在回合开始结算。旧升级订单沿原回合结算流程完成。军队保留供 AI 与回合反馈使用的 IncomeFood/IncomeGold；修复费用只在本次结算结果与资源预测中使用。

升级完成追加“主城升级”事件，记录拥有者和建筑。观战时表现玩家跟随当前玩家，复用表现快照与跳过流程。大本营配置的 `UpgradeAnimationKeys` 按源等级引用 `CrownAnimationData`，逐帧图片、UV、时长、Scale、Offset 和事件沿正式 Sequence 与资源租约读取，既支持图集区域也支持独立完整帧。播放时隐藏静态模型并保持镜头位置，结束后按所属和等级重绑模板。归属着色由 `CrownPlayerColors.SourceProfile` 识别源旗帜布面，保留建筑主体材质；升级未新增独立 Stage 或演出管理器。

升本声音读取Upgrade-Mallet与Upgrade-Fireworks资产的Sequence.Events，按同一PresentationTime计算帧和循环次数，通过CrownAnimationEvents.Crossed去重、补发跨越事件。事件经通用声音Task读取黑板中的资源键与音量，木质敲击使用现有随机参数池，声音通过AudioApi播放并归入CrownEffects组。暂停时不发出新声音，已经发出的位次声音保留自然尾音；建设进入庆典、自然结束或跳过不会停止这些句柄，也不因跳过补播未触发声音。切换动画或战斗事件重置帧状态，Prune清除已失效句柄；页面隐藏、关闭或销毁时显式停止并清空所属句柄。

图集Scale/Offset由Editor安装器读取首帧与上一等级模型Alpha包围框配准，统一该序列的画布宽度、地基位置，不改图片像素。Crown_UnitDye新增来源4处理共和国主城青蓝布料，来源3仍仅用于受击白色叠层；村庄材质按_BannerProfile选择主城红/青布料或原有屋顶规则。

BbxCommon.MessageHandler.Dispatch使用SimplePool的临时监听快照，并在回调前检查监听仍注册；Un在Changed回调中Hide退订不会修改正在枚举的集合。新监听从下一次派发开始，清空监听立即阻止尚未执行的回调，重入使用独立快照，异常时finally归还容器。nMessageListener转发复用同一公开派发路径；公开接口及生命周期保持不变。


CrownMovementRules.TryStart 在合法性检查后立即通过 CrownActionRules.Execute 提交静默移动，位置、移动消耗、沿途路点、形成与可见性使用正式规则更新；后续寻路与占用查询直接读取终点，原格立即释放。池化 CrownMoveFlight 只保存出发格、实际走过的路径、时钟与速度。隐藏阻挡沿正式 Move 停在最后空格，动画路径截断到实际终点。Tick 仅推进和释放动画，并将附带攻击或治疗从当前逻辑位置重新排入 Commands，不重复提交移动或补扣移动力。本次移动产生的事件轨道等自身移动动画完成后再播放，避免同一单位的反馈与移动冲突。共用 CrownActionScheduling 继续检查活动参与者及后续目标；独立移动和攻击并发，SequentialIntent 保留先后，全局操作和回合交接等待活动轨道完成。

每次提交由CrownPresentation.Capture建立池化CrownPresentationTrack，真实规则仍逐条调用CrownActionRules.Execute；已结算事件、表现帧、动画选择与投射物保存到该记录，不被后续命令覆盖。CrownPresentation.Tick逐记录推进表现，较旧知识不能覆盖较新知识，参与者之外的视觉状态不被另一段行动收尾重置。间接效果结算后若出现共有参与者，则播放记录按原提交顺序等待前置交战；攻击、治疗和技能仍只结算一次。普通攻击按目标检测，散射使用可能落点范围，技能沿现有只读目标预览或范围网格判断，不消费战斗随机数。真人与AI走同一规则，未增加AI战斗豁免。

CrownMovement 仅保留 Foot 与 Mounted，飞行通行沿 IgnoreTerrain 规则。MovementSpent 保存本回合消耗，MovementRemaining 统一供 Reachable、Path 和 ValidatePath 使用；路径发起时逐格按 FootprintCost 扣除，不随动画推进或完成重复结算。已提交终点阻止其他单位停靠，不再在动画抵达时做终点竞争回退。攻击、治疗和原地待机设置 Acted；BeginTurn 重置 Moved、MovementSpent 与 Acted。移动余额仅根据 MovementSpent 计算，不根据 Moved 补造消耗。结束回合清除选中和预览。

`CrownEconomyRules.BeginTurn` 顺序执行效果到期、回盾、位位再生与村庄回血、收入、行优先修复、旧升级订单、玩家研究及生产进度、既有位位Acted/Moved重置和新兵部署。所有兵种（含英雄）的征募订单、界面与 AI 完成时间预测统一调用 `CrownEconomyRules.RecruitTurns`，统一无生产等待；`Recruit` 先沿 `DeploymentCell` 为整批预留不重叠的合法位置，全部可部署才扣费并经 `AddUnit` 创建；不写入建筑订单、剩余回合或已支付升级费用。征召资格及部署只按候选落点检查单位占格，敌军占据建筑的其他格时仍可征召。旧征兵订单仍由 `DeployCompleted` 重试。RecruitmentUsedThisTurn记录每建筑本回合是否已安排队列，所属回合开始重置，取消与完成不重置；同批数量仍取科技修正。主城升本通过 CrownEconomyRules.Upgrade 统一校验，扣费后立即提升等级并记录原有完成事件，征召额度独立；征兵只拒绝既有征兵订单。科技研究使用 CrownArmyState.Progression.Research 独立状态，不占主城订单，也不受征召额度限制。CrownTechnologyRules.Start / Advance / Complete 沿原扣费与回合结算应用科技；每位玩家同时研究一项，取消只清研究状态且不退款，取消建筑订单不会清研究。研究进度仍受主城敌军占用影响，玩家败退时清理，表现快照按值复制。CrownVillageController.ShowBusy同时读取订位与RecruitmentUsedThisTurn，立即出兵后仍播放沙漏。Deploy以Acted=true创建新兵，因既有位位重置早于部署，回合开始出生的新兵也保持不可行动。指令的Player和Revision拒绝旧输入；回合开始直接进入Ready；存在事件时使用通用Presenting演出，结束后恢复Ready。Presenting延后正式执行其他指令，保留本地其他位位的预读输入。
资源预测通过 `CrownResourceRules` 提交到每玩家的 Resources，顶部资源栏读取净收支，AI 通过 `CrownEconomyRules.PreviewNextTurn` 读取 `SettlementPreview`。预估与 BeginTurn 共用 SettleResources，计算两种收入、修复与余额；正式结算提交修复生命与经济结果，预估不修改单位、队列或随机数。修复按行列排序且受资金约束，临时单位列表由 SimplePool 分配并在 finally 归还。收入按当前据点归属、繁荣度和已完成建设估计。

QueuedIntent/QueuedOwnTurn 仅属于瞬时 CrownAction：Board 允许本地本人回合演出期间提交其他单位意图并去重；CrownBattleSystem 按共用可用性规则执行独立动作，移动发起时立即提交逻辑位置。排队意图执行前复核玩家、OwnTurn、当前 Revision 与路径。普通演出结束保留队列，结束回合、终局和组件回收清空；规则 API 仍拒绝直接在 Presenting 执行，由共用调度管理提交阶段。

升级时播放建筑图集，Upgrade-Mallet与Upgrade-Smoke循环，完成后播放Upgrade-Fireworks；村庄庆典复用同一礼花资产。静态Rawnmage读取通用帧的图集区域和配准；木槌柄端配准保存在各帧Offset中。图集保持原尺寸，以归一化SourceUv保留非整数像素边界。独立的帧间隔常量、硬编码握点和直接播放锤击/烟花的分支已移除。

### 3.3 伤害与治疗结算

随行单位在同一攻击组中逐击结算，沿用整队的生命、护盾、行动与反击窗口。`CrownUnitModelCsvData.Modules` 按绘制顺序声明成员，分号分隔，每项由成员 ID、帧名前缀与攻击 ID 列表组成，字段间用冒号，攻击之间用竖线。可选第四段指定其他成员出手时的固定姿态。例如猎人条目末尾的 `Companion=command` 让伙伴出手时的本体使用同级 `-command` 帧，随攻击动画一起预加载。出手者由当前模型和实际攻击确定。行军由 `PoseMovement` 按整条路线的累计时间取帧，成员依次错开一个步行周期的等分时长，跨格不重置。预览及正式战斗通过 `CrownUnitModelRules.CaptureModule` 记录 ActorModelId 与 ActorModuleId。飞扑在起手前记录使用，首击致死不执行追咬，同回合放狼仍受行动限制。

`CrownAnimationData.AdditionalDependencies` 按原动作帧名的末段匹配同画布成员帧，随动画租约准备。战场由 `CrownUnitController.PresentAction` 将前移和残影应用到出手者，额外成员用池化条目绘制。响应出手的成员停在原位并暂停待机计时，收招或中断后恢复。其余成员照常待机。移动与受击共享单位位移。旧攻击事件缺少来源时使用合成帧。放狼后独行模型与独立灰狼沿用单体路径。

反击预览从武器可用性取得装填状态。技能失败提示按原因键分流，显示文字由本地化提供。英雄恢复修正使用实际贡献升级的标识和展示信息。单位的 ImpactStyle 选择默认命中特效，升级的 HitAttackId、HitVisual 和 BlockedMagicVisual 控制附加反馈。投射物的 LaunchClearance、TrailOffset 和 MistTail 控制发射与拖尾。

猎人追踪以施放者的单位实例区分。伤害事件通过攻击表 MarkSkillId 和 ConsumeMarkId 关联施加与消耗标记的技能，先将猎物加成计入减伤前伤害，实际命中后才消耗撕咬加成。消耗后保留围猎和到期信息。范围预览只读，副目标以主击受击前的朝向判定。飞扑由主动普通攻击拆成两次接触，共用一次行动，第一击完成后检查目标是否还活着。回合内发动记录同时约束稍后登场的受控灰狼。召唤关系绑定主人实例，满月退出和主人死亡时分别清理。参见 `CrownMarkRules`、`CrownFollowUpRules` 与 `CrownCompanionRules`。

猎物的新增和消耗通过命中事件中的 SpellStatus 同步到表现副本。放狼事件保存主人离身后的属性、护盾和起跳格，在召唤事件开始时切换主人模型。飞扑后击采用 0.16 秒的接触偏移。围猎、穿透、飞扑和有效恢复由命中表现标志区分。

[CrownBoardController.Hunt](../../../../Assets/Scripts/HighLevelWar/Ui/Controller/CrownBoardController.Hunt.cs)复用战场区域特效池。箭尾使用弹道的实时位置与切线，穿透冲击从主击的范围事件批次定位受击者。标记跟随姿态头点，灰狼扬尘跟随脚点。灰狼跃出用时 0.4 秒，扬尘尾段持续 0.22 秒。

战斗预演通过 `CrownCombatRules.PreviewSnapshot.Read` 创建独立的单位副本。`CrownAttributeRules.BindPreview` 将已就绪且归属一致的有效属性复制到副本，保留副本的战场关联，属性失效或来源不匹配时仅重建副本。预演沿路径更新朝向和坐标，保留当前回合已经结算的枪阵护盾。

威尔的 `will-armor-piercing` 通过 `CrownPassiveAttributes` 对物理攻击提供 `ArmorPenetration`。攻击构建取该比例与攻击图配置的较大值，剩余护甲向上取整。预览、反击和 AI 快照共用攻击构建结果。战锤兵的科技与威尔的升级共同授予 `technology-republic-armor-shred`。威尔的升级设置 MountSkillSourceOnly，优势只来自被动。破甲锤的 `RollRules` 筛选战锤兵普攻、威尔普攻和飞锤，目标原始护甲达到5点时提供一层优势。出站 `RollRules` 的可选第十段 `TargetMinBaseArmor` 默认为0，表示没有护甲门槛。`CrownUnitStats.BaseArmorOf` 读取护甲属性的基础值，未投影的单位使用配置护甲。攻击预览、实际结算和 AI 观察均使用该值。地形、科技、临时护甲及本次攻击的破甲比例不改变判定。

铁匠行会的 `MinimumBaseArmor` 由 `CrownTaskInputs.Source` 读取。`CrownAttributeSource.MatchesIdentity` 用当前形态的护甲基础值判定，忽略科技和临时加成。

`CrownAttackData.BuildForTarget` 在治疗其他受伤单位时读取施疗者的 `MissingHealthHealing` 科技修正。按治疗前缺失生命乘以修正倍率，四舍五入后同时增加治疗上下限，再应用目标的受疗修正。自疗跳过该加成。`CrownHealingRules` 的预览和 AI 估算在有战场状态时使用同一目标载荷，读取后归还对象池。

帝国猎杀与恐蝠飞扑共用 CrownSkillPounce。占地外沿决定候选范围，按施法者锚点平移距离排序，允许与自身旧占地部分重叠。技能提交时按 RefreshActionOnKill 检查死亡记录中的目标及实际击杀者，存活施法者满足条件后重置 Acted、Moved、MovementSpent。

技能冷却写回后，SkillCompleted 携带本次死亡列表。主击或扩散击杀满足条件即减冷却，同一次施法不重复。DeathsSettled 按玩家派发科技响应，CrownTechAlchemy 按有效阵营状态和击杀归属增加食物。庆功宴逐个调用 CrownSkillRules.Restore，按真实技能来源检查 AllowedSpRecoverySources。

死亡路径伤害由 TaskOnceCrownDeathPathDamage 计算方向和路径。CrownBattleLog.CompleteFatalFlight 将同一路径的格位偏移写入原致死事件及待提交日志的 FatalTravel。CrownPresentation.HitReaction 按受击时钟采样抛物线和末段渐隐，替代普通受击后退。该偏移只参与绘制，死亡和占位仍由原结算负责。

`CrownActionRules` 执行城防攻击时按整块据点占地计算射程。`CrownSettlementDefenseRules` 逐击将当前城防和上限投影为零护甲、带 Construct 标签的目标，由 `CrownAttackData` 复用武器攻击构建、标签加成和优劣势。攻击沿用行动消耗与攻击轮事件，伤害写回据点城防并记录本次命中，归零即停止后续击数并解除敌对进入限制。

正教会、普世牧首和圣愚共用单位表的 `Orthodox` 标签，通过科技黑板的 `AllTags` 筛选受益单位。圣愚由北境王廷科技授予。CrownPassiveDamage 将受击监听挂载到受益单位。护盾结算后，若净生命损失足以致死，命中提交入口向目标派发 LethalDamagePending。CrownSurviveLethalHit 更新本次净损失和监听技能实例的 ReadyOwnTurn，同时为命中事件登记表现图。命中播放时 CrownHolyFoolImpact 的 Shader 与声音节点提交金光和音频；数值预览使用技能实例副本并跳过表现请求。

单位事件的 HpLoss 记录护盾吸收后分配给生命的完整伤害，治疗时记录带负号的完整治疗量。HpAfter 记录限制在生命范围内的最终值。飘字使用事件量，吸血蝙蝠将生命伤害与两类护盾吸收量相加后按技能比例向下取整。

厨师的「新鲜的食材」和「开膛破肚」在 DeathsSettled 时由 TaskOnceCrownDeathRecovery 逐个筛选死亡记录，沿用 CrownSkillRules.Restore 结算。每个被动按该批次实际增加的 SP 写入一条「SP恢复」事件，SubjectId 标识来源技能，SpChange 和 SpAfter 分别保存增量和结算后的数值。增量为零时不发事件。

人形厨师的「上等佳肴」通过 `werewolf-meal` 的 `AttackId` 关联技能专用攻击 `Werewolf_Cook_Normal_Meal`。`CrownSkillCatapult` 沿用治疗结算，攻击行显式指定 `Projectile_CookRoast` 和目标中心。`CrownPresentation.SampleActionPose` 按 `PlaySkillFrameSequence` 采样整段动作。第一轮通过 `CrownAnimationAimedOverlayPresentation` 在锅口播放 `Werewolf_Cook_MealFlip`，第二轮由原治疗事件的投射物接手。`Projectile_CookRoast` 在第二次上抛时绘制独立肉块。收锅帧自带烤肉，着色器在此期间隐藏独立肉块。再次扬锅时恢复绘制，出手声与发射同步。对于带表面材质的非光束治疗投射物，`CrownPresentation.ImpactAt` 取 `CrownProjectileFlight.SurfaceEndTime`，使表现快照、治疗雨和回复数字在命中余辉结束时一起生效。该技能在攻击行用 `ReactionAudioKey` 指定 `Crown_Sfx_Heal`，与治疗雨共用这个时刻。

异端审判通过科技表的 UnitModifiers 响应为所属玩家的牧师提供 MagicAttackBounce。普通魔法攻击在同一攻击组内按 Amount 与 Range 决定后继，沿 CrownSkillChainRules 选择敌军。每跳调用既有攻击载荷并写入上一目标足迹对应的表现起点。CrownCombatRules.Preview 在隔离副本上沿同一选敌规则计算弹射。

经院哲学沿用科技表的 Attributes 响应，按牧师单位身份和远程魔法攻击标签提供 MaxRange，由攻击档案统一读取。

背袭按双方占地中心的横向差及目标的 `FacingLeft` 识别背后。同列和未知位置不触发。`CrownAttackRollRules.FromBehind` 计算背后事实，`CrownCombatRules` 在每个攻击组首次命中前保存该事实，后续逐击重建伤害数据时继续使用它。预览在池化快照中沿用同样的取值和命中转向时机。`CrownAttackData` 的目标缓存比较背后事实，目标单独转身也能触发更新。

共和国刺客通过单位、攻击、阵营与模型CSV接入；共和国执政官沿既有通用单位行为和目标/位置评分招募使用。double-strike通过空参数CrownPassiveAttributes登记空来源，仅提供技能身份、图标与说明；实际打击次数仍来自攻击Strikes。CrownAssassinVerification 遍历拥有二连击普通攻击的单位，核对提示唯一，重复授予后属性来源仍为空且打击次数不变。


希腊火攻击以CrownAttackGreekFire构建，攻击分类仅保留Ranged，不含Physical或Magical；无视护甲，并在目标任一占格属于Forest时追加单次优势。CrownAttackData保存TargetTerrainMask，具体攻击、伤害边界、击杀概率、攻击预览及缓存均读取目标实际占格；因素快照保留地形掩码，CrownAiUnitInfo携带已观察目标的地形。位置无关兵种估算不假定地形，不把树林映射成单位身份标签。因素的标签和地形条件同时成立，枚举列表内部按任一项命中。

CrownAttackData.Explanations独立保存LocKey与ECrownAttackExplanationTone。TaskOnceCrownAttackExplanation仅注册说明，Bonus/Penalty/Neutral分别使用加成、减成与中性颜色，不写护甲或伤害。魔法与部分忽略护甲图在Build之后注册说明，CrownCombatPreviewDisplay及DescribeAttack共同读取；Build与回池清空集合。AI观察记录IgnoreArmorPercent，通过CrownAttackData.EffectiveArmor共用取整策略。

CrownBoardRules.TerrainArmor 与 BuildingArmor 属于地形增益，多格单位及忽略地形的飞行单位均不获得。AreaRegeneration 属于区域增益，检查完整占地与同队建筑的交集，覆盖多个格或多个同类据点只返回一次恢复量；飞行单位也可获得。CrownCombatRules.Armor的候选格重载供An使用。BeginTurn将VillageRegeneration与位位Regeneration相加，调用既有ApplySingle结算免费治疗，早于付费修复；PreviewNextTurn按同一回血量预测修复费用。旧VillageReduction字段及位置减伤入口已移除。
CrownBattleEvent记录HasDamageRoll、DamageRoll、DamageMinimum、DamageMaximum，HeavyAttack以long比较2×抽样值>上下限之和，使用盾血分配前的有效伤害；CrownAttackData.Process每次有效命中只生成一次伤害结果。治疗事件保留结算区间，溅射按科技倍率同步换算端点，不受缺血截断影响。CrownProjectileSystem.IsAttack 在治疗事件同时具有 HasDamageRoll 和 AttackId 时启用攻击表配置的施法动作、投射物和命中特效。村庄回血和再生同样播放恢复反馈，HasDamageRoll 为 false。

甘露和特供甘露沿用自身目标与黄金费用。CrownSkillRestore 通过可选的 HealingRangeModifier 查询科技提供的区间修正，宫廷特供使用该字段为两种马穆鲁克修正恢复下限和上限。甘露经 CrownSkillRestore 即时提交治疗事件，将实际回复的生命写入 HpLoss，并保存 DewHealingStyleId 和技能配置的 DewHealingAudioKey。CrownPresentation.ImpactAt 用同一落地时刻启动涟漪、应用生命快照及播放 Shared_Priest_Healing 的受疗配置，飘字随后读取 HpLoss。CrownBoardController.DrawEventTarget 在同一落地点沿受击音效游标播放技能自己的音频。受疗沿该配置的着色器替代帧规则播放，事件不携带攻击 ID。CrownBoardController.RenderDewHealing 使用当前姿态的头部标注和脚底支撑点定位，复用棋盘区域特效池绘制前后景。暂停、跳过及清理沿原战斗表现轨道执行。

单位动画运行帧的需求长边由正式布局MapSize、帧Scale与CrownMapZoom.Maximum相乘确定；CrownAnimationResolutionAssets沿原图导出并记录实际尺寸和hash，不再用较低的独立预览精度预算代替单位最大地图缩放。限定外观的导出保留其他外观既有产物，本次仅重导刺客帧。

动画资产保存单姿态、配准、事件及ActionSettings。普通攻击和瞬发技能在零时刻接触或释放；显式姿态步骤的帧与时间来自Task声明，CrownPresentation.SampleActionPose读取原事件组中的当前有效步骤及恢复段。独立特效与投射物继续按Sequence采样。CrownProjectileSystem先于BattleSystem更新，复用组件持有的CrownProjectileFlight，不创建弹体GameObject；轨道P(u)=A+(B−A)u+(0,4hu(1−u))，积分弧长并反求u，以实际飞行时长确定抵达。发射与命中位置沿身体、占地及镜像登记。

CrownPresentation.Tick使用原表现时钟驱动命中、飞行抵达与快照Apply。显式姿态步骤仅为实际有效敌军累计保持时间；声明可带同方向的第二候选帧，公共攻击结算在合法性检查与占格去重后按本次有效挥击序号交替选择，首击使用主帧，无效格不推进相位。未声明第二候选时保留固定帧，两个候选均在构建时核对正式姿态库，事件只记录最终单一帧。恢复结束和全部受击尾部结束后才收尾；普通攻击继续以动作、实际抵达和反应跨度的最大值结束。模态暂停冻结同一时钟，常态播放按实际秒数推进，跳过只消费已提交事件，ClearSnapshot释放资源、飞行和样式缓存。

弹道选择缓存于当前表现事件，帧或静态图资源随当前表现记录租用。帧序列从投射物行的 AnimationId 读取，沿发射后时间循环采样，帧事件止于抵达之前。Shader 沿同一飞行时钟取得进度和时间，属性表在绘制时直接应用。

非skip的Tick跨过完整事件时，会在Apply、推进Presentationnndex及清理旧Flight之前，通过组件的PresentationEventCompleting通知Board；Board按同一观察者和参与者可见性补齐旧弹体事件，音频输出仍留在Un层。自然结束保留刚补出的尾音播放，仅清理已结束句柄；隐藏或关闭页面仍停止声音并解绑通知。明确skip不补播旧声，重复绘制由原事件游标防止重发，组件回收清除通知引用。

治疗LightHealing/HeavyHealing使用独立资源与帧时序，按正式效果尺寸及地面锚点配准；自疗及溅射叶事件均走相同路径。事件RandomStrings为Audio.Key提供真人录音候选，CrownAnimationEvents使用独立System.Random注入黑板；通用声音Task经AudioApi播放，不推进战斗随机流。

CrownCombatRules.DamageFromStats共享攻击、反大型、护甲及减伤算术，在减甲、减伤及整数取整后统一应用最低伤害保障；普通攻击、反击、散射有效命中、预览及An估值共用该入口，仍先分配护盾损失；DamageBound从构建数据读取有效上下限；正式伤害由数据Process抽样并应用盾血变化，AI观察保留构建数值及可匹配因素快照。BaseDamage为无地形/建筑/临时效果的编成估值入口，不能代替正式位置预览。
每击按所选攻击计算基础伤害与标签组加成，应用对应科技属性修正后累加匹配组；同组同时命中多个标签时不重复加伤，反击与散射读取各自攻击配置。CrownAiAttackInfo 按攻击保存有效 BonusValues 快照和对应的不可变配置 BonusTags 掩码，估值按组匹配；派生攻击沿 DamageBasis 继承标签组及伤害倍率。CrownAttackCsvData.Validate 在加载期构建 BonusKinds，将已知修正通道与额外配置组去重，结算循环不分配临时集合。攻击资料与单位说明通过 CrownAttributeRules.BonusTargetTags 用本地化“或”连接同组标签，预览因素同组只显示一项。基础构建Task配置通用物理保留护甲、魔法忽略护甲；投石车引用通用物理图，不获得持盾劣势。重锤兵图按IgnoreArmorPercent减少本次有效护甲并向上取整，破甲锤科技授予被动，通过RollRules对原始护甲不低于5点的目标提供一层优势。输入护甲包含地形及适用的友方村庄护甲。统一攻击数据保存来源减伤与优劣势因素，Process按数据进行取整及最低伤害保障。在有效上下限之间抽样，先扣护盾再扣生命。`CrownCombatRules.ResolveAttack` 仅在非散射普通攻击组结束后检查反击。双方存活且占地相邻时，仅选中的主目标能反击一组。横扫等普攻附带效果不会改变主目标，也不会让副目标代为反击。技能复用攻击组时保留 `skill` 标记，单体攻击与链式攻击的每一跳都跳过反击。`CrownAttackRules.Available` 按当前 `AttackIds` 顺序选首个可用攻击，装填期间跳过需要装填的方式。与 `Select` 共用的 `Matches` 要求有效射程覆盖相邻目标，排除技能专用、治疗、间接和散射攻击。指定攻击也要通过筛选。带 `Ranged` 标签的普通吐息保留原攻击分类，反击减伤照常结算。普通攻击预览与实际结算共用反击选择规则。AI 对普通攻击评估反击风险，强力攻击、飞扑和猎杀技能的评分不扣除即时反击损失，猎杀后续的普通攻击仍评估反击。预览使用池化快照，不改真实盾血与随机状态。散射不放回抽样，全部命中后统一处理死亡。治疗可跨同队玩家，同目标可多次受疗；施治者消耗自身行动，不恢复护盾。CrownPresentation只消费提交事件，跳过不重算规则。
`CrownBattleLog`随成功行动提交History，事件发生时记录日志文本及参与者名称；中间收集器使用对象池。死亡名称在位位回池前捕获。演出事件包含Strikenndex/StrikeCount，提前击杀仍保留配置的原计划攻击次数。历史与表现消费分离，跳过和速度不会重复写记录。己方私有命令由 CrownBattleLog.CanRead 筛选。

`CrownRuleDiagnostics.Enable(state, true)`可为当前对局显式开启权威开发日志；默认关闭，仅Editor或Development Build实际支持，普通发布构建返回false。开关不序列化，重新创建状态后默认关闭。日志写入Console而不进入玩家History或待播列表。

`CrownActionRules.Execute`在真实执行前后记录`[CrownRule]`摘要，包括请求/动作修订、当前修订、玩家、阶段、各据点主人、已建阶段与路线/槽、累计和预占额度、订位及已付成本，以及各军队的资源、收入、支出、己方回合数和来源nD集合。成功新动作再按原Events顺序输出eventnndex与committedRevision、固化ObserverMask/CellMask；拒绝动作不把旧事件重新标为本次结果。

据点Start/Cancel/CompleteDue/Clear沿原Snapshot→Record提交点记录事件前后位据点及所有军队的该据点来源命名空间，包含明确清除原因。清除事件的after仍在旧主人正式改变之前，最终归属由动作after摘要证明；未处于动作PendingLog内的直接规则调用标记direct及actionRevision=none，仅以ruleRevision定位。收入在CompleteDue之前提交，完成前后资源摘要可核对未补发收入；主动取消及清除也可核对成本不返还。摘要对象沿原ObjectPool复用，JSON立即生成后归还，快照临时摘要立即清空，不持有第二份权威状态；缺失阶段或来源集合仍可记录，不能遮盖原规则拒绝。
事件记录观察者可见性以及规则提交的参与者朝向。演出按事件进度应用朝向，出手者在事件开始同步，受击者在命中时同步。隐藏参与者继续受可见性限制，跳过使用同一批事件推进到结果。反击共用所选普通攻击的姿态与命中表现。时长由动作及抵达时点确定，同一参与者的行动限制与镜头导航独立。

每个CrownAnimationData随Crown数据组实例化并Load，以nd登记DataApi；Unload仅释放仍指向自己的键。候选Task和随机选择规则保持不变，CrownAnimationChoices缓存所选资产；帧通过ResourceApi、声音通过AudioApi播放。音效已嵌入同一资产，不再运行时连接独立CSV。

`CrownPresentation.Style`读取攻击配置的`Ranged`标记，并结合当前动作与投射物事实生成`Crown.Presentation.IsMeleeAttack`；无弹道的即时命中仍按远程攻击分类。`CrownAnimationActionPresentation`先匹配近战位移，再匹配远程动画显式配置的 Recoil 黑板参数。后坐沿人物朝向反向采样，只影响显示位置。攻击声音沿`CrownAnimationData.Sequence.Events`配置`CrownAnimationSound`及`Audio.Key`。弓箭单位、英雄和威尔箭塔的射箭候选使用`Crown_Sfx_BowRelease`，手枪骑兵与射击军的发射帧分别使用 `Crown_PistolShot_Single` 和 `Crown_Streltsy_MusketShot`。两者由攻击表的 `CrownAnimationOverlayPresentation` 复用枪口 Shader，动画资产以 `FrameEffectOrigins` 提供各自随朝向镜像的枪口位置。火箭食人魔发射帧使用`CannonFire`，攻击表的 Overlay 使用炮口偏移，命中层对齐目标模型中心。

FrameAnimationSequence.Events 是唯一帧事件配置入口，每项保存 Frame、TaskKey、Parameters 及 RandomStrings。底层 FrameAnimationEventInvoker 应用参数后，业务注入保留字段，再通过 TaskApi.RunImmediate 执行；跨帧判定与事件游标继续由 CrownAnimationEvents 和原业务播放路径管理。TaskContextCrownAnimationEvent 派生底层 TaskContextFrameAnimationEvent，增加 Actor、Interaction、CombatEvent 和投射物字段，回收时调用基类清理。CrownAnimationSound 绑定具体 Crown Context，内部共用底层 TaskOnceFrameAnimationSound，经 IFrameAnimationAudioOutput 交回业务音频策略保存 AudioHandle；通用 FrameAnimationSound 图绑定通用 Context。Context 回收不截断已开始的声音；暂停阻止新事件，跳过不补播，页面隐藏、关闭和销毁停止原分组声音。

CrownAudio.Play的Move、Magic与落空Heavy提示走现有拟音资源映射，对应旧Crown_Sfx合成音文件已移除；CrownAudioAssets.Build不再生成这些退役文件。保留音效以稳定合成类型标识生成，避免删除条目后改变其他提示音。界面提示仍通过Crown_Sfx_与cue拼接读取，资源清理不能仅凭没有完整字符串字面量引用判定其废弃；动画事件继续使用自身黑板音效键，不改为按兵种挑选声音。

Hit组的轻重候选各保留一个CrownAnimationSound首姿态事件；轻受击使用Crown_Hit_Light，重受击及致死使用Crown_Hit_Heavy，不使用随机声音池。致死沿同一重受击资产、资源、声音与配准执行，再渐隐。无独立死亡姿态、动画组、事件或资源依赖；死亡规则与日志仍沿权威战斗生命周期结算。

Stone 字段引用 Crown_Projectile_Stone，散射石弹按动作配置尺寸缩小50%显示；弓弩复用Arrow键、法师复用Spell键。空格散射仍飞向已提交落点，抵达显示碎石效果；伤害数值反馈附着于实际受击位位。简化模式保留飞行。

CrownPresentation.BattleFrame 保存行动前、事件后及行动结果的表现状态。帧保存据点归属、等级、耐久、繁荣度、占领进度、已提交疆域和界面需要的资源及订单字段。单位盾血继续由逐击事件更新。

独立移动发起时已经结算规则位置，CrownMoveFlight 不再逐格改写权威数据；界面以独立动画时钟显示路径。遭遇阻挡反馈等待自身移动动画完成，再使用事件捕获的最后空格。占领、治疗和能力的视觉反馈继续读取已提交事件和表现帧。最后事件显示最终行动状态；正常结束、跳过、失败或卸载释放快照，不重复提交规则。后续独立命令的记录不会替换当前轨道。

`Damage`与`DamageFromStats`返回减伤后的均值；`RollDamage`使用战局RandomState和NextRandom均匀抽取DamageBound给出的整数闭区间，每个实际命中独立推进。`Preview`调用不抽样的Exchange，实际Resolve抽样，散射命中同样抽样；Un与An只读取均值估算，预览不改变随机序列。各兵种伤害上下限与攻击次数由攻击配置决定。

CrownPresentation.FeedbackSeconds控制反馈时长，治疗与攻击/反击/散射共用命中后停留；Tile.Animate共用飘字样式、文本框及上浮效果。治疗组与命中特效组由攻击CSV关联，轻重施法与友军效果，支持自疗。动作与飞行移动按动画资产的Events触发Task，普通声音使用共用模板；地面移动没有PlayFootstep回退。AudioApi负责音量/并发组与句柄生命周期，来源许可随Sound各目录保存。AudioApi仅在运行模式启动声音；编辑模式下Play与SetBgm返回无效句柄，Prewarm不创建驱动或声部。动画事件编辑器验证捕获Task输出参数，不代表已实际试听。

绿色治疗粒子由轻重治疗及萨满共用十二张独立绘制透明图，上方持续生成、错时下行闪烁消散，整图Offset保持固定。效果索引由正式Sequence累计时间计算，ReactionSeconds覆盖完整效果时长；复苏之风与牧师治疗沿目标 Impact 路由。生命恢复使用目标命中特效，治疗结算与共享和萨满治疗 Impact 静音。萨满的施法动作仍使用自身的帧音效。动作如潮在举剑首帧播放「闪光施法」。经验结算通过 CrownHeroRules.SettleDeathExperience 为实际升阶生成独立表现事件，沿战场可见性规则播放。CrownAnimation_Hero_Level_Up 用首帧事件播放「短施法音」，与动作如潮共用脚底锚定的金白光柱叠层；CrownAnimationRules.PrepareCurrent 提前准备叠层及帧音效。区域爆炸的结果播完后，升阶独立计时。两种授勋在成功时由 TaskOnceCrownSkillKnighthood 按技能的 AnimationGroup 给受勋单位排入同类叠层事件，Knighthood 表现复用金白光柱并在首帧播放「闪光施法」。

牧师沿用Crown_UnitDye的阵营染色，红源披肩与饰边由正常染色mask处理，不再被牧师专用白化覆盖；_PriestWhite仅对源图中低色差、较明亮的linen区域混合象牙白，保留白内袍。linen判定使用染色前的色差与亮度，避免将染色后的衣袍重新判成白布。

散射规则仍在既有CrownAttackGroup中同步提交全部落点、伤害及死亡日志。CrownProjectileSystem在首个散射事件收集同组ScatterEventnndices，复用组件内的固定ScatterProjectiles数组，使全部石弹共享释放时刻，各自保留由Task求出的FlightSeconds。CrownPresentation在每颗石子的ScatternmpactAt更新该格盾血；ScatterFrameIndex仅推进连续已接触事件前缀，保证后序石子先抵达时表现帧不倒退。ScatterDuration逐颗预留反馈或完整死亡时间，批次等待最晚结束后一次推进到ScatterEndnndex，全部致死目标在此期间保持可见。表现不重新抽样；跳过沿同一已提交日志收尾。攻击、反击和散射事件Kind使用稳定内部值，显示名称才通过CrownLocalization本地化。

投石动作nMP-CAT-Primary通过既有CrownProjectileStyle图的两个输出分支读取Gravity=12.5、ArcHeight=1.5、FlightTimeScaleMin=1、FlightTimeScaleMax=1.25。TaskOnceCrownProjectileStyle使用HasProjectileEndpoints和Y向上格坐标先求基准时间T0，按端点及CombatEvent稳定字段哈希采样倍率s，T=T0*s，再由vx=dx/T、vy=dy/T+g*T/2反推脱手速度。重力在各石之间保持一致，实际弧顶可以高于基准弧顶。相对于相同端点和弧高的g=2弹道，时间为40%～50%；具体公式见投射物Task图集文档。输出一次拷贝后Context回池，CrownProjectileFlight按解析运动方程推进、到达时精确置End；没有固定飞行时长或逐石子的独立时钟。Gravity缺省0、两时间倍率缺省1，兼容旧资产。端点、模式、速度、加速度、时间和接触标记在Context或Flight回收时清空，Task节点两倍率回池恢复1；常态动画、模态冻结及跳过共用原表现时钟，稳定采样不推进战斗随机流。

技能通过目标校验后按目标格更新施法者的逻辑左右朝向，同列及即时自体技能保留朝向。方向传给技能目标 Task 和姿态声明，用于风车剑舞等方向选择。事件记录规则提交的方向，画面按事件播放及镜像。

哥布林臼炮以普通单位配置接入招募，FootprintWidth/FootprintHeight配置单格占地。选择、部署、寻路、射程及命中去重沿用CrownUnitFootprint。正式布局、预览和发射点对应同一占地中心，攻击载荷标记SkillOnly。主动技能通过CrownSkillCrossCells生成正交距离提示区，再复用CrownSkillAreaTargets随机抽格与CrownSkillCatapult结算；TaskOnceCrownSkillCells的ManhattanDistance只改变悬停区域，施放距离保持原规则。CrownSkillRules.Execute统一提交行动，并按技能配置登记可再次使用的所属回合；哥布林臼炮没有技能冷却，仍消耗攻击行动且不施加装填状态，伤害上下限读取关联攻击配置；空地射击照常成功。随机区域落点不限制队伍，定向PoseSteps保留敌军过滤，多格单位沿公共结算去重。AI只在区域内存在敌军时选择这类射击。关键入口为TaskOnceCrownSkillCells、CrownSkillRules、CrownCombatRules；编辑模式回归入口为CrownMortarVerification.Run。

冲锋由科技Attributes响应授予独立主动技能；范围与执行分别注入黑板，共享CrownSkillChargeScan子图。通用TaskOnceCrownScan按配置的通行/停止地形、单位标签任意或全部匹配、敌我关系及主体通行规则只读扫描，输出Distance（含碰撞格）、TravelDistance、EndX/Y、HitId、HitEnemy、HitMatchesTags和StopReason等事实到指定前缀的double黑板族；每次扫描全量覆盖输出，不命中也写默认值，ID与坐标校验为int32整数。输出键字符串由池化节点缓存，黑板写入仍走公开API。方向查询借用ScanPreview约束可见性，隐藏单位不影响预览终点或身份，效果提交节点拒绝预览写入。CrownSkillCharge使用既有算术/Compare/Selector按距离计算倍率和击退量，另用Scan检查击退路线，再由通用SkillMove及SkillDamage节点提交移动、命中、载荷抽样和固定反伤；森林与长柄条件由扫描配置和图分支表达，节点中没有冲锋特例。载荷与输入在位移前验证；位移再次复验完整占地/通行/占位。共享伤害保留护盾、准备/完成回调及死亡归属，地形反伤无单位来源；费用和最终死亡处理仍沿原技能入口。

关键入口：`TaskOnceCrownScan`、`CrownSkillCharge`配置图、`CrownSkillRules.Execute`。AI消费通用查询输出的FilterAiCells/AiCells；冲锋图配置为仅选择敌军碰撞方向，不在AI中按技能名重新扫描。

冲锋与击退沿既有HasDisplacement/DisplacementOrigin事件和正式动作组输出，表现Task提交Displacement缓动/弧高及Echo的跟随标记。冲锋零延迟切换平枪姿态并加速，起步虚影同时采样，作者资产时长与到达时刻一致。命中目标沿普通攻击的转向规则面朝骑士；PushDistance 表示每格冲锋距离提供的击退格数，乘积在完整占地、地形和边界扫描中截断。不同距离沿正式资产配置保持相同演出时长。冲锋共享的区域伤害按接触命中解析受击样式，即使击退落点受阻也保留普通攻击的视觉后退。所有伤害统一经 CrownPresentation.ResolveHitReaction 解析受击姿态、样式、时长和存活结果，资源准备与 CrownBoardController.DrawEventTarget 直接使用同一结果。存活分支按原规则播放受击并恢复待机；致死分支沿同一个命中时钟使用重受击姿态渐隐，伤害事件完成时释放视觉单位。疆域伤害也使用该入口，普通反应被抑制时不受击，但致死仍执行同一渐隐回收分支。死亡日志只更新知识与结算记录，不请求Hit资源、不绘制、没有动画时长或回溯去重。CrownUnitController.Present 将事件位移与受击自身的 Motion 叠加；冲锋绘制不再在 Pose 之后调用会恢复待机的 Animate。`CrownPresentation.DisplacementImpact`将相邻且参与者相同的目标位移技能动画与区域伤害沿原表现时钟合并消费：击退开始即应用伤害，目标受击与位移同时采样，结束跨度覆盖位移和受击，原始日志及结算顺序保留。`CrownAnimationChoices.PrepareCurrent`预备两事件资源，`CrownBoardController.DrawEventTarget`以伤害载荷显示受击反馈、以位移事件采样轨迹。主体与虚影共用既有事件时钟；技能图的目标位移通过PresentationValueKey将Scan.Distance复制为事件独立数值快照；动画入口在作者参数注入后发布Crown.Presentation.HasValue/Value，样式缓存包含该值。ChargePush表现图用既有比较/算术节点按作者资产的距离边界、起始比例与斜率夹紧映射到Echo.Scale，再由TaskOnceCrownAnimationFollowEcho.ToScale控制OutCubic放大，透明度保持线性渐隐；无值旧事件使用原作者比例，受阻时仍使用原始碰撞距离。缩放、跟随位移与清理共用原事件时钟。目标后退时只偏移骑士虚影，骑士本体停留。未提交新样式的既有抛投保持原弧线。暂停、跳过、资源准备及回收沿原表现作用域，未新增帧驱动队列或UI持有的Task。

巨角抛物的选格和执行共同读取 `CrownSkillTossRules.Plan`。技能结算先验证并提交整批镜像位移，再为每名目标运行落地伤害载荷。抬角事件通过 `AreaResultCount` 持有位移和伤害事件，通过 `AreaFlightSeconds` 指定同批落点和伤害的显示时刻。棋盘从该姿态首帧开始采样所有飞行，施法者使用自身占位绘制。

闷棍在 DamagePreparing 为本击载荷写入攻击加值和眩晕期限。CrownAttackData.Process 将加值并入原伤害及其上下限，共用一次护甲、护盾与生命结算，对存活目标施加眩晕。

攻击溅射沿原DamageCompleted事件挂载：[攻击溅射Task图集](../../../Task/TaskGraph/CrownDamageSplash.md)。CrownAttackData.Process保留本击Roll+Bonus和DamageScale，应用DamagePreparing确定的倍率及反击修正后写入CrownDamageEvent.PreMitigationAmount；该值不包含主目标护甲、来源减伤、护盾或剩余生命截断。溅射技能通过既有CrownPassiveDamage监听，CrownDamageSplash同步图在主目标占地中选择距攻击者完整占地最近的单格为中心；距离相同按CellAt顺序取首格（左下向右、逐行向上），副目标占地到中心格的曼哈顿距离不超过Radius才命中，逐单位遍历去重。副目标按各自正式攻击载荷的Armor和来源减伤计算，沿ApplyEffectDamage共享入口处理盾血、归属、日志与延迟死亡；不再次运行伤害准备中的攻击抽样倍率，PreMitigationAmount保持零以阻止递归。单体战斗预览保持原只读主目标估算，不额外预测周围单位损失。

半猛犸与持剑军士共用 `CrownAttackMammothSweep`。构建图提供深度、上方、下方和侧向动作键及左镜像标记。`CrownDirectionalAttack.TryResolve` 按攻击者当前模型占地确定横扫跨度，上下取宽度，左右取高度，再由 `CrownSkillAreaRules.Side` 居中覆盖攻击侧并向两端各延伸一格。预览以计划终点和主目标占地计算覆盖格，正式命中以实际占地调用相同的矩形解析。横扫被动通过 `UseAttackArea` 改用该矩形，`Multiplier` 配为1，各敌军独立处理减伤和近战格挡。主事件携带 `AttackPoseGroup` 与 `AttackPoseMirror`，动作按普通攻击时钟回到攻击前的朝向。

`CrownBattleLog.CompleteAreaBurst` 将本击副目标结果归入主事件的 `AreaResultCount`。`CrownPresentation` 在主攻击的 `ImpactAt` 一次更新本组生命与护盾，棋盘使用相同的命中时刻绘制受击和伤害数字。`IsMultiStrike` 将有方向动作键的攻击排除在普通连击队列之外，连续横扫逐击播放各自的一组结果。

横扫按目标方向选择动作键。`CrownAnimationRules.Action` 优先保留显式 `Pose`，否则用 `AttackPoseGroup` 查当前模型的 `ActionGroups`，只在模型匹配且通过条件 Task 的 `Action` 候选中选择。未提供键、没有映射或无合法候选时使用本次 `AttackId` 的 `AnimationGroup`。事件缓存区分方向查询和普通查询，预载与播放复用同一结果。默认攻击配置错误仍会报错。

`CrownDamageSplash` 依攻击标签筛选。格里兹克的 `grizzik-chain-blast` 与 `grizzik-ranged-splash` 分别处理近战和远程爆破，两者均包含友伤。拥有两种爆破的融合单位分别登记两个被动，每次命中只匹配对应攻击类型。读取旧战局时按当前单位配置补齐远程技能、恢复监听，并从队列及监听中清除已撤销的近战或远程爆破被动。半猛犸的 `mammoth-splash` 继续只选择敌军。

连环爆炸在主击日记上保存中心格和受阻方向，伤害仍在同步攻击提交中只结算一次。主击在接触或投射物到达时显示，副目标的扣血反馈、受击、死亡和音效沿所属表现轨分阶段推进。连爆采用独立的传播时序及位置取样，不消耗伤害随机流。空邻格照常传播，越界及攻击者占格方向只播放首段。战斗棋盘复用区域特效池及音频并发，跳过或离开表现时沿现有作用域清理。

### 3.4 Buff与状态结算

CrownStatusCatalog 按战局索引科技的 StatusSource 和技能效果黑板中的 SourceDisplay，属性来源按来源键或施法者前缀提供图标和数值。限时技能状态从技能表读取 StatusDisplay、StatusValue 与 StatusNegative，合并同一施法产生的主副效果。CrownBattleMigration 在属性投影和首次挂载被动之前分别迁移旧来源与旧召唤物技能。反序列化、复用、被动授予和先天技能表更换后重新核对。

`CrownBattleState.CellEntered` 按地图坐标订阅。普通移动逐步提交位置，冲锋按实际步进、抛掷和传送按落点结算。占用索引失效后，同步监听者通过 `MessageData.GetData<CrownUnitState>()` 读取移动单位。多格单位仅通知新覆盖的格子。技能离场时应解除订阅，战斗回收时统一释放。

枪阵由 `CrownFormationRules.BeginTurn` 在所属方回合恢复护盾前判定。出生、研究完成、移动及邻居死亡均不触发重算。变更归属时移除该单位的枪阵来源。疲劳达到阈值时保留可序列化的属性来源，只更新受击掷骰规则和观察缓存。

`CrownBuffRules.Dispatch` 通过 `TaskApi.RunImmediate` 派发战斗事件。纯静态订阅序列首次按完整图执行，之后按事件键选择响应。没有匹配项时跳过响应，有动态输入、条件、同键多个监听或当前上下文已挂载相应监听时沿用完整图。被动和科技独立响应。永久属性来源替换按新旧来源限定兵种的并集校验场上单位和招募投影，有无条件来源时校验全部兵种。

暗夜祝福与精良武器复用 CrownBuffRules.SetTimedAttributes。ExpiresAtSourceTurnStart 按 SourcePlayer 判定，重复应用覆盖同一来源。旧换装来源缺少时限时，CrownAttributeRules.Bind 按持有者与当前科技补登记期限。解除疲劳仅清理疲劳层和属性来源。零工期自动召唤物按 LastActedOwnTurn 防止重复行动，最后一次自动攻击机会结束后由 OwnTurnEnded 撤离。

`CrownBuffRules.AddTimed` 接收单层属性来源、施加单位、回合数、图标、说明、增减益标志和层数上限。每个目标按 `buff:` 加来源 ID 合并，默认一层。重复施加沿用较晚的到期时间，按上限累层并记录最近施加者。固定值按层数相乘，Legacy 倍率连乘，其他层的百分比按层累加。按目标的所属回合末到期，在自己回合获得时计入当前回合。通过 `SetTimedAttributes` 与 `CrownAttributeRules.SetTemporary` 只登记一条生效来源。`RemoveTimed` 按原始 ID 移除，驱散或到期同时撤销对应属性修正。已有技能继续使用 `skill-status:` 来源以及各自的施法方开始、目标方结束或攻击后消耗规则。

`CrownBuffRules.CollectVisible` 将单位效果写入调用方复用的列表，只补全展示副本。计数未达阈值的疲劳、首次反击、消耗标记与成长计数不占图标。组装、拆卸、战场楷模保留等待生效阶段。技能来源取 `skill-status:` 后的技能 ID，瞄准的移动与武器修正合成一项。枪阵、强行军与青春永驻读取科技配置。授勋、换装、摆摊、生命汲取、临时护盾、引导与召唤从已有属性来源或单位字段派生显示，不另建计时器。

`SameStatus` 按图标和正负类型归并，通用 `buff:` 记录还要求来源键相同。`DescribeStatus` 对单层状态显示本地化效果、在场来源与适用的解除条件。多层状态只显示增减益类型、总层数和一份效果说明，中毒与流血各自汇总有效记录的 `EffectAmount`。`RemainingTurns` 区分持有者回合末、施法者回合初和待激活的时点。引燃、流血和中毒的 `Stacks` 保存剩余结算次数，`DisplayStacks` 将单条记录按一层展示。通用限时效果直接读取实际叠层。

精良武器的 FineWeapons 动画开启 PlaySkillFrameSequence。技能事件按帧时长选姿势，表现跨度取动作与三层特效时长的最大值。CrownAnimationPairedOverlayPresentation 从 Overlay、TargetOverlay 和 TargetBackdrop 读取砧面火星、金锤和光柱。CrownAnimationRules 预载三项 Impact 与换装后的待机动画。CrownBoardController 在目标反馈更新后分别采样光柱与金锤，独立记录帧事件进度。CrownShaderFromConfig 读取下落高度、角度、击打时刻及火花参数。第二帧通过 CrownAnimationSound 播放 Crown_ForgeAnvil。换装节点把目标快照写入技能动画事件。CrownPresentation 在 InteractionBackdrop.Delay 到达时应用快照。Forge_WhiteColumn 复用出生光柱的第 3 至 12 帧，首帧播放光柱声。UniformScale 同时缩放宽高，普通征募沿用原配置。

精良武器沿用 TaskOnceCrownSkillWeaponLoadout 的 weapon:werewolf-fine-weapons 属性来源。CrownModelMatch 以 RequiredAttributeSourceId 选中军士的 _Forged 模型，优先级介于默认人形和满月狼形之间。横扫、贯穿、霰弹射击和霰弹扩散分别在 ModelIds 中列出对应换装人形与狼形，CrownSkillRules.MatchesModel 统一控制展示、主动施放和被动分发。重复换装替换同名来源，共用原技能实例与冷却。

霰弹射击通过施放格黑板的 SpreadPassive 引用霰弹扩散，查询时校验被动的 FanBehindPrimary 与 AttackId。提示和伤害共用 CrownSkillAreaRules.NearestCell、BehindPrimary。瞄准时将接触格与地图内的后排格写入 HintCells，将后排矩形经 AimArea 传给攻击事件。后排不加入可选目标，扩散伤害仍由原被动结算，烟线数量及落点不参与命中判定。

青春永驻在技能完成事件中为两种甘露共用一个临时攻击来源，重复施放只刷新来源，并在单位所属回合结束时移除。沙漠之舟由骆驼被动监听己方回合结束事件，以单位占地距离筛选友军。原事件上下文按技能来源和目标收集已处理目标，重叠范围只恢复一次。关键入口为 CrownBuffRules.Dispatch、TaskCrownPassiveListener 和 CrownTechnologyEffects。

毒素从 `CrownSkillCsvData.PassiveBlackboard` 读取每层伤害、剩余回合与叠层上限，并共用 `CrownHitPoison`。新施加的每层毒素在命中或近战反施时记录施毒者受剧毒科技修正后的伤害。持有者在 `DamageCompleted` 保留原有命中施毒，在 `DamagePreparing` 对攻击自己的敌方近战攻击者反施一层。攻击组以已处理目标去重，反施先于本击的护盾、护甲和死亡结果。目标所属回合开始时，`CrownBuffRules.TickLifeLossLayers` 按中毒和流血在列表中首次出现的顺序处理，每种状态汇总当前损失并调用一次 `CrownCombatRules.ApplyEffectLifeLoss`。各层独立计时，到期层参与本次合计后移除。合并事件取最后一个贡献者，累计损失达到当前生命时则保留达到该值的来源。满层时刷新最早到期的一层，旧快照的超额层在下一次施毒时收敛。关键入口为 `TaskCrownPassiveListener`、`TaskOnceCrownHitStatus` 和 `CrownBuffRules.AddLifeLossLayer`。

疲劳待机复用模型表`ActionGroups`的`Fatigue=实际动画组`请求映射，不新增模型字段。`CrownAnimationRules.IdleGroup`依据单位存活、疲劳和实际映射选择请求组；未配置映射时保留普通待机；当前构装体不配置Fatigue组，沿普通Idle播放且免疫疲劳。已配置组必须为Idle类型且含两张不同帧。控制器组切换复用原准备与释放流程，受击恢复和表现资源准备沿同一选择。既有表现快照使第三轮演出完成前仍显示原状态，结束后使用已提交疲劳，所属回合清除后恢复。关键入口：`CrownAnimationRules.IdleGroup`、`CrownUnitController.UnitStatus`、`CrownUnitModelRules.ValidateCatalog`。当前模型映射覆盖帝国长矛兵、弓箭手、侦察骑兵、征召农兵、剑士、法师、骑士、飞龙骑士、长弓卫队，共享牧师及共和国持矛民兵、持剑民兵、普通及塔盾持弩民兵、长戟兵、战锤兵、公民骑兵、手枪骑兵、飞马骑士、刺客及共享猎鹰，以及北境猎人、边防军、射击军、维京人战士、维京人持斧战士、苦修士、冰女巫、半猛犸、北极熊、僧侣战士、正教牧师、冰霜巨龙、冰霜双足飞龙、熊骑兵与波耶铁骑，以及哥布林小子、掷矛兵、重装哥布林、萨满、大祭司、食人魔、蝙蝠、重装野猪骑士、食人魔战士和野猪骑士，以及艾略特、罗宾汉、威尔、卡尔全部等级，共六十六套外观、七十一条模型规则；威尔五级大篷车规则与本级普通规则共用人物疲劳组，移动仍使用原车队外观。

疲劳Edit Mode定向验证通过模型黑板中的科技、最低等级及升级条件准备隔离场景；英雄等级与升级项经AddUnit的正式Startup配置初始化，先断言生产模型选择。召唤塔按实际施工/完成状态与继承升级准备条件；模型行先形成快照再执行异步准备，避免跨等待枚举注册字典。各模型用弓箭手真实攻击，构装体断言零计数及普通待机，其他模型累计疲劳，以覆盖飞行目标，按正式IdleFrameInterval推进双帧，并核对行动中断后与受击恢复仍使用本模型疲劳组；具有移动替换外观的模型经MovementPresentation起止事件、资源准备和Controller绘制验证移动及恢复疲劳人物，结束或失败均恢复场景科技并回收实例。入口：`CrownFatigueVerification.RunAnimationRouting`。

原始攻击的`CrownDamageEvent`同步借用原攻击Context，攻击附带溅射将受击副目标加入同一去重集合；重复溅射及主副目标交叉覆盖不重复累计。借用引用随伤害事件回池解除，未新增 Task 图；固定派生溅射沿原比例伤害结算，不重新掷伤害。

疲劳计数由`CrownUnitState.Buffs`中的`Fatigue`记录及其`ReceivedAttackRounds`保存，未达阈值时只存计数，达到阈值后登记唯一临时入站优势属性来源。攻击Context复用自身去重集合收集实际命中的单位，整组结束后统一累计；独立技能攻击也完成该边界，治疗和环境效果伤害不计。所属玩家的`OwnTurnStarted`清理其单位的计数与来源，中立单位沿中立回合事件清理。复制与序列化保留Buff及属性来源，回池清空；预览在隔离副本累计，缓存同时检查目标疲劳标志，避免盾血未变时沿用旧因素。链路：真实攻击组结束提交计数，现有入站RollRules提供优势，所属回合开始清除。关键入口：`CrownCombatRules.ExecuteGroup/SkillImpact`、`CrownBuffRules.RecordAttackRound/Dispatch`、`CrownAttackDataCache.Get`。 构装体被动由单位CSV的SkillIds授予，复用CrownPassiveAttributes通过AddedTags登记Construct身份；疲劳入口按有效标签跳过计数，属性投影重建/绑定时移除遗留疲劳Buff及其来源，覆盖晚授予与保存恢复，不按单位ID分支。入口：CrownBuffRules.IsFatigueImmune/ReconcileFatigue、CrownAttributeRules.ForUnit/Bind。

可注入的延迟区域由CrownBattleState.DelayedAreas唯一持有，CrownSkillCsvData.DelayedArea解析EffectBlackboard为阶段/效果规格；创建时捕获规格、归属、创建者ID及所属回合期限，注入不刷新期限。AreaStages的每个阶段以阈值、形状、半径、SpriteKey、可选AnimationKey及可选BurstAnimationKey配置；原四项和五项声明仍合法。AnimationKey引用正式FrameAnimation资源，帧与时长由CrownAnimationData序列定义；范围阈值沿原阶段参数；球体强度与注入事件在CrownAreaEffectController中沿既有表现时钟采样，由AreaEffects条目复用，不新增战局计时器或随机抽样。

区域爆炸事件按捕获的注入等级选择BurstAnimationKey，经AreaBurstTask指定的CrownDelayedAreaBurst图同步提交对应等级的十二帧Impact动画及末帧渐隐参数。CrownAnimationChoices在原事件作用域缓存输出并由PrepareCurrent准备资源，CrownPresentation 将既有 EventCameraPanSeconds、动画序列与 FadeOutSeconds 尾段纳入跨度；UI 先沿 PanToEvent 将镜头移至球心，再使用扣除镜头前置时间的本地时钟启动爆炸与音效。模型按捕获阶段的范围半径和形状持续扩张并渐隐，保留原十二帧序列和资源作用域。炸裂引用直接读取本局创建区域时捕获的正式技能规格。关键入口为CrownDelayedAreaPresentation.Resolve、CrownAnimationChoices.AreaBurst和CrownBoardController.RenderDelayedAreas。

技能经CrownSkillRules与CrownSkillDelayedAreaCells/CrownSkillDelayedArea两图分别只读查询和提交；QueryCells的validateCell隔离全局可用性和目标拒绝，避免脚下存在不可注入的球而禁用其他合法格。CrownDelayedAreaRules.OwnTurnStarted在所属BeginTurn中按创建ID处理到期球，当前足印遍历自然按单位去重，通用Building标签排除建筑单位（当前瞭望塔），不把IsSummon等同建筑；固定魔法伤害沿ApplyAreaDamage的减免/准备/护盾/死亡事件，治疗沿ApplyArea的接收修正与封顶。创建者无需存活，不伪造单位或继承普通攻击属性。

区域创建/注入/爆炸快照随CrownBattleEvent进入现有BattleFrame，Board读取演出状态，跳过不重复规则结算。每颗球的区域爆炸头事件通过 AreaResultCount 登记其后全部正式结果事件，包含伤害、治疗和死亡等派生结果，日志头同步保留该边界。回合横幅 pending 期间不推进或投影爆炸，横幅结束后沿原队列逐球播放。CrownPresentation 在爆炸中段一次应用整组结果并发送 Changed，保留致死单位的可见性供同步反应，组结束后回收死者并跳至下一球；伤害与治疗反馈由原正式结果事件提供，UI 不重新调用规则结算。Retire清所属区域，EndBattle及Component回收清全部；保存/克隆保留期限与独立规格。入口：CrownDelayedAreaRules、CrownCombatRules.AreaEffects、CrownEconomyRules.BeginTurn。

CrownChannelRules 按存档中的引导类型选择共享策略，管理行动限制、SP 恢复、目标校验、回合推进及中断清理。祈祷在回合开始时结算，汲取在回合结束时结算，施工在召唤物完成建造时结束。施工期间锁定移动与攻击；普通受伤保留，位移偏离原点、施法者死亡或塔架丢失会经Validate清除并移除未完工塔，不返还已付SP。威尔的初始技能表只授予施工，技能配置不再提供主动取消施工项；中断仍复用CrownChannelRules.Cancel。开始、结束及中断事件用ChannelStateCaptured/ChannelAfter在各自事件边界更新视觉状态，不直接泄漏最终权威状态。升级提交时仅刷新施法者正在引导的未完工召唤物，已应用的升级按标识去重，生命增量按属性差额应用。

强行军出生响应登记SpawnMovement与ConsumeSpawnMovement双Buff及临时属性来源，到期记录首个可行动己方回合。CrownAtOwnTurnEnd通过ConsumeSpawnMovement清理到期配对与来源；移动及受阻不清理。普通移动按实际进入的格子派发事件，零位移和受阻未进入的格子不派发。普通装填到期仅处理AttackBlocked。恢复只读取当前配对Buff记录，不重放出生事件。An下一己方回合威胁预测保留新兵奖励，排除将在当前己方回合末到期的奖励。
攻击表的 ReloadTurns 指定需要装填的攻击会被禁用几个完整己方回合。Reload 必须与 ReloadTurns 是否大于零一致，射击军火枪及手枪骑兵的手枪均读取各自攻击行的配置。单位的 Buffs 保存装填状态，NextAttackTurn 投影最晚到期时刻。CrownBuffEvents 在攻击完成后执行 CrownAfterAttack，该图按上下文 AttackId 读取当前攻击的 ReloadTurns，到期回合为 OwnTurn + ReloadTurns + 1。射击后进入装填，按所属回合推进并在到期时移除；小刀不触发也不被装填禁止。CrownExpireBuffs在所属回合触发，中立按Round处理。图同步执行、关联Context独立池化；状态、表现及An复制Buffs，回池清空。
### 3.5 位位创建与销毁

单位出生或重新绑定时，`CrownAttributeRules.Rebuild` 从所属玩家的 `CrownTechnologyIndex` 取得科技修正和受伤响应。研发完成后，`CrownTechnologyRules.InitializeCompletedTechnology` 使该玩家的招募投影失效，更新己方现存单位，再结算阵型。科技索引不写入存档，按已完成科技的次序生成，同类修正以首个符合条件的来源为准。预演和普通数值变化复用已有结果，标签、模型或攻击配置变化时重新筛选适用项。位置、存活状态和本次攻击的命中条件仍在结算时判断。

出生、移除、死亡、位置提交和移动演出开始/结束通过 `CrownUnitChanges.Notify` 更新战局持有的非序列化 `UnitChanges`。出生在单位加入正式集合后通知，死亡在伤害结算到零生命时通知，撤离及死亡清理在回池前通知，移动到达或异常终止在移除飞行记录后通知。负载只保存单位标识，预览副本不绑定权威战局。`CrownBattleComponent` 回收时先 MakeInvalid，再释放单位与地图；UI 沿 ModelWrapper 的 Show 生命周期消费，不参与规则结算。

瞭望塔的AlternateUpgradeIds和AlternateAttackIds为成对分号列表，映射继承后的火枪与希腊火；未匹配时使用默认箭矢。CrownSummonWatchtower经Selector进入三个独立Sequence，分别限定当前攻击并选目标，随后交给原正式攻击组。两种改装的完成模型使用独立动画布局，发射帧沿原完整帧烘焙加入原画派生的枪焰或喷口火焰；飞行和命中使用独立序列，沿CrownProjectileFlight及原事件时间轴播放，无额外弹体GameObject。原投石攻击与升级不在当前配置中。

完成塔由 CrownUnitModelCsvData 的 CrownModelMatch 同时读取 State、Upgrade 与 ExcludedUpgrade，精确区分默认箭矢、火枪、希腊火以及瞭望、射击孔、加固组合；每个合法组合唯一命中独立 VisualId，施工费用升级沿用对应外观。各布局的主阁楼形状、无武器上层瞭望台、扩建与全石质加固由独立主体源表示，不由高优先级通用武器外观覆盖。各外观的完整帧、旗帜变化、时序和事件直接由对应动画资产保存；挂点与塔身使用正式配准。发射偏移、枪焰角度和 SpriteFacesLeft 依据各完整源图登记；同武器家族通过专属 Impact 组的通配 VisualId 复用命中特效，飞行仍按原 Projectile 资源键选择。

实例属性投影仅暴露召唤物当前选定的AttackId，检查面板、默认攻击分类及AI观察不会获得未解锁武器。该选择随属性快照复制，重建、重绑及回池清理；兵种静态定义保留可用攻击目录。希腊火以Other损伤类别配合Ranged标签表示，避免额外授予魔法科技收益；无视护甲仍由构建图决定。

瞭望塔基础生命与护甲读取 CrownUnitCsvData。WILL-REINFORCE 通过 SummonChanges 增加生命上限与护甲。WILL-LOOKOUT 通过 SummonAttributes 增加射程，通过 UnitModifiers 的 SummonLifetime 延长持续时间。WILL-PORTS 提高 Strikes 和 ScatterCount，同时降低每发伤害上下限。WILL-MUSKET 在基础攻击上增加伤害和射程，希腊火沿用基础伤害。即时召唤与施工共用 CrownSummonRules.Create 和 Complete。出场或完工时按召唤定义和继承的寿命增量写入到期回合，完成实例保留既有的召唤者来源、武器和到期状态。中英文升级描述分别从对应升级的效果黑板读取数值。

召唤物沿 CrownEconomyRules.AddUnit 创建，复用单位池且不占补给。自动型召唤物由 BehaviorTask 行动，受控型由所属玩家指挥。已完工塔可在施法者死亡后保留实例属性并存活至期限，所属玩家战败时清除。自然到期是撤离而非战斗死亡，不产生击杀奖励。飞锤返回及多发箭/石共用现有投射物、逐击结算和表现时钟；普通单发与多发都通过同一绘制入口保持比例及旋转。

AddUnit 配置实例标识、定义、所属方和坐标后，先同步派发 UnitCreating，经 CrownBuffEvents → CrownOnCreating → TaskOnceCrownUnitTags 为 IsSummon 定义登记 identity:summon 实例属性来源，动态附加 Summon 标签；瞭望塔属于该类。随后初始化英雄及技能、应用拥有科技、绑定最终属性并初始化生命护盾、加入战场，最后派发原 UnitSpawned → CrownAfterSpawn 创建后事件。实例标签参与科技筛选及属性重建，不修改静态兵种标签；来源同标识替换，沿原单位保存、恢复和对象池清理链路管理。标签来源与数值来源共用现有属性框架，先合并身份再筛选数值效果。创建时尚无运行时施工元数据，不以该数据识别召唤物。

铁冠王的入场由召唤快照进入既有战斗表现队列。模型 `Spawn` 路由选择欢呼或烟雾，`CrownAnimationRules.PrepareCurrent` 预备入场帧、待机和叠层。欢呼复用征召光柱叠层与正式首帧音效，烟雾从待机 Sprite 的支撑轮廓定位，并由入场配置驱动淡入。演出时钟覆盖完整叠层，播放结束回到待机。召唤结算和出生任务仍由原入口处理。
物理受击使用动画资产的Hit组配置轻重受击；CrownPresentation.IsHeavyHit按实际生命损失占有效最大生命的比例判断，护盾损失不计入阈值。致死事件直接选重受击候选，沿同一命中时钟采样、渐隐并回收显示实例；动作跨度覆盖完整反应，后续死亡日志不重复播放。显式姿态多目标攻击保留此前目标的反应尾部，下一次挥击不截断仍在进行的1.2秒受击。

受击预设由 `CrownAttackCsvData.HitType` 提供。提交攻击组、召唤攻击或技能伤害的 Task 节点可用 `HitType` 覆盖，继承值解析后经 `CrownDamageEvent` 写入 `CrownBattleEvent`，派生溅射沿用原命中或采用节点覆盖。预设只选择表现，伤害分类及减免沿各自原结算路径。物理受击按原档案选择受击帧、击退和音效，火焰及其余元素轻击使用对应受击姿态和击退，冰霜及闪电重击保持当前待机帧。致死命中优先播放已配置的专用死亡动画。战斗表现时钟驱动目标反应、帧和音频，场上多个目标独立取当前贴图。材质 `Crown_ElementalHit` 从该帧的透明度采样轮廓，在 Shader 中选取火焰接触点、冰棱上表面和放电边缘。音效沿用战斗音频输出和句柄清理机制。

CrownAnimationChoices按Revision、Presentationnndex、组、外观及受击/死亡目标nD固定动作候选，使用独立System.Random从候选中抽取，不消耗战斗随机流。Visualnd覆盖塔盾升级外观；Pose沿用身体配准、朝向、染色及遮挡虚影，不裁切到位格。声音Task通过CrownAudio.PlayAnimationSound调用AudioApi，显式使用Loop=false，归入CrownEffects组，各条声音按自身配置的音量独立播放。帧跨越时补发已到达的声音一次；不可见目标不发新声。页面阻挡、事件切换、整段完成或跳过均保留已发位次声音的自然尾音；ResetReaction默认仅剪除失效句柄，播放新声前也清理失效句柄。AudioApi在实际播放结束后回收声部；页面隐藏、关闭和销毁以stop=true停止并清空残留句柄。

声音生命周期由真实AudioApi播放句柄管理。CrownBoardController.PlayAnimationAudio保存实际播放返回的句柄；普通动画结束、切换事件与快照释放只重置帧游标并剔除已结束句柄，不停止仍在播放的位次音效。页面隐藏、关闭或销毁才显式停止并清理句柄。实际运行验证通过公开战斗入口、Board播放入口和命令队列观察AudioSource播放位置及Presenting→Ready切换，另验证页面Hide后的释放；不注入音频驱动或构造私有播放记录。该验证证明播放生命周期，不等同于音频内容及混音主观试听。

单位预览继续通过CrownUnitPreviewAssets.Build使用真实CrownUnit控件生成。CrownFrontEndComponent.DyeMaterial在Edit Mode读取场景中已配置的HighLevelWarGameEngine，避免访问未登记的MonoSingleton.Instance时创建无染色材质的引擎；运行时仍使用原Instance入口。

CrownAnimationData.Validate 与 FrameAnimationSequence.Validate 检查候选、帧时长、配准、UV、事件及动作参数。动画作者配置直接使用 CrownAnimationData 资产，播放经 ResourceApi 准备内存产物并持有租约；CrownVerificationDataScope 加载并恢复当前资产目录与配置。CrownPresentationData 保留布局和移动参数。图片精度导出不修改 Sequence、ActionSettings 或候选条件。

通用`FrameAnimationVerification.Start`使用当前正式征召农兵轻击资产及其完整帧作为真实资源夹具，准备后的采样结果与作者Sequence对照；验证的零预算释放阶段等待异步维护结束，再进入正预算缓存复用检查。该入口通过`Status`与`AutoDoc/Temp/FrameAnimationBaseline/verification.txt`记录结果，并在结束时恢复临时资源映射及缓存预算。

CrownCellHintController.PathGeometry 通过 UiPathShape 更新原生 Sprite 的方向、宽度和配色。着色器绘制三层移动路径、转角和箭头，技能预览连线使用同一 SpriteRenderer，连锁序号用 TMP 显示。村庄生产Badge按实际成员格下边界与Centroid居中，保持宽度与底部留白；普通位位标记每次Paint恢复本格布局。
移动帧以动画资产的Move组配置；CrownUnitPoses保留MoveSpeed、MoveCycleDistance与FacingCenterX。MoveSpeed为标准视觉格距/秒，不影响规则移动力；帧号按已完成格距、当前进度和所选候选帧数计算，跨格不重置。并发移动记录缓存所选动画与声音进度；暂停冻结表现和新帧事件，抵达、跳过或位位移除保留已发脚步、拍翼等位次声音的自然尾音，页面隐藏或退出才显式停止所属声音。nMP-CAT与Republic_Ballista的Move事件分别配置木质吱响和轻木碰撞随机池，由CrownAnimationSound读取Audio.Key及Audio.Volume，沿用相同位次声音生命周期；运行代码不按攻城器类型选择或播放声音。

CrownBattleSystem仅在UiBlockers为0时推进表现；独立速度对照只改变目标兵种演出耗时，其他兵种速度保持不变。

CrownPresentationData包含各外观的MapSize/MapOffset。地面位位以脚点配准，飞行位位以躯干地标配准，羽翼、武器与死亡位移允许越格。CrownUnitController同步预览、遮挡与受击层尺寸；DrawPosition仅取格位置加motion。战场主体使用原生 SpriteRenderer，普通深度将单元格预计算排序键直接应用到原生 SortingGroup；建筑遮挡候选由单元格据点关联记录直接查找，大占地汇总全部占用格，模型变化沿反向局部窗口更新。临时前景在原因变化时切换主体和状态 Sprite 的绘制层，结束后恢复最新格子排序。状态 Sprite 保持父节点固定，战斗浮字、Alt 数值和临时护盾数值显示时单独随单位进入前景 Canvas。地图视口将点击位置换算为逻辑格子。镜头导航只改变 CrownBattleSpriteViewport 的 Pan、Zoom，内容节点保持固定；单位状态和据点标记不逐帧转换到屏幕坐标。

CrownBattleSpriteViewport 释放渲染目标时，仅在待释放纹理等于 RenderTexture.active 时清空当前绑定，再释放并销毁纹理；其他目标的当前绑定保持不变。CrownSpriteRenderingVerification 通过最终地图切换、恢复和页面关闭三个路径检查该资源生命周期。

该入口只输出核验结果和图片，不再次执行放大或写入布局。

生命、护盾与SP轨道位于 `UnitFooter/StatusBars`。该32×8列表使用VerticalLayoutGroup的LowerCenter对齐，底部位于位格坐标-22.5；每条32×2、间隔1，层级顺序SP、生命、护盾。`CrownUnitController.UnitStatus`通过轨道GameObject.SetActive移除无效占位，同时更新Graphic.enabled。有剩余护盾时盾条贴底，盾量为0时关闭盾条GameObject并让生命条贴底；盾轨道Graphic.enabled仍按护盾上限判断，保留独立破盾效果资格。SP仅有技能时占用生命条上方一项。`SyncUnitParts`同步独立motion位移，不跟随姿态偏移与受击震动，状态层在村庄前景之上；`Bind`重置人物及脚底信息偏移，防止池化复用保留动画位置。Edit Mode实际Prefab的地面、飞行、有/无盾、有/无SP、大数值及换绑检查见 `Assets/Resources/Editor/Crown/ReferencedTemp/2026-10-11-UnitStatusInsideCell-Checks.json`，带格边界检视见 `AutoDoc/media/ui/unit-status-inside-cell-20261011/status-grid.png`。
护盾瞬时表现由CrownUnitController在现有OnCrownUpdate计时，ShieldPulse为Builder序列化到UnitFooter的非射线Rawnmage，复用Crown_Attributencons蓝盾区域。图标框12×12，以既有盾数值徽章的位置为锚点；破盾最大放大1.45倍、上移4仍在48×48格内。Board记录双方OwnTurn，首次绑定建立基线，Ready且无模态后只向当前可见位位发就绪提示；破盾依据已知事件ShieldLoss>0且ShieldAfter==0触发。空位位/换绑/关闭清空效果，无护盾轨道时拒绝显示；Flash只影响透明度，不改伤害与回合。
`CrownEconomyRules.AddUnit` 通过ObjectPool创建；新兵满血满盾，招募部署以 Acted=true 创建，下个己方回合重置后才能行动。DeploymentCell遍历生产建筑合法占地，最大化到地图初始Owner大本营Anchor的曼哈顿距离，同距按Y/X排序；新征兵整批位置不足时不扣费、不消耗征召额度；旧订单无空位时保留订位及PauseReason。BeginTurn及成功行动后调用DeployCompleted重试。死亡记录表现事件后移出列表并回池。卸载组件回收剩余位位并使监听失效。

`CrownBoardController.Refresh`在可见性筛选后调用`CrownUnitController.UnitStatus`，使用当前表现位位或稳定规则位位。生命填充宽度为可用轨道宽度×当前HP/兵种HP，数字独立保留；仅兵种Shield上限和当前盾量都大于0时显示蓝色盾条，具体盾值在详情显示。隐藏位位关闭数值徽章、条与装填图标。

位位所属旗复用现有帝国/共和国Sprite及玩家染色；中立采用独立灰褐色，不绘制左侧菱形，详情显示“中立守军”。已行动使用勾及去饱和效果，动作和站立均应用；材质由CrownFrontEndComponent按源色域、RGB、行动状态缓存，BaseStage回收。位位占领进度显示规则CaptureThreshold；需要装填的位位统一由CrownBuffRules.CannotAttack判断，使用独立Reloadncon nmage（Crown_ncon_Hourglass），与行动勾分开布局；详情按实际装填武器拼接禁用状态、未来完整回合数和恢复所属回合，说明移动及其他合法方式仍可用。需要装填的攻击后显示，装填到期隐藏，隐藏位位时关闭。

`CrownUiText.Range` 供棋盘和共用兵种详情使用：相同上下限显示位值，区间显示最小—最大，零攻击次数显示“无”；标签文本按当前显式标签展示，无标签时显示“无”。位位状态静态布局由CrownUnitUiBuilder与CrownUnitStatusUiLayout生成CrownUnit.prefab，经既有预加载导出供战场UiList消费。当前格内布局及状态条列表验收见 `Assets/Resources/Editor/Crown/ReferencedTemp/2026-10-11-UnitStatusInsideCell-Report.md`。

Reloadncon由CrownUnitUiBuilder序列化到UnitFooter，采用18×18透明图片框、白色原图着色；位置为位格中心左14、上14，保留格内边距。Controller沿用Prefab位置，不随位位翻转或玩家色改变，随motion移动。不可见或关闭时隐藏。

村庄旗帜由CrownVillageUiBuilder保存共用的带木制支架竖旗动画至CrownVillageView.FlagFrames；所有阵营共用同一组帧，调用方不再传入阵营旗帜，Crown_CaptureFlag.shader只选择蓝布色域，从UV下沿按进度改色，白国徽、黄铜及木杆不染色。CrownVillageController独立视觉随机停歇，随后按旗帜动作时序播放，暂停冻结；材质与离开层级的nmage按原Ui生命周期清理。UiVillagePips复用BbxUintem/nMeshModifier与nmage，绘制黑边圆形/六边形，不使用字体符号。大本营隐藏旗帜图像，被占领期间保留模型上方的占领点，屋顶染色保持。

TMP反馈材质绑定CrownChineseSerifFont原图集，使用TextMeshPro/Distance Field、设置黑色OutlineWidth与FaceDilate；Editor实际绘制反击、伤害与治疗文字对照，确认黑色描边生效且图集匹配。角色不再配置FrontalReinforcement开关；当前五层入口按位位职责和评分规则规划行动。

正式占领结算在据点易主后派发 SettlementCaptured，游牧扩张以本地部署格规则逐个检查候选单位，从可部署候选中抽取并调用普通单位出生入口。无合法格时无出生、无随机消耗。关键入口为 CrownActionRules.Capture、CrownEconomyRules.LocalDeploymentCell 和 CrownTechnologyEffects。

## 4. 所属GameStage
棋盘镜头由 `CrownBoardController` 管理，`CrownBoardView.MapInput` 引用Builder保存的视口EventTrigger；手势与边缘平移见本章选择、群体指令与地图导航。滚轮以指针位置缩放，倍率及边界按地图尺寸、视口和底部HUD计算；WASD沿同一边界平移。默认局部倍率并朝观察方大本营定位，聚焦选中单位恢复局部倍率下限。单位攻击、反击、散射和技能表现不修改镜头位置或缩放；键盘导航在不能下达指令的演出阶段仍独立处理，中键拖动、滚轮和边缘平移继续使用 CanNavigate。模态、确认、文本输入及原有据点特殊演出继续限制导航；镜头不写入规则 State。

HUD 的地图视口为顶部资源栏保留空间，资源栏、左下属性卡与右下独立结束回合按钮由静态Prefab提供；战场工具通过 CrownPauseController 提供战斗日志、设置、投降与返回主菜单。`CrownUiSceneAssets.BuildBoardScene` 在导出前要求主场景恰有一个GameEngine。正式主场景使用CrownBootstrap。

CrownBaseStage 承担配置、前端设置与音频，CrownBattleStage 承担状态、规则和棋盘 Un。Editor 战斗入口包括 Assets/Resources/Editor/UnitAnimationTest.asset 和 Assets/Resources/Editor/DesertVsWerewolf.asset。沙漠对狼人使用 CrownBattleStageEntryAsset，在林岭争途中部的南北两路部署双方部队。满级穆萨和布莱克在北路相对，保留全部升级点供开局选择。该入口启用全科技和本地轮流控制，关闭地图默认驻军。Editor 正向规则烟测通过菜位 Tools/HighLevelWar/Verify Current Rules 或 CrownRulesVerification.Run(entryPath) 执行，默认读取 Assets/Resources/Editor/UnitAnimationTest.asset。统一入口按当前配置初始化独立战局，检查合法移动、招募产生或预留批次、研发记录、攻击伤害、治疗恢复、技能效果执行、建设记录、An 指令提交和回合推进；研发场景使用未预先完成科技的独立状态；An 场景从入口中选择具有可选角色配置的玩家。夹具只使用入口显式位位，不加载地图守军，不进入 Play Mode。候选由公开规则查询；没有适用候选的场景返回 SKnP，不记为通过。检查采用操作成功和配置推导结果，不固定平衡数值、界面尺寸、策略选择或时间基线，也不检查排除性预期。配置加载与恢复集中在 CrownVerificationDataScope，战斗 Component、位位和表现对象沿现有对象池生命周期回收。


村庄编辑由CrownMapCatalogData.BuildingTemplates提供完整模型。地图nnspector选择整座村庄和落点，缺图拒绝放置；模型尺寸、偏移与占地来自模板，屋顶可越框。当前目录包含林岭争途与安塞列岛，预览和战场共用模型配置。

村庄模板和完整阵营外观继续由正式目录、布局及动画配置提供，战场通过 SpriteRenderer 显示完整模型。单位直接应用单元格排序，据点覆盖像素使用 stencil 高位，普通单位在自身覆盖像素清除该位，局部候选范围内的被盖单位通过明亮虚影显示覆盖部分。UiList 管理复用，Close/Destroy 将外置绘制根归还所属 View 并释放资源；普通 UI 和地图编辑器保留原有表现入口。

治疗能力位位使用独立支援距离场：先选其他受伤友军，无伤兵时选具有攻击或占领能力的非治疗友军，目标为相邻格；伤兵已在本回合接受治疗仍可作为后续跟随目标，但当前Heal候选继续遵守Healed限制。支援目标排除自身，按支援者实例隔离本次缓存。已到位时不施加普通位位的原地待机负分，避免为移动而离开支援位置。无支援目标不追敌，仍可按真实地形防护与可见威胁择位，部署让路保留。


编辑器的 `CrownRulesVerification.RunAiMatch` 接收启动配置和输出路径，复用烟测的初始化流程。玩家阵营、角色、地图、位置、种子和轮限来自启动配置，调用方用 `maxDecisions` 指定指令预算。`StopReason` 区分正常结束、采样轮限、指令预算用尽和命令错误。达到预算时保留已有结果。`AiMatchResult.Actions` 以 `CrownActionKind` 的数值为下标，按最大动作编号预留容量，未使用的编号保留空位。

`recordBalance` 默认关闭。启用后，`CrownBalanceObservation` 沿正式 Execute/Tick 流程只读记录命令前后的资源、升本和部署时点、存活的共和国初级兵、标签克制每击增益、散射候选权重和实际损失。采集仅在编辑器使用，不参与规划，也不读取或推进随机数。该诊断不对策略、耗时、状态序列化一致性或解释树匹配作断言。

规则模拟器在执行命令后确认当前玩家的回合身份提示，再通过正式演出 Tick 推进，避免没有 UI 的独立战局因等待提示而停留在 Presenting。recordBalance 同时记录动作发起方的资源前后值与科技 ID，可按动作类型汇总实际扣款；EndTurn 的资源差包含回合结算，不能计作购买支出。

本地模式EndTurn产生占领演出时，NonSerialized PresentationPlayer固定结束方观察者，PhaseAfterPresentation保存Ready；演出或跳过完成恢复目标Phase，终局优先Finished。表现快照保存 CurrentPlayer 和 Round，以便轮换时按演出进度更新界面。


## 组队规则接入

Path、Reachable、ValidatePath与Move允许经过本人和同队位位，所有占用终点拒绝；敌军/中立阻断，遇到新增阻挡时回退最近空格。CaptureError保护同队有效占领者，失效后才允许另一玩家接替；同队建筑不能占领。Combat直接攻击与反击排除同队伤害；投石车和哥布林臼炮的随机区域散射命中落点上的单位，无视敌我，卡尔等定向姿态序列仍跳过友军。

位位、命中特效及主城演出使用同一动画资产格式，事件保存随机字符串候选池。位位移动、锤子、烟和烟花均从Sequence计算帧，声音由Events触发通用Task。主城主体、烟雾、木槌和烟花各自保留事件游标，使用同一Crossed/Trigger入口；暂停判定与表现时钟一致，非暂停Un不丢失事件。主城及工具图集已接入相同资产格式；SourceUv默认为完整贴图，Presentation帧可指定图集区域。音效资源存在性检查不能替代试听。动画导入直接写入当前动画资产，不提供旧CSV导出或迁移入口。

位位CSV校验不包含固定平衡区间：生命值无20至50限制及5的倍数要求，护甲无8点上限，移动力允许为零。保留生命值为正、数量为正、费用及基础属性非负，以及当前支持的时代/占地结构和攻击引用检查。攻击表仅检查合法类型、范围顺序和数组对应，不规定伤害平衡上限。数值直接来自CSV。

运行时演出时钟限制位帧推进量，防止同步An计算产生长帧而一次消耗整段演出。临时升本诊断日志已移除。

新对局ActiveMap将启用出生点或显式大本营转换为初始等级，并选择对应建筑模板。普通据点的生产资格只读取RecruitmentEnabled，不使用据点Tier限制兵种；兵种仍按本方大本营等级解锁，源地图不修改。

射程扫描先以 long 计算边界，再限制到地图尺寸内。移动总额以 long 相加后限制到非负 int 范围。MovementRemaining先减已用移动再饱和，MovementTotal供Un及An读取含临时奖励的总额。An移动/射程距离比较同样以long相加，路径预算与评分避免int中间加法溢出。

权威攻击每击由CrownAttackData.Process沿RollDamage获取随机伤害：优势连续调用共享NextRandom两次取高值，劣势取低值。双掷骰只产出一次伤害，攻击次数由配置控制；实际伤害不通过KillProbability决定。既有概率查询供估算消费者使用。

非普通掷骰的ExpectedDamage按伤害取整变换的周期分组求和，最多10000个余数类，使用decimal精确汇总权重和取整伤害；最低伤害及int饱和区位独汇总。普通模式仍按实际均匀最终伤害区间估算中点。击杀概率的普通两次攻击采用三角数封闭计数；普通3至64次攻击使用Bignnteger组合数容斥，按较小的对称尾部计算，再转换为double概率。这里的64是算法分支，未改变配置允许的攻击次数。非普通一次攻击按位个概率尾部计算；两次攻击按取整周期分组，将线性掷骰权重与二次尾部相乘后求和，最多10000个余数类，最低伤害和int饱和区独立计算。概率权重整数汇总后分别转double相除，避免decimal除法损失极小尾部精度。

非普通3至64次攻击在原始整数掷骰与最终伤害一一平移、没有区间压缩或饱和时，按算术级数权重的有限生成函数计算精确Bignnteger计数。分子由两组一次多项式展开，分母使用离散组合数；反射或补集选择较小尾部，相邻组合数递推复用。最终转double，不抽样、不近似分布、不遍历伤害值或生命值，List缓冲沿SimplePool回收。发生非一一映射的非普通三次及以上、普通65次及以上仍使用通用非致死状态计算；实际攻击与预览事件仍随攻击次数增长，完整数值范围的执行规模尚未闭合。


### 手枪骑兵双武器与表现

Republic_PistolCavalry是共和国陆地骑兵，身份Tags包含Cavalry、Firearm。属性、费用和解锁来自位位配置；REP-PCV-PRnMARY是Ranged|Physical手枪攻击，Republic_PistolCavalry_Sabre是Melee|Physical马刀。只有手枪需要装填，耗时来自ReloadTurns。主动攻击沿Available选择，反击排除手枪并选择合法马刀，装填只排除Reload方式；AttackError复用Select区分距离与装填错误。

共和国兽栏的republic-close-shot、republic-trampling沿CrownTechnologyApply的RollRules分别限定手枪对Cavalry和马刀对nnfantry的优势。Unitnd限定Republic_PistolCavalry，数值、费用、条件来源和研发时长来自科技黑板与配置；多身份不重复计层。

手枪射击通过攻击行的 `CrownAnimationOverlayPresentation` 在发射时开启枪口层。当前射击帧的 `ActionSettings.FrameEffectOrigins` 提供枪口位置，叠加 `EffectOffsetX` 和 `EffectOffsetY` 后按朝向定位。`OverlayShaderConfig` 为独立叠加层选择材质尺寸与内容。角色控制器按实际朝向镜像枪口层，虚影由角色姿态独立绘制。枪口 Shader 依照叠加层时钟结束点火并继续推进余烟，直到虚影退场后再清除烟雾。

弓弩兵共用的Shared_Dagger_MeleeAttack在CrownAttackCsvData.csv中清空BonusTags与BonusValues；攻击资料、实际伤害与属性悬浮说明统一沿CrownAttackProfile和CrownAttackRules.Bonus读取该配置。倒刺与空战分别限定长柄单位和飞行野兽的近战物理攻击，对骑兵或飞行目标生效。

哥布林二本四单位沿Unit/Attack/Model CSV及既有招募与战斗规则接入。Goblin_ArmoredGoblin近战对Infantry有额外伤害，Goblin_BoarRider仅骑兵身份，Goblin_Ogre沿CrownUnitFootprint完整2×2距离/通行/命中去重，Goblin_GoblinShaman的主攻击为远程单目标魔法，贴身反击使用法杖。食人魔复用goblin-poor-defense和CounterDamageReduction：统一CounterAmount只修正自己发起的真实反击，每击一次；预览与Resolve同源，不改变承伤或反击资格。

CrownSkillRules.HasSpResource将配置有SpMax且默认非零或拥有主动技能的单位纳入SP显示与恢复；萨满入场20、己方开始+5并封顶20，普通攻击不耗SP。CrownBoardController.AnimateBattle在任何建设、单位或特效帧消费前复用Animations.PrepareCurrent；Changed先触发绘制时等待异步租约，演出时钟仍沿CrownPresentation，不用同步加载回退。入口与回归记录见二本兵种正式Review。

萨满两链法术由确定性纯查询生成完整预览，在原SkillAttack逐击调用公共Combat/Healing后重选后继，沿原事件驱动连接与命中；关键入口为`CrownSkillChainRules`、`TaskOnceCrownSkillAttack`、`CrownBoardController.ChainSkills`。ChainTargets的MaxTargets/BounceRange/Policy为有类型黑板字段；治疗按当前HP/有效MaxHP整数交叉乘法、再距离，闪电按距离、再HP，最终Top/Left/Id稳定排序，同一Id最多一次，显式排除中立。每击前保存足迹值，死亡来源仍可续跳；局部死亡回调和技能finally的CollectDead沿既有生命周期执行，Context回池清空链状态。UI保留悬停链预览，选择合法首目标后直接提交顺序Skill指令，不保存技能确认快照；执行时按当前战局重新校验并结算后继。

萨满的治疗波与闪电链分别由各自的技能引用。普通攻击、反击、威胁范围及 AI 武器观察只读取单位当前的普通方式，治疗波不使萨满成为普通治疗者。动态描述的`Attack.DamageMin/Max`读取技能真实载荷，旧DamageMultiplier投影保留。BattleEvent以ChainIndex和HasEffectOrigin/EffectOrigin保存跳号与来源，旧事件默认0/false；Action/Projectile的Beam和BeamHold默认false/0，连接段只首击起手，后跳ReleaseTime0。普通飞行仍用ReleaseTime+TravelTime，无投射物治疗保留ContactTime。实际普通萨满、牧师、随机投石和固定八槽回归见[萨满法术正式Review](../../../DesignPlan/Review/goblin-shaman-chain-spells-review.md)。

攻击属性查询另使用 EffectiveTags：SkillOnly 派生 Skill 上下文，引用普通攻击的技能沿伤害源保留该上下文；用于排除只针对普通攻击的据点来源。原 Tags 配置与玩家可见分类保持原含义。参见[单位加成规则](../../Gameplay/unit-bonus.md)。

属性值统一先汇总基础值与所有层的固定加成，再应用Growth、Legacy和Settlement的百分比乘区。Growth与Settlement分别线性合并百分比增量；建筑固定加成也参与全部乘区，常规属性仅在最终取整，人口只在最终向下取整。

### 卡尔风车双姿态选帧

风车剑舞的基础区间由CrownAttackCsvData独立配置，技能EffectBlackboard的DamageScale使用单位倍率。帝国之花通过Attributes响应的CrownTechnologyApply声明固定DamageMin/DamageMax加成，AttackAllTags限定Skill|Physical，经英雄升级来源限定到拥有者；现有卡尔攻击中仅风车剑舞匹配。伤害沿CrownAttackProfile与TaskOnceCrownSkillAttack结算，天生成长被动的Growth来源与通用战斗修正继续生效。

正式五级Windmill姿态库均为16帧。CrownSkillWindmillSequence的八个方向声明采用相邻下劈/上挑帧对（Frame=2i，AlternateFrame=2i+1，i=0..7）；每次施放从下劈开始，仅通过合法目标过滤的有效挥击推进交替。最终选帧沿原姿态事件交给Controller采样。未配置AlternateFrame时仍沿原Frame。实现入口为TaskOnceCrownSkillTargets、CrownTaskContext与CrownCombatRules的既有姿态队列；声明配置见[周围目标图](../../../Task/TaskGraph/CrownSkillRingTargets.md)。


单位格和伤害预览在同一条护盾条中显示红色物理盾、蓝色魔法盾和黄色全伤害盾。物理与魔法伤害先消耗对应种类，再消耗全伤害盾，剩余伤害进入生命结算。
