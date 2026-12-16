# 威尔

## 1. 基本信息与一句话描述

配置ID：`Republic_Will`。阵营：共和国。英雄身份ID：`WILL`；称号：工程师。

> 威尔从工坊带来的皮围裙上，至今还留着他当学徒时画的第一张塔楼草图。<br>
> 他的重锤能穿透护甲，能建造自动射击的临时瞭望塔封锁路口。为塔配备火枪能扩大射程，改用希腊火则能对付重甲。

名称键：`CROWN_HERO_WILL_NAME`；描述键：`CROWN_HERO_WILL_DESCRIPTION`。

## 2. 英雄定位

工匠型近战英雄，以重锤作战并持续施工建塔；飞锤通过升级获得，建造期间的站位和召唤物寿命决定支援节奏。

## 3. 外观与武装

蓝衬衣、皮围裙与战锤构成工匠身份；等级增加护臂、肩甲、头盔及金属围裙饰件。普通待机横持锤头朝前，等级预览由本级普通待机完整原图生成；疲劳时俯身扶腿，以接地重锤支撑另一手。

### 每一级外形

| 等级 | 当前外形 | 模型 / VisualId | 等级预览 |
| --- | --- | --- | --- |
| 1 | 棕帽、蓝衬衣、浅棕皮围裙，裸露前臂，绳缚石锤 | `Republic_Will_Level1` | `Crown_REP_WILL_L1_Portrait` |
| 2 | 沿用工装与棕帽，双前臂增加银色边箍的棕革护腕，绳缚石锤 | `Republic_Will_Level2` | `Crown_REP_WILL_L2_Portrait` |
| 3 | 棕帽、钢护腕及肩甲，浅棕皮围裙，素钢锤头 | `Republic_Will_Level3` | `Crown_REP_WILL_L3_Portrait` |
| 4 | 钢盔、钢护腕及肩甲，围裙下摆增加竖向金属片，素钢锤头 | `Republic_Will_Level4` | `Crown_REP_WILL_L4_Portrait` |
| 5 | 钢盔、金边肩甲与胸甲、金边金属围裙，棕手套和金边钢锤头 | `Republic_Will_Level5` | `Crown_REP_WILL_L5_Portrait` |

车队升级只为移动选用`Republic_Will_Caravan`并切换Mounted移动，战斗仍沿用对应等级身体；英雄身份胸像独立，等级全身预览使用本级普通横持待机。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_Will_Level1` | `Republic_Will_Level1` / `Republic_Will_Level1` | 默认 / 0 | `Crown_REP_WILL_L1_Portrait` |
| `Republic_Will_Level1Caravan` | `Republic_Will_Level1` / `Republic_Will_Caravan` | CrownModelMatch；MinimumLevel,double,1;MaximumLevel,double,1;Upgrade,string,WILL-CARAVAN / 101 | `Crown_REP_WILL_L1_Portrait` |
| `Republic_Will_Level2` | `Republic_Will_Level2` / `Republic_Will_Level2` | CrownModelMatch；MinimumLevel,double,2;MaximumLevel,double,2 / 2 | `Crown_REP_WILL_L2_Portrait` |
| `Republic_Will_Level2Caravan` | `Republic_Will_Level2` / `Republic_Will_Caravan` | CrownModelMatch；MinimumLevel,double,2;MaximumLevel,double,2;Upgrade,string,WILL-CARAVAN / 102 | `Crown_REP_WILL_L2_Portrait` |
| `Republic_Will_Level3` | `Republic_Will_Level3` / `Republic_Will_Level3` | CrownModelMatch；MinimumLevel,double,3;MaximumLevel,double,3 / 3 | `Crown_REP_WILL_L3_Portrait` |
| `Republic_Will_Level3Caravan` | `Republic_Will_Level3` / `Republic_Will_Caravan` | CrownModelMatch；MinimumLevel,double,3;MaximumLevel,double,3;Upgrade,string,WILL-CARAVAN / 103 | `Crown_REP_WILL_L3_Portrait` |
| `Republic_Will_Level4` | `Republic_Will_Level4` / `Republic_Will_Level4` | CrownModelMatch；MinimumLevel,double,4;MaximumLevel,double,4 / 4 | `Crown_REP_WILL_L4_Portrait` |
| `Republic_Will_Level4Caravan` | `Republic_Will_Level4` / `Republic_Will_Caravan` | CrownModelMatch；MinimumLevel,double,4;MaximumLevel,double,4;Upgrade,string,WILL-CARAVAN / 104 | `Crown_REP_WILL_L4_Portrait` |
| `Republic_Will_Level5` | `Republic_Will_Level5` / `Republic_Will_Level5` | CrownModelMatch；MinimumLevel,double,5;MaximumLevel,double,5 / 5 | `Crown_REP_WILL_L5_Portrait` |
| `Republic_Will_Level5Caravan` | `Republic_Will_Level5` / `Republic_Will_Caravan` | CrownModelMatch；MinimumLevel,double,5;MaximumLevel,double,5;Upgrade,string,WILL-CARAVAN / 105 | `Crown_REP_WILL_L5_Portrait` |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 重锤 `Republic_Will_PrimaryAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |
| 飞锤 `Republic_Will_Hammer` | 远程 / 物理 | `FlyingHammer` | 仅由技能使用，不作为普通攻击选项； |

