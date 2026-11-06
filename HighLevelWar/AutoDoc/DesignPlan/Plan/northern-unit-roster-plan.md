# 北境单位名册实施 Plan（全14单位续作）
> 最终续作状态：全14名册实施与ART-01～05、FUNC-01～06已通过，正式Review为AutoDoc/DesignPlan/Review/northern-unit-roster-review.md。独立Horn/Prayer不随名册判定完成；Git混合改动未提交。下方各扩展阶段的“未实施/待验收/In Progress”和未勾列表是当时范围与门槛记录，以最终Review及当前本段为准，保留历史轮次，不重置一本两趟修正。头像v2资源接入round9通过；新增14单位同尺度正式证据已归档media/review/final-fourteen。

## 1. 需求明确

本次目标补齐全部14单位。二本五种续用已审查实现；运行自然结束后，继续三本射击军/寒冰女巫/半猛犸/冰霜巨龙及神话获取依赖北极熊。下列二本历史范围与美术先行阶段不限制本次功能范围。流程log验收，ART-01～05与FUNC-01～06分别追踪。祷告、角抛、吐息、神话仪式各沿独立Plan实施；已有一本、经济及阵营审查/验收次数不重新计次。

## 2. 数据部分

### 2.1 原有配置新增行

三本及直接依赖的当前新增行（未列成本0，ProductionCount=1、IsSummon=false）：

| 单位/稳定ID | 完整属性与攻击 |
| --- | --- |
| Northern_Streltsy | Tier3，240食物/人口4，HP40/盾0/甲2/移4/视5，Foot小型1×1，无SP，经验空按公式；火枪物理14～24射程2～3、Reload1，斧物理10～16射程1 |
| Northern_IceWitch | Tier3，180贡品/人口6/维护60，HP45/盾12/甲2/移4/视5，Foot小型1×1，SP40恢复5满出生，经验48、ally-upkeep；冰矛魔法15～25射程2～3，法杖物理3～6射程1 |
| Northern_HalfMammoth | Tier3，800食物/人口10，HP150/盾0/甲2/移4/视5，Foot大型2×2，SP30恢复5满出生、经验65；长矛物理30～50射程1；角抛独立篇 |
| Northern_FrostDragon | Tier3，1200食物/人口15，HP130/盾0/甲4/移5/视6，Foot+Flying大型2×2，SP40恢复5满出生、经验90；普通冰息魔法20～32射程1～2，独立吐息SkillOnly载荷18～28魔法 |
| Northern_PolarBear | Tier2，600食物/人口8，HP110/盾0/甲2/移5/视5，Foot大型2×2，无SP、经验45；撕咬/爪击共用一次物理22～40射程1载荷，不双击 |

Northern普通UnitIds与AI招募roster补射击军/女巫，共11种；三神话仅通过仪式获得，Tactics同时包含全部14种，预置与普通招募资格分别验证。五模型VisualId同UnitId，独立头像Crown_NOR_{STR,WIT,MAM,FDR,PBR}_Portrait，全身Preview另键。双语名称/武器/说明沿LocApi。

二本阶段配置记录（下段“扩到9”为当时阶段结果，当前应为上段普通11种）：

| 单位/稳定ID | 完整属性及攻击 |
| --- | --- |
| 边防军 Northern_BorderGuard | Tier2、180食物、人口3、HP30/盾0/甲1/移4/视5、Foot、小型1×1、无SP、经验空；弓复用猎人6～11射程2～3对飞行+3；矛7～13射程1对大型或飞行+5（BonusTags同OR组） |
| 僧侣战士 Northern_WarriorMonk | Tier2、200食物、人口4、HP40/盾0/甲3/移6/视4、Mounted、小型1×1、无SP、经验空；骑枪10～16射程1大型或飞行+4 |
| 正教牧师 Northern_OrthodoxPriest | Tier2、200食物、人口4、HP30/盾0/甲0/移4/视4、Foot、小型1×1、SP20恢复5满出生、经验空；圣光魔法5～8射程2，杖物理2～4射程1；northern-prayer |
| 冰霜双足飞龙 Northern_FrostWyvern | Tier2、200食物、人口4、HP30/盾0/甲1/移5/视5、Movement=Foot且Tags含Flying、小型1×1、无SP、经验空；冰息魔法7～13射程1～2 |
| 熊骑兵 Northern_BearCavalry | Tier2、120贡品、人口5、HP65/盾0/甲4/移5/视4、Mounted、大型1×1、无SP、经验38、维护40、ally-upkeep；月刃斧物理16～28射程1对步兵+7 |

