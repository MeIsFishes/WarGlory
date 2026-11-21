# 艾略特 · 民兵队长

## 1. 基本信息与一句话描述

配置ID：`Republic_Elliott`。阵营：共和国。英雄身份ID：`ELLIOTT`；称号：民兵队长。

一句话描述：从城镇民兵队长走上前线。他不以血统号令军队，而以守住阵线、亲身破敌赢得追随。

名称键：`CROWN_HERO_ELLIOTT_DISPLAYNAME`；描述键：`CROWN_HERO_ELLIOTT_DESCRIPTION`。

## 2. 英雄定位

剑盾前线英雄，依靠亲自击杀触发天生战场楷模支援附近友军；升级可向输出、生存或团队增益发展。

## 3. 外观与武装

露面钢盔、蓝披风、剑与圆盾构成连续身份；随等级增加护臂、锁甲、腿甲及金属盾面，详见逐级外形。

### 每一级外形

| 等级 | 当前外形 | 模型 / VisualId | 等级预览 |
| --- | --- | --- | --- |
| 1 | 蓝白布衣、蓝披风、皮护臂与蓝面圆盾。 | `Republic_Elliott_Level1` / `Republic_Elliott_Level1` | ![艾略特 · 民兵队长等级1预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L1_Preview.png) |
| 2 | 保留披风与蓝盾，增加皮胸甲与金属前臂护具，仍为裸手。 | `Republic_Elliott_Level2` / `Republic_Elliott_Level2` | ![艾略特 · 民兵队长等级2预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L2_Preview.png) |
| 3 | 增加锁甲裙摆和金属手套，仍为蓝面盾。 | `Republic_Elliott_Level3` / `Republic_Elliott_Level3` | ![艾略特 · 民兵队长等级3预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L3_Preview.png) |
| 4 | 全套金属臂腿甲，圆盾为灰木盾面。 | `Republic_Elliott_Level4` / `Republic_Elliott_Level4` | ![艾略特 · 民兵队长等级4预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L4_Preview.png) |
| 5 | 延续全甲与金属盾，头盔增加面颊/颈部防护。 | `Republic_Elliott_Level5` / `Republic_Elliott_Level5` | ![艾略特 · 民兵队长等级5预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L5_Preview.png) |

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_Elliott_Level1` | `Republic_Elliott_Level1` | 默认；Priority=0 | [Crown_REP_ELLIOTT_L1_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L1_Preview.png) |
| `Republic_Elliott_Level2` | `Republic_Elliott_Level2` | CrownModelMatch；MinimumLevel,double,2;MaximumLevel,double,2；Priority=2 | [Crown_REP_ELLIOTT_L2_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L2_Preview.png) |
| `Republic_Elliott_Level3` | `Republic_Elliott_Level3` | CrownModelMatch；MinimumLevel,double,3;MaximumLevel,double,3；Priority=3 | [Crown_REP_ELLIOTT_L3_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L3_Preview.png) |
| `Republic_Elliott_Level4` | `Republic_Elliott_Level4` | CrownModelMatch；MinimumLevel,double,4;MaximumLevel,double,4；Priority=4 | [Crown_REP_ELLIOTT_L4_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L4_Preview.png) |
| `Republic_Elliott_Level5` | `Republic_Elliott_Level5` | CrownModelMatch；MinimumLevel,double,5;MaximumLevel,double,5；Priority=5 | [Crown_REP_ELLIOTT_L5_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L5_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 单手剑 `Republic_Elliott_PrimaryAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

- 英雄之路 `hero-road`：升级时提高生命、攻击、护盾与SP上限，在偶数等级增加SP恢复；成长百分比在共用乘区相加。
- 英雄坚韧 `hero-tenacity`：本人回合开始恢复生命，达到技能等级门槛后提高恢复量。


| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 强力攻击 `elliott-power-strike` | 主动 | 消耗SP，对相邻敌人造成按当前普通攻击放大的物理伤害，占用攻击行动。 | 单位初始SkillIds；主动选择敌人施放 |
| 战场楷模 `elliott-battle-example` | 被动 | 本人击杀敌军后，使附近其他友军在各自下一个本人回合获得伤害增益；同名效果不叠加，鼓舞和旗帜升级可扩展治疗与范围。 | 单位初始SkillIds；获得后自动挂载，不可点击选中 |

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画与候选

| 外观 | 正式动画 | 条件 | 表现 |
| --- | --- | --- | --- |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒循环 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.3秒 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒循环 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.3秒 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒循环 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.3秒 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒循环 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.3秒 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒循环 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.3秒 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |

## 8. 动画剧本

- 强力攻击：先保持本级普通待机首帧并播放低沉起手音，身上金色放射光随蓄力持续 1 秒。随后切换本级原 Primary 攻击候选，沿原位移、剑风与声音演出，同刻在目标身上播放红白交错冲击光线。五级人物攻击图片、配准与候选保持原样；特效各有独立序列，结束清理并恢复待机。

- 疲劳待机：各级以本级普通A为基准俯身低头喘息，右手持接地直剑支撑或压住柄尾，左臂保留低垂圆盾；胸肩与头部小幅起伏，每帧0.8秒，动作或受击结束后按疲劳状态恢复，所属阵营回合开始清除后恢复普通待机。金色柄尾、握柄、护手与刀根保持连续直轴；低级裸手/皮靴、锁甲层、板甲和盾面按各级现有武装分别保留，脚底沿普通A正式基线配准。

