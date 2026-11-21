# 刺客

## 1. 基本信息与一句话描述

单位ID `Republic_Assassin`，展示名“刺客 / Assassin”，共和国刺客行会的佣兵。使用双匕首连续攻击，绕至敌后获得背袭优势。

## 2. 单位定位

轻装近战突击单位，适合利用移动寻找敌后站位；无护甲且生命较低，不适合承受正面集火。共和国招募列表与执政官的机动编制包含此单位。

## 3. 外观与武装

成年人的修长头身比，遮面面具只露出眼部，配深色兜帽长风衣，下摆延伸至靴口，开衩保留迈步与踢腿轮廓。蓝色腰带承担玩家阵营染色；棕色皮手套、皮靴与钢灰双匕首保持本色。双手均反手握持匕首，刀刃从小指侧伸出，刀柄尾部位于拇指侧；所有姿态保持同一握法。待机半蹲、略向前倾，一手持刀在前，另一手持刀在后；双待机只作小幅肩胸变化。画面使用同类步兵的深描边与简洁明暗块，独立头肩胸像不采用写实皮肤纹理。

## 4. 攻击与特殊行为

普通攻击 `Republic_Assassin_Daggers` 使用二连击。四个攻击姿态为戳刺、反身刺、扎刺与背身高踢；每次打击沿既有动作候选机制抽选，姿态名称不额外产生打击次数。效果见天生技能。

## 5. 天生技能

- 背袭 `republic-backstab`：比较双方占地中心的横向位置与敌人受击前的左右朝向。从背后攻击获得优势，同列不触发。一次二连击沿用第一刀命中前的背后判定，具体目标预览与实际结算一致。
- 二连击 `double-strike`：双剑图标提示普通攻击连续打击的特征。此被动不增加属性或攻击次数，不能主动施放。

## 6. 可获得技能

当前无专属后续技能。

## 7. 动画清单

基准帧 `Crown_REP_ASN_Idle_A`，VisualId 为 `Republic_Assassin`。以同阶弩民兵的屈膝待机为体型参照，靴底与同阶步兵的地面基线对齐。全部姿态沿用统一布局。正式动画资产位于 `Assets/Resources/Crown/Data/Animations/`。

| 动画ID | 条件Task | 姿态与循环 | 剧本 |
| --- | --- | --- | --- |
| `Republic_Assassin_Idle` | `CrownAnimationNotMoving` | Idle_A/B交替 | 第8章 |
| `Republic_Assassin_Fatigue` | `CrownAnimationNotMoving` | 双帧喘息，每帧0.8秒 | 第8章 |
| `Republic_Assassin_Movement` | `CrownAnimationMoving` | Move_A/B/C/D，四帧循环 | 第8章 |
| `Republic_Assassin_PrimaryAttack` | `CrownAnimationNotMoving` | Thrust、ReverseStab、DoubleStab（稳定资源键，实际为扎刺）、Kick四个单帧候选 | 第8章 |
| `Republic_Assassin_HitReaction_Light` | `CrownAnimationLightHit` | Hit_Light单帧 | 第8章 |
| `Republic_Assassin_HitReaction_Heavy` | `CrownAnimationHeavyHit` | Hit_Heavy单帧，死亡复用 | 第8章 |

## 8. 动画剧本

疲劳时低头屈膝喘息，保持蒙面，反握双匕首低垂于腿外侧。独立双帧以头肩与胸部的小幅变化表达喘息，逐张沿普通待机A核对服装、体型、配色和装备；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-assassin-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/republic-assassin/republic-assassin-registered-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，含左右镜像及红蓝染色。 每帧0.8秒，正式帧偏移匹配普通待机支撑基线，不按每帧包围框缩放。

普通待机：身体伏低并灵活前倾，前手抬至肩侧反握刀尖朝下，后手低于腰侧横向持刀朝后；双帧沿共用待机时钟交替，保持腰带、武器及站距一致。移动依次为 A 近脚落地、B 近脚承重且远脚离地、C 远脚落地、D 远脚承重且近脚离地。两臂随步态反向摆动，匕首沿各自虎口和腕部方向握持。每帧 0.3 秒，A 和 C 播放落脚音，沿移动表现时钟连续循环，停止后回待机。

普通攻击：由当前模型的Primary映射至四候选攻击组，选中姿态在零时刻即时命中。戳刺反握向右前方送刀；反身刺转为身体朝左、背对右侧敌人，反手向身后右侧刺出；扎刺举臂将反握刀尖向下扎入；背身高踢将躯干转离敌人，后腿抬至头部高度向右后方踢击，双刀仍收持在身侧。沿 `CrownAnimationActionPresentation` 的Motion/Echo呈现位移与扩散虚影，声音取近战刀刃声；每击复用既有候选抽选与攻击节奏，结束回当前待机。

四攻击图均带银蓝风痕：戳刺与反身刺沿刀尖刺出方向形成短风痕，扎刺沿举刀向下的路径形成弧线，背身高踢沿抬腿路径形成弧形风痕。风痕避开手掌与刀柄，双刀保持直柄直刃。

轻受击：双前臂在胸前交叉，双手靠近肩侧、反握双匕首交叉格挡；这只是受击姿态，不新增格挡效果。重受击：肩胸后仰、面朝上，双膝保留支撑，双刀仍保留。两者沿 `CrownAnimationHitPresentation` 使用同帧虚影与受击声；致死直接复用重受击及渐隐，再沿原生命周期清理。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_Assassin_Transparent`，以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像；运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_Assassin_Transparent.png`。

- 单位、攻击、模型、阵营、技能：`Assets/Resources/Crown/Data/` 下的 `CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`、`CrownFactionCsvData.csv`、`CrownSkillCsvData.csv`。
- 布局：`CrownPresentationData.asset` 中的 `Republic_Assassin`。
- 运行姿态：`Assets/Resources/Crown/Art/Units/FlatFrames/Republic_Assassin/Crown_REP_ASN_*.png`；完整原图按同路径镜像存于 `ArtSources/Animations/Originals/`。四张移动帧的[整帧重绘提示词及步态草图](../../../../ArtSources/Animations/FrameBakeSources/republic-assassin-walk-four-frame-2026-11-20/prompts.json)随源图归档。
- 头像：`Crown_REP_ASN_Portrait`；地图全身预览及移动终点虚影：`Crown_IdlePreview_Republic_Assassin`；被动图标：`Crown_Skill_Backstab`、`Crown_Skill_DoubleStrike`。
- 本地化：`Assets/Resources/Crown/Localization/Loc_zh_CN.csv` 与 `Loc_en_US.csv` 中的 `CROWN_UNIT_REP_ASN_*`、`CROWN_ATTACK_REP_ASN_DAGGERS` 和两个被动技能键。
- AI：`Assets/Resources/Crown/AI/republic-consul/` 的 roster/tactics。
- 画风与固定尺度对照见 [兵种美术文档](../../../Art/Modules/units/units.md)。

疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_Assassin_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-ASN-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/flying-mounts-guard-assassin-prompts.json)保留八帧最终提示词、引用原图及修正来源。