全部ProductionCount1，未列费用为0，StartWithZeroSp=false。牧师AttackIds登记SkillOnly祷告治疗载荷，普通攻击、普通治疗、反击和普通射程候选沿既有SkillOnly过滤，不能把技能载荷排除在AttackIds外。CrownUnitCsvData/CrownAttackCsvData/CrownUnitModelCsvData追加定义，CrownFactionCsvData Northern.UnitIds扩到9；北境roster的Units与tactics的Units/Behaviors新增5项，AllowedUnits由roster加载派生，不另建名单。边防军后排参考Hunter，僧侣/熊骑前排参考Knight与VikingWarrior，飞龙后排参考现有飞龙，牧师后排沿同类施法者战术并走Heal技能入口。各层二本门槛和黄金/贡品/人口走原规则。Loc_zh_CN/Loc_en_US双语身份描述、武器与单位名，独立头像键Crown_NOR_{BDG,WMK,OPR,FWY,BRC}_Portrait；模型稳定VisualId同UnitId。

## 3. 游戏逻辑部分

CrownEconomyRules.Recruit/AddUnit与CrownAttackProfile/AttackData沿既有配置，不新增单位名分支；OR直接用现有BonusTags单组CSV值"Large,Flying"配单个BonusValues=5或4，不修改战斗框架，不堆叠两次。CrownAiRecruitment同一预算支付与维护结算，不免费或绕过贡品。牧师Holy/Melee分组，边防军及射击军/女巫Primary/Melee；祷告映射PrayerChannel由独立篇接入。三本首都允许11种普通单位，三神话从普通Recruit入口明确拒绝。射击军复用原弩手装填，移动/斧头不清除等待；女巫沿既有贡品异地加价及维护结算。出生SP/经验沿已完成共用规则。

## 4. 美术部分

### 4.1 资产完整性

三本阶段：四主体35帧27正式动画已配置，北极熊新增8帧6动画。北极熊两移动帧为独立完整绘制，实际近远肢换步；撕咬/爪击两候选各仅一个结算。五独立头像236px；女巫冰矛与巨龙12帧冰霜流/6帧Impact为独立特效，不烘焙主体。源表/完整单元及提示词沿ArtSources镜像归档，运行帧/动画/布局均由正式Editor导入及序列化。人物比例、衣甲、握点、武器长度、前后肢遮挡、2×2体量、脚底与红蓝染色和自然材质边界按原生统一尺度检查；合并14单位同场动态验收。详Art/Modules/northern-tier-three.md及source-index。

| 组 | 已有候选路径 | 结论与处理 |
| --- | --- | --- |
| 五单位基准 | DesignPlan/media/2026.11.06/northern-unit-roster/{border-guard,warrior-monk,orthodox-priest,frost-wyvern,bear-cavalry}-idle-v1.png | 已有原画，检查后复用身份与静止造型；无正式动画，需补齐完整帧 |
| 风格/尺度 | 同目录streltsy-idle-v1.png及unit-style-references.png、正式Hunter/Empire_Knight/飞龙 | 紧凑成年比例，骑手坐骑完整、飞龙水平悬空，实际同尺度配准 |
| 正式帧、动画/头像/预览 | 当前无 | 缺失：边防军9、僧侣8、牧师9+吟唱2、飞龙7、熊骑8，共43张（飞龙远程单张，其余动作按规范）；原图与运行同现有路径镜像 |
| 投射物、声音和Impact | 现有弓箭、骑枪、牧师圣光、飞龙魔法、斧劈及Shared_Effects_HolyImpact | 语义/尺寸核对后复用，冰息用现有冰霜色变体或既有魔法弹样式，不新增无引用素材 |

