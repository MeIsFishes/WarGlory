# 英雄成长规则

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent.State中的CrownUnitState保存等级、经验、升级点和已学集合。预测、AI与表现快照通过CopyProgression深拷贝；单位回池时清理。英雄成长不维护独立UI状态。

### 1.2 Csv和ScriptableObject配置项

艾略特的初始技能由单位CSV的SkillIds授予战场楷模，技能CSV以Activation=Passive、PassiveTask与PassiveBlackboard配置持久监听；旧战场楷模升级已移除，鼓舞和旌旗犹在无需该前置。耐力训练通过Changes修改生命和移动，体质增强通过Changes修改生命及Regeneration；两者各有独立升级项与图标。

CrownHeroUpgradeCsvData.DisabledUpgradeIds 使用分号分隔升级ID，可一次禁用多项。UpgradesConflict 合并双方声明，使任一方向配置的禁用关系都不受购买顺序影响；目录校验拒绝自身、重复、跨英雄及直接前置冲突。UpgradeProblem、ApplyStartup 和单位绑定恢复均验证已选集合，不能同时保留互斥项。Description 从该关系读取名称，并用本地化模板追加红字，不在每个技能模板维护互斥对象副本。

CrownHeroProgressionData通过Crown数据组加载，配置等级门槛、升级点、经验奖励半径与成本系数、基础属性成长。英雄表关联单位、等级外观及肖像、升级ID；CrownHeroUpgradeCsvData配置独立图标、名称和描述、全部前置、点数成本、购买次数与Task响应。

升级和主动技能的描述共用CrownTechnologyText。中英文本地化以命名占位符引用CSV实际效果黑板；Changes.<属性>.Flat、SummonChanges.<属性>.Flat读取属性增量，RollRules.Advantage及IncomingRollRules.Disadvantage读取明确的掷值规则，普通参数直接读取同名输入。Amount按原修正配置格式化；百分比由原倍率格式化，不保存第二份数值。技能和科技的固定攻击力增益模板把DamageMin.Flat与DamageMax.Flat配成带空格的ASCII波浪线区间，以“攻击力增加a ~ b”显示；倍率区间保留乘法语义。

主动技能还可引用SpCost、Cooldown、Cast、Target、Effect各阶段输入、Summon.ConstructionTurns及Summon.Lifetime。Attack.DamageMultiplier读取关联攻击CSV倍率，飞锤解锁说明通过跨技能路径引用同一字段。Skill.<技能ID>.<参数路径>读取另一技能原配置，嵌套CallbackBlackboard仍由统一注入解析器读取。缺失或歧义参数抛出格式错误。正文只包含战斗效果与触发条件，不包含动画、画面和发射时序。

CrownUnitStartupData配置初始等级、当前级经验及升级集合；拒绝非法经验、重复或未知升级、缺少前置和点数超支。普通单位不投射英雄成长。

## 2. 逻辑驱动

### 2.1 System

既有战场System驱动命令队列与表现；成长逻辑随正式战斗结算执行，没有独立成长System。

#### 2.1.1 重要的System顺序依赖

普通攻击全部攻击组、反击、技能Task与已有奖励完成后，CollectDead先结算英雄击杀奖励，再结算死亡经验，最后回收死者；命令及结算finally清理本次死亡记录，避免跨攻击重复结算。

### 2.2 StageListener

战场Stage初始化时加载Crown数据与英雄配置；单位创建、卸载和回收沿原战场生命周期执行。

### 2.3 关联Task启动入口

CrownHeroUpgradeCsvData.Responses读取CSV的ResponseTargets、TaskKeys与TaskBlackboard。Attributes使用TaskContextCrownTechnology生成限定本单位的属性来源；DeathsSettled使用TaskContextCrownBuff执行个人击杀恢复；UnitModifiers使用TaskContextCrownModifier读取半径、恢复量、召唤寿命和施工费用修正；SummonAttributes向所属塔投射配置来源。通过TaskApi执行，Context均按调用方责任回池。

