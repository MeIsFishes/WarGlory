# 持矛民兵

## 1. 基本信息与一句话描述

配置ID：`Republic_SpearMilitia`。阵营：共和国。

> 共和国的市民自带长矛应征，保卫家乡。<br>
> 持矛民兵只需粮食就能征募。他们以圆盾护身，挺矛迎击骑兵和飞行单位，适合驻守村庄。

名称键：`CROWN_UNIT_REP_PMIL_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_PMIL_DESCRIPTION`。

## 2. 单位定位

持盾反骑步兵，承担村庄防守与前线补充；以长矛近战而非远程投掷作战。

## 3. 外观与武装

蓝白布衣、钢盔与蓝色圆盾；一手持矛，另一臂只持盾。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_SpearMilitia` | `Republic_SpearMilitia` | 默认；Priority=0 | [Crown_REP_PMIL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_PMIL_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 挺矛直刺 `Republic_SpearMilitia_PrimaryAttack` | 近战 / 物理 | `Primary` | 对骑兵或飞行单位有攻击加成；目标同时属于两类时，同组加成只计算一次。 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以 `Crown_REP_PMIL_Idle_Flat_01` 为体型、配色与装备基准。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 双待机 | `Republic_SpearMilitia_Idle` | `CrownAnimationNotMoving`；双姿态循环 |
| 疲劳待机 | `Republic_SpearMilitia_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 移动 | `Republic_SpearMilitia_Movement` | `CrownAnimationMoving`；独立低迈步四帧按移动表现时间循环 |
| 前伸刺击 | `Republic_SpearMilitia_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧，不循环 |
| 持盾上挑 | `Republic_SpearMilitia_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧，不循环 |
| 轻受击 | `Republic_SpearMilitia_HitReaction_Light` | `CrownAnimationLightHit`；单帧 |
| 重受击与致死 | `Republic_SpearMilitia_HitReaction_Heavy` | `CrownAnimationHeavyHit`；致死复用并渐隐 |

两个攻击姿态属于同一攻击组，不按伤害轻重区分。详见[动画剧本](#8-动画剧本)。[原待机/攻击/受击双向预览](../../../media/art/militia-falcon-attacks/republic_spearmilitia-all-poses.png)为正式运行帧通过生产Controller的固定镜头 Edit Mode 采样，非游戏截图；上排朝右、下排朝左，从左至右为待机A、待机B、前刺、上挑、轻受击、重受击。

## 8. 动画剧本

疲劳时俯身扶接地长矛，另一臂保留低垂圆盾。两张独立完整姿态以头肩和胸部小幅变化表达喘息；普通待机A为衣甲、体型、颜色及装备参照。所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-spear-militia-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/republic-spear-militia-all-poses.png)均为固定镜头、同尺度Edit Mode生产Controller采样；后者含左右镜像和红蓝染色。

待机保持一手握矛、另一臂持蓝色圆盾，两张独立姿态交替；移动使用独立的开步与交叉步，交换近远腿的前后与承重，双脚贴近地面；手套、盾牌与长矛沿待机保持，脚步声随帧触发。移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

前刺屈膝前探，持矛手随手臂伸向前方，握点超过盾面，另一臂弯曲并在盾后握持；矛杆从柄尾经唯一握点至金属矛尖保持同一直线，尖端有沿刺出方向的短剑风。上挑转肩侧身、自然前伸持矛臂，以正常臂长把矛挑向前上方，另一手持续持盾。矛后段位于近侧抬臂下方，从腋下外侧向后露出；上臂与杆身具有明确前后关系，杆不横贴在上臂表面，也不穿入躯干。武器保持待机的尺度，矛尖带沿向上路径的淡蓝白风痕。上挑采用全新完整绘制的单帧，一手握矛、一手握盾后把手。[待机与上挑双向对照](../../../media/art/spear-upswing/republic-spear-militia-idle-upswing.png)采用同一镜头和地图尺度。

近战接触时使用一个完整攻击姿态，无投射物；前探位移与向外扩散的虚影由既有表现时钟驱动，接触帧触发已有声音，结束恢复待机。轻重受击使用各自单帧、命中声与原位移/虚影配置，致死复用重受击并渐隐；不把程序虚影烘焙进主体图。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_SpearMilitia_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_SpearMilitia_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 攻击原图 | [前伸刺击](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_SpearMilitia/Crown_REP_PMIL_Pose_PrimaryAttack_01.png)；[持盾上挑](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_SpearMilitia/Crown_REP_PMIL_Pose_PrimaryAttack_02.png) |
| 攻击运行帧 | [前刺](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Republic_SpearMilitia/Crown_REP_PMIL_Pose_PrimaryAttack_01.png)；[上挑](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Republic_SpearMilitia/Crown_REP_PMIL_Pose_PrimaryAttack_02.png) |
| 初始头像 | [Crown_REP_PMIL](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_PMIL.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_SpearMilitia/Movement/`；运行图为对应`Assets/Resources/`目录，作者资产为`Republic_SpearMilitia_Movement.asset`。整帧参考原外观重新绘制，按完整头盔与靴底配准，模型布局保持原值，新增帧单独按身体地标配准。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_SpearMilitia](../../../media/art/unit-four-frame-movement/republic-spearmilitia.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_SpearMilitia_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-PMIL-Fatigue/`，运行帧位于对应`Assets/Resources/`镜像目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/knight-militia-prompts.json)保留逐帧来源。