### 4.2 新增正式资产

imagegen生成完整透明PNG，先查看所有原画；每次单个角色规则网格姿态表，单元相同完整画布，保留表与全部拆分原图，拆分走官方通用像素工具。原图ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_<Unit>/；运行Assets/Resources/Crown/Art/Units/FlatFrames/Northern_<Unit>/；正式动画Assets/Resources/Crown/Data/Animations/Northern_<Unit>/由Editor API直接序列化，不编写专属参数生成脚本。每张与待机A比头身/躯干/服饰/武装，直矛穿握点、背弓贴背/箭袋在背、双足双翼无多肢、骑手与坐骑鞍具承重、熊骑手斧劈非熊撞。移动真实换近远腿/飞行翼姿，固定0.6秒两帧；受击轻重区别。风痕沿武器路径，远程无剑风。全姿态和镜像核验武器完整、衣甲染色与自然材质边界、相同画布无抖动/变形/裁切；统一配准脚底，骑乘/飞行按同类参照不强套人类。CrownAnimationResolutionAssets.ImportSprite→Plan/Start(false)/Continue→ConfigureImports/VerifyImports/Finish→CrownUnitPreviewAssets.Build，资源索引沿公开导出；头像独立236px头肩裁切。

## 5. 实现顺序与Todo

1. [ ] 续用二本已审查实现，补齐三本四单位与PolarBear依赖的五Unit/Model、八Attack行、11普通名单和14种AI战术/双语引用；核对出生SP、经验、Reload与维护。
2. [ ] 祷告、角抛、冰霜吐息、神话仪式沿独立Plan通过自身门槛，本篇只确认技能引用和获得分流，不复制结算。角抛待已发送的用户语义回复，未完成时不得判整篇完成。
3. [ ] 全五组43主体帧、33动画与独立头像、全身预览、冰矛/龙息配套沿正式Editor配置、原始源导入及精度导出；逐帧核验比例/衣甲/握持/透视/换腿/完整武器与左右染色，修正缺口。
4. [ ] 同步五篇九章单位文档及Program/Design/Art；官方编译与完整生产目录验证；独立代码审查收敛硬阻塞，保留旧轮次不覆盖。
5. [ ] 主代理通过GameStageEntryLauncher和正式CrownBattleStageGroup合并全14详情/动作/攻击、11种普通招募、克制OR、射击军装填、女巫维护、神话获取与祷告/吐息，复用有效旧经济/总部证据并补受影响回归；ART/FUNC分表映射原编号，动态素材留最终多帧证据。
6. [ ] 清理临时验收脚本及测试附属文件，核对无遗留；按原失败回路限制形成全篇正式Review，只有主干全部通过才能Completed。Git提交按已明确归属路径处理，旧混合改动/不可用问题如实报告，不擅自提交或丢弃。

## 6. 分类验收覆盖

以下旧二本表保留阶段记录；本次新增的覆盖以本段为准，全名册ART-01～05及FUNC-01～06均为主干，全部原编号仍需正式主代理验收：

### 当前全名册美术覆盖

| 原编号 | 合并case |
| --- | --- |
| ART-01 | 全部人形正式姿态/武器/头像；补射击军/女巫，复用一本及二本仍有效证据 |
| ART-02 | 僧侣/熊骑/双足飞龙与巨龙同尺度，骑手握斧、完整双翼、飞行高度 |
| ART-03 | 白熊撕咬/爪击候选、半猛犸长矛、巨龙2×2体量与脚底，不以多候选当多次伤害 |
| ART-04 | 全14单位与既有参考在统一尺度编排，雪地浅色轮廓可读 |
| ART-05 | 全14单位指定衣料/翼膜红蓝染色，皮肤、毛皮、金属、巨角与冰霜身体不串色 |