持续施工通过will-build发起，施法者在举锤与落锤双姿态间轮换，每张姿态停留1.5秒，无起手、收势、音效或附加特效；完成后生成限时自动攻击的[瞭望塔](rep-will-tower.md)。飞锤虽已列为攻击载荷，必须获得will-hammer后才能施放。

## 5. 天生技能

- 破甲 `will-armor-piercing` 使普攻、反击和飞锤无视目标一半护甲。剩余护甲向上取整。瞭望塔不继承此技能。

- 英雄之路 `hero-road`：升级时提高生命、攻击、护盾与SP上限，在偶数等级增加SP恢复；成长百分比在共用乘区相加。
- 英雄坚韧 `hero-tenacity`：本人回合开始恢复生命，达到技能等级门槛后提高恢复量。


| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 建造瞭望塔 `will-build` | 主动 | 消耗SP，在相邻合法空格持续施工建造限时瞭望塔；施工期间不能执行其他行动。 | 单位初始SkillIds；主动点击施放 |

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 破甲锤 `technology-republic-armor-shred` | 被动 | 普通重锤与飞锤攻击原始护甲不低于5点的敌人时获得一层优势。若该敌人同时持盾，这层优势抵消飞锤对持盾目标的远程劣势。 | 购买升级「破甲锤」`WILL-ARMOR_BREAK`，与战锤兵共用被动 |
| 飞锤 `will-hammer` | 主动 | 向射程内敌人投掷可返程战锤，伤害投射自普通重锤攻击并放大；消耗攻击动作，受独立冷却限制。 | 购买升级「飞锤」`WILL-HAMMER`（见第10章）；主动点击施放 |
| 大篷车 `will-caravan` | 被动 | 自身监听移动表现，移动时启用已配置的大篷车模型，结束恢复当前等级人物。 | 购买升级「大篷车」`WILL-CARAVAN`（见第10章）；自动生效 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

下列为正式动画ID；车队只替换移动外观，持续施工仍使用当前等级的身体与装备。