单位被动由CrownSkillRules.Grant按技能Id幂等挂载TaskContextCrownPassive，经TaskApi.AttachTask进入监听图。Buff事件沿既有派发链转发，DeathsSettled在移除死者前转发给存活单位；监听节点用独立TaskContextCrownBuff注入PassiveBlackboard并同步执行效果。技能身份参与保存，监听Context不序列化，复制或读取后在首次事件前重建；单位回池时DetachTask退出、退订并归还Task与Context。被动不参与施放、AI技能候选或SP恢复资格。

被动也可通过CrownPassiveAttributes一次性登记单位属性来源，成功图立即回收，技能去重记录保留；已登记来源随单位保存和复制，重建按skill:身份替换。科技优势使用该方式，原战场楷模的监听图保持独立，不强迫一次性参数创建空监听。Describe模式只返回来源声明，避免只读科技分析改变单位。

### 2.4 调用链路梳理

威尔塔相关选项在升级CSV及英雄名册内连续排列。火枪和希腊火由 DisabledUpgradeIds 互斥；火枪通过 SummonAttributes 增加伤害区间和射程，希腊火切换独立攻击定义与构建图。召唤表以成对 AlternateUpgradeIds/AlternateAttackIds 配置多种武器映射，继承后优先选匹配武器，无匹配沿用默认射箭。原投石升级已从英雄与攻击配置移除。

经验结算捕获死者位置和基础配置费用，按生产人数均摊成本后计算奖励，各存活且满足距离条件的英雄独立获取；不使用实际付款或补给。允许连续升级，满级停止累积。HeroBase先计算基础成长，再叠加固定值与倍率；成长和生命上限提升仅补新增上限差，不重置SP、移动及行动。

飞锤通过攻击CSV的DamageSourceAttackId引用威尔普通攻击；CrownAttackProfile先取得普通攻击的当前投影，再按DamageMultiplier缩放，成长和普通攻击分类增益只计入一次。预览、AI与正式攻击构建继续共用这一投影。

BuyHeroUpgrade经单位命令队列重新校验玩家、控制权、阶段、阻挡、存活、点数、前置及已学集合；来源限定本单位，不登记为军队科技。皮糙肉厚通过普通Shield增量提高可再生护盾上限，购买时按原属性刷新补新增上限差，本人回合开始正常恢复，不使用一次性授盾。

个人击杀奖励仅接受最终存活英雄亲自击杀的敌军，按死者ID去重；治疗沿ApplySingle的再生入口，不递归治疗完成事件，不修改护盾。战场楷模由单位持有的被动Task监听整体死亡结算后执行CrownKillAura，不再从英雄升级事件列表调用；鼓舞与旌旗仍提供同一效果的治疗和范围修正。延迟伤害来源按叠加键、受益者及本人回合保存，同期同名不叠加；到本人回合开始激活、结束移除，移动、后进入范围或迟学强化不追溯。

屹立不倒使用目标侧IncomingRollRules，将骑兵身份与近战攻击标签共同匹配；多标签不重复计算。随机、预览和AI期望使用同一不可变可见防御投影，隐藏后不返回隐藏单位或定义信息。

战场Controller在技能列表为空前刷新英雄栏；升级项沿UiList池与原预加载映射复用，独立加号提交购买，图标只显示说明。未学习图标灰度，已学习恢复彩色。描述与属性投影读取同一配置，UI不改权威状态。表现阶段读取旧成长快照，回到可操作阶段后切换当前外观和肖像。

HeroFeedbackMessage只反映观察者所属英雄成长，不暴露隐藏死者；Controller按Revision捕获消息，模态或非可操作阶段取消旧可见消息，尚未展示的结算消息延后显示。隐藏、关闭和重置时清理提示、悬停、回调及目标。

## 3. 所属GameStage

CrownBattleStage通过既有Crown数据组和战场初始化、结算、UI流程使用英雄成长；离开战场后由框架卸载状态并回收对象。