### 当前全名册功能覆盖

| 原编号 | 合并case |
| --- | --- |
| FUNC-01 | 三级首都普通11项实付/人口/属性；女巫总部180贡品与异地加价、维护60，与经济组回归合并 |
| FUNC-02 | 14种详情/移动/每种普通武器真实攻击，范围/甲伤/大型克制/经验，按组映射证据 |
| FUNC-03 | 二本熊骑步兵+7、边防及僧侣Large或Flying单组不叠加 |
| FUNC-04 | 白熊两个表现候选实际普通攻击各一次伤害，与仪式出生后攻击合并 |
| FUNC-05 | 三神话普通招募排除、有效仪式等级/费用/人口/完整2×2部署，与仪式篇共享流程证据 |
| FUNC-06 | 射击军枪后等待完整己方回合，期间移动/斧头合法且不刷新等待，直接共用既有装填入口 |

完成新范围独立代码审查后，主代理通过正式StageGroup将战斗控制、仪式生命周期、普通招募/贡品/维护合并；动态动作最终留经检视的多帧证据。既有名册retry2不重置，新增范围审查轮次从round7继续，不能自动为旧失败开第三趟。

### 6.1 美术资产

| 原编号 | 主干case与本批覆盖 |
| --- | --- |
| ART-01 | T2-HUMAN：边防/牧师完整主体、武装、头像及姿态；未覆盖三本 |
| ART-02 | T2-MOUNT-FLIGHT：僧侣/熊骑/双足飞龙完整姿态、骑手月刃斧握持、双翼不裁，悬空；不覆盖巨龙 |
| ART-03 | 本批不覆盖神话，保持未完成 |
| ART-04 | T2-STYLE：五单位与现有同类/射击军原画同尺度并置；未覆盖全14种 |
| ART-05 | T2-DYE：五单位指定布料或翼膜染色，毛皮/钢铁/浅色躯干不串色；未覆盖三本神话 |

### 6.2 程序功能

| 原编号 | 主干case与本批正式流程log操作 |
| --- | --- |
| FUNC-01 | T2-RECRUIT：真实首都从1升2，五单位逐个招募，首都120/异地180贡品熊骑，费用/人口/维护准确，T1锁T2、其他阵营不可招；未覆盖三本 |
| FUNC-02 | T2-COMBAT：五单位详情/移动/所有普通攻击，牧师出生20SP，近远武器一次只结算所选；未覆盖三本神话 |
| FUNC-03 | T2-BONUS：熊骑兵步兵+7；边防/僧侣对同时Large和Flying目标只加5/4，弓仍Flying+3；覆盖仅Large、仅Flying、两者兼有、两者均无四组，飞龙另检山地/水域通行与无地形加成及小型身份 |
| FUNC-04/05/06 | 本批不覆盖神话/三本装填，保持未完成 |

合并验收含配套upkeep、faction、tribute、birth、experience、fanaticism原编号，不以本篇部分覆盖代替其他篇完整验收。全部本批覆盖为主干；原全篇不满足则不得Completed。

# 2026-11-06 三本美术先行阶段（用户新增授权）

用户允许先制作单位模型，功能等当前运行结束再做。本阶段仅制作Assets外的三本角色美术来源，不改运行配置/作者资产、无自动导入、不停止Play。

## 范围和作者来源