| 外观 | 动画ID | 条件Task | 循环与剧本 |
| --- | --- | --- | --- |
| 等级1 | [Republic_Will_Level1_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_Idle.asset) | `CrownAnimationAlways` | 双待机交替；见第8章 |
| 等级1 | [Republic_Will_Level1_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_Movement.asset) | `CrownAnimationAlways` | 独立低迈步四帧按表现时间循环；车队行见下 |
| 等级1 | [Republic_Will_Level1_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选；见第8章 |
| 等级1 | [Republic_Will_Level1_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级1 | [Republic_Will_Level1_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击及死亡复用；见第8章 |
| 等级1 | [Republic_Will_Level1_FlyingHammer](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_FlyingHammer.asset) | `CrownAnimationAlways` | 单张脱手姿态；投射物独立往返，见第8章 |
| 等级1 | [Republic_Will_Level1_ConstructionPoses](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_ConstructionPoses.asset) | `CrownAnimationAlways` | Task控制举锤/落锤循环；见第8章 |
| 等级2 | [Republic_Will_Level2_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_Idle.asset) | `CrownAnimationAlways` | 双待机交替；见第8章 |
| 等级2 | [Republic_Will_Level2_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_Movement.asset) | `CrownAnimationAlways` | 独立低迈步四帧按表现时间循环；车队行见下 |
| 等级2 | [Republic_Will_Level2_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选；见第8章 |
| 等级2 | [Republic_Will_Level2_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级2 | [Republic_Will_Level2_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击及死亡复用；见第8章 |
| 等级2 | [Republic_Will_Level2_FlyingHammer](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_FlyingHammer.asset) | `CrownAnimationAlways` | 单张脱手姿态；投射物独立往返，见第8章 |
| 等级2 | [Republic_Will_Level2_ConstructionPoses](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_ConstructionPoses.asset) | `CrownAnimationAlways` | Task控制举锤/落锤循环；见第8章 |
| 等级3 | [Republic_Will_Level3_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_Idle.asset) | `CrownAnimationAlways` | 双待机交替；见第8章 |
| 等级3 | [Republic_Will_Level3_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_Movement.asset) | `CrownAnimationAlways` | 独立低迈步四帧按表现时间循环；车队行见下 |
| 等级3 | [Republic_Will_Level3_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选；见第8章 |
| 等级3 | [Republic_Will_Level3_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级3 | [Republic_Will_Level3_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击及死亡复用；见第8章 |
| 等级3 | [Republic_Will_Level3_FlyingHammer](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_FlyingHammer.asset) | `CrownAnimationAlways` | 单张脱手姿态；投射物独立往返，见第8章 |
| 等级3 | [Republic_Will_Level3_ConstructionPoses](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_ConstructionPoses.asset) | `CrownAnimationAlways` | Task控制举锤/落锤循环；见第8章 |
| 等级4 | [Republic_Will_Level4_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_Idle.asset) | `CrownAnimationAlways` | 双待机交替；见第8章 |
| 等级4 | [Republic_Will_Level4_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_Movement.asset) | `CrownAnimationAlways` | 独立低迈步四帧按表现时间循环；车队行见下 |
| 等级4 | [Republic_Will_Level4_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选；见第8章 |
| 等级4 | [Republic_Will_Level4_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级4 | [Republic_Will_Level4_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击及死亡复用；见第8章 |
| 等级4 | [Republic_Will_Level4_FlyingHammer](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_FlyingHammer.asset) | `CrownAnimationAlways` | 单张脱手姿态；投射物独立往返，见第8章 |
| 等级4 | [Republic_Will_Level4_ConstructionPoses](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_ConstructionPoses.asset) | `CrownAnimationAlways` | Task控制举锤/落锤循环；见第8章 |
| 等级5 | [Republic_Will_Level5_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_Idle.asset) | `CrownAnimationAlways` | 双待机交替；见第8章 |
| 等级5 | [Republic_Will_Level5_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_Movement.asset) | `CrownAnimationAlways` | 独立低迈步四帧按表现时间循环；车队行见下 |
| 等级5 | [Republic_Will_Level5_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选；见第8章 |
| 等级5 | [Republic_Will_Level5_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级5 | [Republic_Will_Level5_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击及死亡复用；见第8章 |
| 等级5 | [Republic_Will_Level5_FlyingHammer](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_FlyingHammer.asset) | `CrownAnimationAlways` | 单张脱手姿态；投射物独立往返，见第8章 |
| 等级5 | [Republic_Will_Level5_ConstructionPoses](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_ConstructionPoses.asset) | `CrownAnimationAlways` | Task控制举锤/落锤循环；见第8章 |
| 车队 | [Republic_Will_Caravan_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Caravan_Movement.asset) | `CrownAnimationAlways` | Task监听移动起止，显示轮辐相位四帧并恢复当级人物 |


五级疲劳正式动画与固定镜头Edit Mode对照（非游戏截图）：

| 等级 | 正式动画 | 疲劳双帧及镜像 | 全部动作、红蓝与双向 |
| --- | --- | --- | --- |
| 1 | [Republic_Will_Level1_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level1_Fatigue.asset) | [双帧](../../../media/art/fatigue/republic-will-level1-fatigue-native-frames.png) | [全动作](../../../media/art/fatigue/republic-will-level1-all-poses.png) |
| 2 | [Republic_Will_Level2_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level2_Fatigue.asset) | [双帧](../../../media/art/fatigue/republic-will-level2-fatigue-native-frames.png) | [全动作](../../../media/art/fatigue/republic-will-level2-all-poses.png) |
| 3 | [Republic_Will_Level3_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level3_Fatigue.asset) | [双帧](../../../media/art/fatigue/republic-will-level3-fatigue-native-frames.png) | [全动作](../../../media/art/fatigue/republic-will-level3-all-poses.png) |
| 4 | [Republic_Will_Level4_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level4_Fatigue.asset) | [双帧](../../../media/art/fatigue/republic-will-level4-fatigue-native-frames.png) | [全动作](../../../media/art/fatigue/republic-will-level4-all-poses.png) |
| 5 | [Republic_Will_Level5_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Will_Level5_Fatigue.asset) | [双帧](../../../media/art/fatigue/republic-will-level5-fatigue-native-frames.png) | [全动作](../../../media/art/fatigue/republic-will-level5-all-poses.png) |

完整透明源图沿Originals镜像目录保存，运行帧按正式布局及最高地图缩放导出；[内置imagegen提示词与正式配准](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/will-prompts.json)用于来源追溯，当前参数以正式动画资产为准。十张新图、原动作与移动分支由生产Controller采样复核。

## 8. 动画剧本

- 疲劳：五级普通及大篷车分支分别映射本级`Republic_Will_LevelN_Fatigue`。双膝微屈、俯身低头喘息，一手扶腿，另一手扶笔直接地的重锤；两帧胸肩与头部小幅起伏，每帧0.8秒。保留本级工装、护甲、手套及石锤/钢锤，原锤柄在握点前后连续。移动、攻击与受击仍使用原动作，车队停止移动后恢复本级疲劳人物，所属阵营回合开始恢复普通待机。
- 待机与移动：闲置在两张横持锤姿态间停留交替；移动以交叉步/开步交换近远腿的前后与承重，双脚贴近地面、膝盖保持低位，每帧0.3秒循环；车队升级授予will-caravan自身监听Task，开始移动才启用完整车体四帧、停止后撤回；两轮始终各八辐，轮辐在正十字/斜十字与半轮辐相位间交替，车篷、箍带、车厢、轮缘和轮心保持，原单帧A直接复用。五级人物移动共二十张完整重新生成的画稿，以原级待机为角色、画风和装备参考，整帧包含身体、衣甲、双手与横持锤；经整图均匀像素配准对齐站高与靴底。原待机、攻击、飞锤和施工图保持。身体尺度与落脚基线沿同一模型布局。
- 普通攻击：合法近战触发，从符合条件的两张重锤姿态中选取；首帧接触，目标受击同时出现。位移与虚影由正式表现Task配置，攻击者前移、受击者推远且不改逻辑格；接触声音随事件执行，结束后回待机。
- 受击与死亡：按实际受创选择轻、重反应，死亡直接使用同一重受击帧和声音并渐隐；存活受击显示配置虚影并恢复站位。
- 飞锤：获得独立技能后显示当级FlyingHammer的单张脱手姿态；投射物从当级脱手姿态的掌心飞出，按独立弹道命中并返回，目标等待实际抵达才受击。往返期间保持空手，返回后直接恢复当级待机；没有起手、接取或收势序列。
- 持续施工：will-build成功后给自己挂载CrownChannelAnimation，读取Construction映射；每级仅举锤、落锤两张，首张锤头高举过头、身体轻微后仰且直柄连续。Task每1.5秒切换，双向脚底对齐，全部衣甲和工具与当级静止帧一致；不播放声音、不生成虚影或其他特效。暂停与交战遮挡保持相位；取消、完成或死亡结束，未取消施工则遮挡后继续。

三级举锤的金属反光收在锤头和护甲轮廓内。[三级双向动作采样](../../../media/art/unit-redraw-20261211/republic-will-level3-white-light.png)

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

升级图标统一使用被动浅蓝底：射击孔采用三箭，希腊火采用喷火器，加固建筑采用石砌墙，火枪采用从石墙射击孔伸出的火枪，枪身略收进孔内、较长枪管越过墙体右沿，沿用粗轮廓和简化手绘块面。破甲使用 `Crown_Tech_republic_armor_shred` 浅蓝被动图标，升级破甲锤使用 `Crown_Will_Upgrade_ARMOR_BREAK`。飞锤的升级与主动技能使用分别对应浅蓝和深蓝的独立资源。威尔的建塔主动技能直接使用瞭望塔单位的像素头像加深蓝底，保留单位头像的像素画风；单位自身透明头像不变，英雄升级项仍使用手绘插画。


单位简版头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_Will_Transparent`，以当前5级正常待机帧为参考，采用透明背景、三头身、无五官像素全身像。招募身份头像由英雄表 `PortraitKey` 配置：`Crown_Will_Portrait`，透明手绘胸像以棕帽、蓝工装、皮围裙和肩侧锤头为识别特征。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 英雄身份、升级与成长 | [CrownHeroCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv)；[CrownHeroUpgradeCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)；[CrownHeroProgression.asset](../../../../Assets/Resources/Crown/Data/CrownHeroProgression.asset) |



四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_Will_Caravan](../../../media/art/unit-four-frame-movement/republic-will-caravan.png)、[Republic_Will_Level1](../../../media/art/unit-four-frame-movement/republic-will-level1.png)、[Republic_Will_Level2](../../../media/art/unit-four-frame-movement/republic-will-level2.png)、[Republic_Will_Level3](../../../media/art/unit-four-frame-movement/republic-will-level3.png)、[Republic_Will_Level4](../../../media/art/unit-four-frame-movement/republic-will-level4.png)、[Republic_Will_Level5](../../../media/art/unit-four-frame-movement/republic-will-level5.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

## 10. 升级项

| 升级 | 当前效果 | 点数 / 前置 / 互斥 | 入口Task |
| --- | --- | --- | --- |
| 飞锤 `WILL-HAMMER` | 获得飞锤技能；授予技能`will-hammer`，见第6章 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 大力飞掷 `WILL-STRONG_THROW` | 延长飞锤射程，飞锤击杀敌军时恢复自身SP。 | 1点；前置：WILL-HAMMER；互斥：无 | Attributes → CrownTechnologyApply |
| 破甲锤 `WILL-ARMOR_BREAK` | 获得被动技能 `technology-republic-armor-shred`，见第6章。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 皮糙肉厚 `WILL-TOUGH` | 提高护盾上限。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 铸甲师 `WILL-ARMORER` | 提高护甲。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 瞭望台 `WILL-LOOKOUT` | 增加瞭望塔射程并延长持续时间。 | 1点；前置：无；互斥：无 | Attributes;SummonAttributes;UnitModifiers → CrownTechnologyApply;CrownHeroSummonAttributes;CrownTechnologyModifier |
| 射击孔 `WILL-PORTS` | 对同一目标三连发，每发伤害降低。目标死亡即停止射击。 | 1点；前置：无；互斥：无 | Attributes;SummonAttributes → CrownTechnologyApply;CrownHeroSummonAttributes |
| 火枪 `WILL-MUSKET` | 为塔改装火枪并增加火力与射程，与希腊火互斥。 | 1点；前置：无；互斥：WILL-GREEK-FIRE | Attributes;SummonAttributes → CrownTechnologyApply;CrownHeroSummonAttributes |
| 希腊火 `WILL-GREEK-FIRE` | 塔改用希腊火，移除物理标签、无视护甲，对林地敌人具有优势；与火枪互斥。 | 1点；前置：无；互斥：WILL-MUSKET | Attributes → CrownTechnologyApply |
| 加固建筑 `WILL-REINFORCE` | 提高塔生命上限与护甲，切换石质模型。 | 1点；前置：无；互斥：无 | Attributes;SummonAttributes → CrownTechnologyApply;CrownHeroSummonAttributes |
| 工程精熟 `WILL-MASTERY` | 降低建塔SP消耗。 | 1点；前置：无；互斥：无 | Attributes;UnitModifiers → CrownTechnologyApply;CrownTechnologyModifier |
| 大篷车 `WILL-CARAVAN` | 提高移动力，采用骑乘地形消耗；授予`will-caravan`被动，移动期间启用四帧车队外形，结束恢复当级人物。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |

升级入口只应用当前英雄实例的效果与授予；点数、前置、互斥和已学状态由英雄升级动作统一维护。未授予技能ID的升级效果仍在本章列出，不混入技能表。