- 待机与移动：闲置在本级双待机间停留；移动为五级各四张完整重新生成的剑盾低迈步画稿，以原级图作身份、画风和装备参考，整图配准原站高和脚底。开步A与交叉步B交换近远腿前后和承重，双脚贴地、膝盖保持低位。按每帧0.3秒循环，总长仍为1.2秒。
- 剑盾与成长：外侧手闭握直剑，剑刃斜向右上；内侧手持胸前圆盾。一级皮护腕、二级皮胸甲与钢护腕、三级肩甲/锁甲/钢手套、四级全身板甲与灰木盾、五级护颊盔/塔徽战袍与金属盾分别保持。披风随步势自然垂落。
- 攻击与受击：单手剑沿原合法目标与Primary候选表现，剑盾与衣甲保持当级身份；轻重受击沿实际条件选择，死亡复用重受击并渐隐，结束恢复待机。既有攻击与受击画稿及配置保持。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

强力攻击关联`Republic_Elliott_PowerStrike`载荷，伤害来源为原普通攻击；`PowerStrikeFlash`请求映射本级`Republic_Elliott_LevelN_PowerStrikeFlash`，攻击直接复用`Primary`。主动图标`Crown_Skill_ElliottPowerStrike`为深蓝底手绘剑与金色光线；独立金光和命中光分别为`Shared_Effects_PowerStrikeCast`、`Shared_Effects_PowerStrikeImpact`。[分段采样](../../../media/art/elliott-power-strike-20261118/native-sequence.png)由正式Controller在Edit Mode生成，非游戏截图。

单位简版头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_Elliott_Transparent`，以当前5级正常待机帧为参考，采用透明背景、三头身、无五官像素全身像。招募身份头像由英雄表 `PortraitKey` 配置：`Crown_Elliott_Portrait`，透明手绘胸像以钢盔、蓝披肩与圆形铜扣为识别特征。

五级疲劳双向与全动作红蓝镜像对照如下，均为固定镜头Edit Mode生产Controller采样，非游戏截图；表内普通、疲劳与全部动作共享镜头。完整源图在Originals中本级FlatFrames/Fatigue子目录，运行图在Resources对应镜像目录，[十张原图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/elliott-prompts.json)保存来源。

| 等级 | 疲劳A/B双向 | 普通/疲劳及全动作 |
| --- | --- | --- |
| 1 | [双帧](../../../media/art/fatigue/republic-elliott-level1-fatigue-native-frames.png) | [对照](../../../media/art/fatigue/republic-elliott-level1-all-poses.png) |
| 2 | [双帧](../../../media/art/fatigue/republic-elliott-level2-fatigue-native-frames.png) | [对照](../../../media/art/fatigue/republic-elliott-level2-all-poses.png) |
| 3 | [双帧](../../../media/art/fatigue/republic-elliott-level3-fatigue-native-frames.png) | [对照](../../../media/art/fatigue/republic-elliott-level3-all-poses.png) |
| 4 | [双帧](../../../media/art/fatigue/republic-elliott-level4-fatigue-native-frames.png) | [对照](../../../media/art/fatigue/republic-elliott-level4-all-poses.png) |
| 5 | [双帧](../../../media/art/fatigue/republic-elliott-level5-fatigue-native-frames.png) | [对照](../../../media/art/fatigue/republic-elliott-level5-all-poses.png) |

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_Elliott_Level1](../../../../Assets/Resources/Crown/Art/Heroes/Elliott/Crown_Elliott_Level1.png) |
| 英雄身份、升级与成长 | [CrownHeroCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv)；[CrownHeroUpgradeCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)；[CrownHeroProgression.asset](../../../../Assets/Resources/Crown/Data/CrownHeroProgression.asset) |



四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_Elliott_Level1](../../../media/art/unit-four-frame-movement/republic-elliott-level1.png)、[Republic_Elliott_Level2](../../../media/art/unit-four-frame-movement/republic-elliott-level2.png)、[Republic_Elliott_Level3](../../../media/art/unit-four-frame-movement/republic-elliott-level3.png)、[Republic_Elliott_Level4](../../../media/art/unit-four-frame-movement/republic-elliott-level4.png)、[Republic_Elliott_Level5](../../../media/art/unit-four-frame-movement/republic-elliott-level5.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

## 10. 升级项

| 升级 | 当前效果 | 点数 / 前置 / 互斥 | 入口Task |
| --- | --- | --- | --- |
| 剑锋所向 `ELLIOTT-SWORD_EDGE` | 提高剑攻击的伤害上下限。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 剑斗术 `ELLIOTT-SWORDSMANSHIP` | 剑攻击步兵获得优势。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 越战越勇 `ELLIOTT-BATTLE_VIGOR` | 本人击杀敌军恢复自身生命。 | 1点；前置：无；互斥：无 | Attributes;DeathsSettled → CrownTechnologyApply;CrownKillRecovery |
| 鼓舞 `ELLIOTT-INSPIRE` | 战场楷模额外治疗受影响友军。 | 1点；前置：无；互斥：无 | Attributes;UnitModifiers → CrownTechnologyApply;CrownTechnologyModifier |
| 旌旗犹在 `ELLIOTT-BANNER` | 扩大战场楷模及鼓舞的影响半径。 | 1点；前置：无；互斥：无 | Attributes;UnitModifiers → CrownTechnologyApply;CrownTechnologyModifier |
| 耐力训练 `ELLIOTT-ENDURANCE` | 生命上限+5、移动力+1。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 体质增强 `ELLIOTT-CONSTITUTION` | 生命上限+10，本人回合开始恢复5生命。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 屹立不倒 `ELLIOTT-UNYIELDING` | 受到骑兵近战攻击时，使来袭攻击增加劣势。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |

升级入口只应用当前英雄实例的效果与授予；点数、前置、互斥和已学状态由英雄升级动作统一维护。未授予技能ID的升级效果仍在本章列出，不混入技能表。