| 外观 | 本阶段完整姿态来源 | 身份与结构约束 |
| --- | --- | --- |
| Northern_Streltsy | 9姿态：双待机、双移动、火枪发射、双手斧两攻击、轻重受击 | 以streltsy-idle-v1.png为造型母版；紧凑成年比例、毛帽/厚棉衣/皮手套、完整火枪和备用双手斧；切斧攻击时枪合理背负，双手握斧；移动近远腿交替 |
| Northern_IceWitch | 9姿态：双待机、双移动、冰矛发射、冰杖两近战、轻重受击 | 以ice-witch-idle-v1.png为母版；露发、无帽冠、毛领收腰蓝裙、紧凑成年比例；长杖全姿态同长，双手近战持握，远程无剑风 |
| Northern_HalfMammoth | 9姿态：双待机、双移动、长矛突刺两候选、轻重受击、巨角发力 | 以half-mammoth-idle-v1.png为母版；四足兽躯、巨角、白毛双臂、无盔甲、蓝腰布；双手完整长矛、四足承重交替，非象鼻象人 |
| Northern_FrostDragon | 8姿态：双待机、双移动、普通吐息、轻重受击、主动吐息 | 以frost-dragon-idle-v1.png为母版；双翼两后足、无额外前足、冰霜鳞片、蓝翼膜带；翼根连接与交叠透视正确，飞行双帧翼位差异清楚 |

完整透明制作表保存在ArtSources/Animations/ProductionSheets/NorthernTierThree/，提示词与参考来源在ArtSources/Animations/Prompts/。制作表是像素来源，不充当动画参数配置。Play结束后通过通用Editor图片工具切出完整同尺寸单元，导入捕获至Originals/Crown/Art/Units/FlatFrames/<visual>/，沿原正式动画资产与布局和精度导出流程配置；不新建单位专用参数生成器，不手写.asset/.meta。

逐表检视所有姿态的人物头身/肩宽/骨盆/足底、服饰附件、握点与直杆武器、前后肢体遮挡、透明完整边缘与独立染色区域；保留自然屈膝/受击高度变化。任何不完整或步态不成立的格子不作为合格运行帧，补绘后再配置。特效采用独立叠层，角色源图不烘焙枪焰、冰矛或冰息。

## 本阶段顺序与验收映射

1. [ ] 对照四原画和现有画风，准备每姿态确定动作说明和完整画布约束。
2. [ ] 内置imagegen生成四套透明制作表，保存原始来源与提示词，不覆盖既有资源。
3. [ ] 主代理逐表逐姿态检视，针对体型/武器/步态/透视问题补绘，记录合格/待修正。
4. [ ] 当前运行结束后才执行通用切帧、正式ImportSprite、动画作者配置和布局、精度导出及同尺度Editor预览。
5. [ ] 功能实现完成并经代码门槛后，与经济/总部/仪式合并正式StageGroup验收，沿原轮次记录。

本阶段资产检视仅为roster ART-01/02/03/04/05中三本部分提供源图证据，不能替代全名册、正式编排、动态运行验收。原FUNC-01～06未因源图制作而通过；旧一本审查与修正次数保持，不重置。整篇仍In Progress。当前用户改变了实施顺序，故先源图再运行配置与功能，避免打断既有Play。


## 7. 历史一本实施与修正证据（保留原记录，不作为新增二本现状）

### 历史：北境单位名册实施 Plan（一本续验与二本扩展）

### 历史：1. 需求明确

1. 原批次实施猎人、苦修士、维京人战士、维京人斧战士。本次用户授权补齐二本五单位及配套机制，见下方二本扩展。三本与神话尚未全实现，整篇保持In Progress，不能以一本或二本验收替代全篇完成。
2. 流程log验收，与SP/经验/贡品/维护/阵营合并正式CrownBattleStageEntry入口；美术检查实际资产编排及统一尺度帧预览，动态演出最终留多帧证据。
3. 稳定ID Northern_Hunter / Northern_Ascetic / Northern_VikingWarrior / Northern_VikingAxeman。全部Tier1、Foot、1×1、生产1、大型false；属性严格按原名册。
4. 猎人140食物/人口3/HP25/甲1/移4/视5，SP0/0；弓物理6～11射程2～3对Flying+3、斧7～13射程1。苦修士80食物/人口2/HP25/甲0/移4/视4，SP20恢复5零出生，木棍2～16射程1，狂信另篇接入。维京战士60贡品/人口4/HP45/盾8/甲3/移4/视4/维护25/经验22，剑11～19射程1。斧战士80贡品/人口4/HP45/甲3/移4/视4/维护30/经验26，巨斧14～30射程1。后两无SP/无一次食物黄金费用，携带盟约维护展示被动。

