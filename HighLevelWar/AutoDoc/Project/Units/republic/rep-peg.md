# 飞马骑士

## 1. 基本信息与一句话描述

配置ID：`Republic_PegasusKnight`。阵营：共和国。

一句话描述：飞马骑士在高空操练长枪，将共和国的军旗带过山岭。他们擅长快速迂回，对大型生物、陆地骑兵和飞行目标尤其有威胁。

名称键：`CROWN_UNIT_REP_PEG_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_PEG_DESCRIPTION`。

## 2. 单位定位

高速空中持枪骑兵，用于跨地形迂回，针对大型、陆骑和飞行目标；占两格，需考虑落点空间。

## 3. 外观与武装

露面棕发的蓝白布衣骑手骑白色飞马，不戴头盔、不持盾；使用独立长枪，双翼随动作扇动。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_PegasusKnight` | `Republic_PegasusKnight` | 默认；Priority=0 | [Crown_REP_PEG_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_PEG_Preview.png) |

## 4. 攻击与特殊行为

待机按普通单位的停留节奏交替展示上下翼姿态；移动复用同一套完整帧，按移动表现时间每0.6秒交替，跨格不重置，骑手与坐骑的身体配准及朝向保持一致。

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 飞马长枪 `Republic_PegasusKnight_LanceAttack` | 近战 / 物理 | `Primary` | 对Large, LandCavalry, Flying有攻击加成； |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 反魔法训练 `technology-republic-anti-magic-training` | 被动 | 增加对法师的伤害；科技的魔法减伤属于另一个IncomingDamage响应，并非此被动本身。 | 科技「反魔法训练」`republic-anti-magic-training`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Republic_PegasusKnight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Republic_PegasusKnight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Republic_PegasusKnight_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Republic_PegasusKnight_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Republic_PegasusKnight_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 疲劳待机 | `Republic_PegasusKnight_Fatigue` | 疲劳时双帧循环，每帧0.4秒 |
| 移动 | `Republic_PegasusKnight_Movement` | `CrownAnimationMoving`；双帧按移动表现时间循环 |

## 8. 动画剧本

疲劳时骑手低头俯向马颈，飞马以较低翼姿慢拍并保持四腿蜷曲悬空。独立双帧以头肩/胸部及相应翼姿的小幅变化表达喘息，逐张沿普通待机A核对服装、体型、配色和装备；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-pegasus-knight-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/republic-pegasus-knight-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，含左右镜像及红蓝染色。 疲劳每帧0.4秒，以坐骑胸腹/肩背保持悬空锚点，翼尖、蹄爪与尾部随姿态保留，不吸附地面。

移动复用上下翼两张完整姿态，按移动表现时间每0.6秒交替；身体、羽翼或翼膜及骑乘装备保持同一配准。

闲置在双待机之间停留交替。移动以每0.6秒的两张完整姿态交替；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_PegasusKnight_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_PegasusKnight_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_PegasusKnight_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-PEG-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/flying-mounts-guard-assassin-prompts.json)保留八帧最终提示词、引用原图及修正来源。

疲劳仍持续扇动双翼：A下拍、B明显上拍，每帧0.4秒循环；头部/骑手保持疲态，躯干保持悬空位置。[上拍修正来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/wing-correction-prompts.json)。