### 历史：2. 数据部分

### 历史：2.1 原有配置增加行

| 数据 | 内容 |
| --- | --- |
| CrownUnitCsvData.csv | 四单位上述完整属性、初始技能和描述/头像键 |
| CrownAttackCsvData.csv | 猎人弓/斧、苦修士木棍、维京剑/巨斧；普通攻击单次命中，无额外克制；弓复用既有弓箭投射物任务 |
| CrownUnitModelCsvData.csv | 四个模型及Idle/Move/Hit/各攻击ActionGroups；苦修士另接狂信专属动作 |
| CrownFactionCsvData.csv | 北境阵营UnitIds按上述顺序，StartingUnitId猎人；由阵营篇注册，不把其他阵营兵混入 |
| Loc_zh_CN/Loc_en_US.csv | 四单位名称、一句话身份描述、武器名及技能说明 |
| CrownPresentationData.asset / CrownAnimationData.asset | 正式模型布局和每动作作者配置，通过官方Editor API直接序列化，不创建单位专用参数生成脚本 |

运行仍由原CrownUnitState/属性投影/创建/招募/攻击/AI读取，无新Component/System或平行战斗逻辑。已有贡品/维护/出生SP/经验字段为本批前置。

### 历史：3. 游戏逻辑部分

### 历史：3.1 原有逻辑接入

| 入口 | 接入 |
| --- | --- |
| AddUnit / Recruit / CrownUnitModelRules | 原入口消费新增行，不新增按单位名分支 |
| CrownAiRecruitment与角色配置 | 阵营篇负责CrownAiRoleCsvData.csv新增northern-voivode，以及Assets/Resources/Crown/AI/下CrownAi_northern_voivode入口JSON、独立roster/tactics JSON（沿现有角色目录实际路径）；AllowedUnits与UnitRoster四单位逐项对应、MaxRecruitTier=3可沿三级首都继续招募一本；本篇验证CanRecruit四项及实际费用，不只检查阵营UnitIds |
| CrownSkillRules | 苦修士狂信与两维京盟约维护，按各自独立已审查篇接入，不复制技能效果 |

### 历史：4. 美术部分

### 历史：4.1 美术资产完整性检查

| 资产组 | 实际已有候选 | 结论与制作 |
| --- | --- | --- |
| 四单位造型基准 | AutoDoc/DesignPlan/media/2026.11.06/northern-unit-roster/{hunter,ascetic,viking-warrior,viking-axeman}-idle-v1.png | 已查看原画，用作身份/比例/材质参照，不把原画存在当作运行资源；生成统一完整姿态，透明PNG |
| 同场比例风格参照 | 同目录unit-style-references.png、streltsy-idle-v1.png；现有Empire_Spearman/Empire_Archer模型与布局 | 复用画风与人类身高基线，不复制其他兵种身份 |
| 各动作图片 | 当前无北境运行姿态 | 猎人9张（双待机/移动2/斧攻2/弓发射1/受击2），其余各8张，共33张基础完整角色帧；加上另篇苦修士狂信姿态才34张 |
| 头像与全身预览 | 当前无 | 沿通用CrownUnitPreviewAssets从正式原图/布局构建全身预览，头像按原画头肩取景，保持身份 |

### 历史：4.2 新增美术资产与配置

| 资产 | 规格与预期落点 |
| --- | --- |
| 四套完整姿态 | 原图ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_<Unit>/，运行Assets/Resources/Crown/Art/Units/FlatFrames/同路径；固定完整透明画布，不以alpha各帧缩放；按MapSize×Scale×最大缩放导出，原图不足不放大 |
| 正式动画 | Assets/Resources/Crown/Data/Animations/Northern_<Unit>/；Idle2帧、Move两不同帧每0.6秒、近战每攻击模式两个单帧候选、弓发射一个单帧、轻重受击单帧；死亡复用重受击；现有条件Task和运动/虚影PresentationTask |

用imagegen制作，必要时一张规则网格姿态表再经通用Editor像素裁切成完整帧；每个单元同画布与尺度，禁止跨单元主体或武器裁切。保留完整表和拆分原图，逐帧人工检视合格才导入。

先定动作再绘武器风痕：猎人斧横砍/下劈，弓发射无剑风且背弓改为手持弓时斧有合理收纳；维京剑向右挥斩/斜下斩，盾始终左臂握持；巨斧双手横挥/下劈，双手握点沿同一直柄；苦修士双手木棍前扫/下击，十字架和蓝腰带一致。移动真实换近远腿承重、低膝低脚，披风与武器不增减。

人物头身、肩宽、胸腰、四肢、衣甲颜色、毛皮、弓弦/弓臂/握点、关节和前后遮挡逐帧对照待机A；右侧三分之四朝向及透视一致。地图显示身高以头顶到支撑足底量测（不含武器），对齐既有人类脚底约-19；同布局覆盖所有姿态及镜像，保留自然屈膝变化，不用逐帧任意缩放掩饰比例错误。指定蓝色染色区域与自然肤色/毛皮/钢铁分离。

### 历史：5. 实现顺序与 Todo

1. [x] 四单位CSV/攻击/本地化及模型路由，接入已审查经济与技能篇。
2. [x] imagegen制作全姿态，逐帧质量检查与必要重绘，记录全部帧覆盖。
3. [x] 官方Editor创建正式动画与布局，复用条件/运动/虚影/投射物Task；不新增单位专用Editor作者参数脚本。
4. [x] 通用ImportSprite/精度导出、资源索引、通用预览，量测主体身高与脚底、所有镜像/姿态和移动终点虚影。
5. [x] 官方refresh编译、独立代码审查，补齐AutoDoc/Project/Units/northern/{hunter,ascetic,viking-warrior,viking-axeman}.md九章现状文档及实际动画剧本；更新受影响Art现状索引。
6. [x] 主代理合并正式战斗的招募/移动/每普通攻击/受击/死亡/换玩家色验收，最终动态多帧与资产编排检视；临时脚本清理，写部分实施Review，名册保持In Progress。

### 历史：6. 分类验收覆盖

### 历史：6.1 美术资产case

| 原编号 | case | 本批范围与状态 |
| --- | --- | --- |
| ART-01 | T1-HUMAN | 一本四单位主体/武器/头像/全部姿态为主干；二三本人形不在本批，未完成 |
| ART-02 | 不执行 | 骑乘/飞行不在本批，保留未完成，不降为通过 |
| ART-03 | 不执行 | 神话不在本批，保留未完成 |
| ART-04 | T1-STYLE | 四单位与既有参考、射击军原画按同尺度并置，比例/材质/轮廓和雪地辨识为本批主干；全14种部分未完成 |
| ART-05 | T1-DYE | 四单位蓝衣/蓝腰带正确染色为本批主干；其他十单位未完成 |

### 历史：6.2 程序功能case

| 原编号 | case | 本批正式战斗操作与边界 |
| --- | --- | --- |
| FUNC-01 | T1-RECRUIT | 一级首都实际招募四单位，费用/人口/维护准确，等级解锁一致；其他普通单位未完成 |
| FUNC-02 | T1-COMBAT | 四单位实际详情、移动和五种普通攻击的射程/伤害/克制/身份，逐项日志；其他十单位未完成 |
| FUNC-03 | 不执行 | 熊骑兵/边防军/僧侣不在本批 |
| FUNC-04 | 不执行 | 白熊不在本批 |
| FUNC-05 | 不执行 | 神话仪式不在本批 |

本批范围内全部case为主干，不因美术难度降低标准；原全篇尚有未实施项，禁止Completed。跨篇合并不省略一本文明链路验证；Review明确原编号部分覆盖与可继续位置。

### 历史：首轮代码审查修正

- 独立头肩头像Crown_NOR_<tag>_Portrait，从正式Idle母版头肩矩形裁切并保留原生裁切源，运行236px。Unit/ModelCSV PortraitKey引用头像；通用CrownUnitPortrait.HeadKey供Board详情与招募卡；既有Key继续全身Preview，生产详情与目的地幽灵沿全身预览，不混用。四布局InfoPortrait可保持零，因为新头像已独立取景。
### 历史：验收修正趟次1：苦修士攻击帧

原生同尺度镜像预览发现两个Primary攻击图格有木杖残片、B左足贴边。两张完整补绘保持角色、衣甲配色、双手握持、水平前扫/斜向下击；旧裁切源图移至Sheets/Northern_Ascetic/rejected-cropped-primary-a/b.png保留来源，不作运行输入。正式SpriteKey和动作时序不变，通过ImportSprite捕获全图原始PNG、Plan/Start指定两帧导出；单独按头顶、骨盆、支撑脚手工测量维护Scale/Offset，不使用alpha包围框自动缩放。重新验证完整性、同角色体型/配准、普通攻击演出及染色，差异进入round3一次独立代码复审。
### 历史：验收修正趟次2：低饱和蓝灰布玩家色

修正1的补绘完整性通过，但实际指定红色玩家的Controller预览仍显示大部分蓝灰服装。增加SourceProfile=7通用muted-blue掩码，以Crown_NOR_美术源色前缀路由所有姿态/预览/头像；总部仍为profile2。保留旧0～6阈值，收紧近中性钢铁排除，沿原染色材质生命周期。对红/蓝、皮肤/钢铁/毛皮和全姿态复验；本趟只做一次差异代码复审round4，不增加第三趟。

修正趟次2内部校准：恢复编译后实测猎人布料RGB约(.439,.412,.506)，原阈值仍使部分衣料只轻微改色。保持round4通过的同一profile7与生命周期，按量测源色将掩码b-r阈值校准.035/.08、b-g为.025/.065、chroma为.085/.13；旧0～6未改。正式Shader再次0error/0warning，Controller 26clip/68帧重采样于NorthernP0-ArtReview-Red-Retry2-Final，主代理已查看红色四单位及非布料材质，无第三趟/无追加本趟代码审查。


## 二本开发检视补充（2026-11-06，正式验收前）

通用 CrownUnitPreviewAssets 增加固定相机正式帧接触表导出：使用实际 CrownUnitController、FrameAnimationResourceScope 与原生染色材质，逐帧左右朝向及红蓝玩家色，不按单张姿态拟合相机；复用资源作用域并在 finally 关闭 UI、材质与预览场景。该入口不包含单位专属动画参数。取样次序为 Animate 后 Pose，再刷新原生图形，防止取样重置帧缩放。飞龙帧通过更具体的资源前缀选择现有 profile2 蓝色染色，保留冰霜浅色躯干并转换深蓝翼膜；其他北境继续 profile7，未改shader。

开发检视共43帧×左右×双色=172取样，映射 AutoDoc/Temp/NorthernTierTwo-ArtReview/mapping.txt。主代理已检视五张接触表；这是正式验收前的模型、尺度、材质与朝向检查，不能代替StageGroup流程验收。僧侣/飞龙移动事件及单位文档按实际动作修正，祷告双姿态剧本1.5秒。

共享目录仍含本轮基线之外的四个三本模型注册而无Unit定义，正式目录验证报 Invalid model unit: Northern_Streltsy。保留并行任务内容，协调完成之前不绕过校验、不判定正常开局或整篇通过。

