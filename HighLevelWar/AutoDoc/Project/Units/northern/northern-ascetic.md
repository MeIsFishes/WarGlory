# 苦修士

## 1. 基本信息与一句话描述

ID：`Northern_Ascetic`，北境之民一本步兵。衣衫褴褛的苦修者双手持杖，以积蓄的狂信支撑下一轮搏斗。

## 2. 单位定位

低防护近战，伤害波动较大；通过积累SP开启连续两个己方回合的攻击优势。

## 3. 外观与武装

灰褐破旧兜帽长袍、金色十字、蓝色腰绳，赤足，双手持同一根完整木杖。VisualId和默认模型均为`Northern_Ascetic`；仅对应蓝布参与玩家染色。

## 4. 攻击与特殊行为

`Northern_Ascetic_Staff`请求Primary，1格单次物理攻击；横向前扫与斜向下击为两张独立候选，身体前倾与双手发力不同。狂信为独立技能动作，效果见天生技能。

## 5. 天生技能

`northern-fanaticism`（狂信）：正常出生0SP，后续己方回合恢复5，最多20；施放消耗20，本次和下次己方回合非治疗攻击获得1优势，不占普通攻击，持续期间不可重复施放。右上角显示剩余己方回合，下方显示费用；下一己方回合结束移除。

## 6. 可获得技能

所属玩家在王廷研究圣愚后，具有正教标签的本单位获得被动技能「圣愚」（`technology-northern-holy-fool`）。受到致死伤害时保留 1 点生命值，独立冷却 10 个己方回合。

## 7. 动画清单

动画ID前缀`Northern_Ascetic_`，目录为`Assets/Resources/Crown/Data/Animations/Northern_Ascetic/`。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机随机2～3秒 |
| Fatigue | CrownAnimationNotMoving；独立疲劳双帧，各0.8秒 |
| Movement | CrownAnimationMoving；四帧各0.3秒 |
| PrimaryAttack_A、PrimaryAttack_B | CrownAnimationNotMoving；两张普通攻击候选 |
| Fanaticism | CrownAnimationNotMoving；独立抬杖技能姿态 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

俯身低头，双手扶住接地木杖喘息，保留破袍、金色十字、蓝腰绳与赤足。两张完整姿态以胸肩的小幅变化构成呼吸，不缩放或平移整图；正式帧配准保持相对普通待机A的支撑基线和体型。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

待机双手扶杖，衣袍、足底与身体比例稳定。移动以四张完整人物图表现两侧落脚与经过，低脚步，不拼接腿部。普通攻击沿既有近战接触、虚影与音效演出；两张单候选各保留1.2秒表现配置。狂信抬杖，使用自身Echo，不位移身体；施放结束仍能普通攻击。轻重受击与死亡分别沿通用受力和重受击渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_Ascetic_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_Ascetic_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位、攻击、模型表位于`Assets/Resources/Crown/Data/`；名称/描述键`CROWN_UNIT_NOR_ASC_NAME/DESC`。技能表`CrownSkillCsvData.csv`与`CrownSkillTimedAttributes`正式Task负责效果。主体`Crown_IdlePreview_Northern_Ascetic`，独立头像`Crown_NOR_ASC_Portrait`。含疲劳双帧的十一张完整人物图位于`Crown/Art/Units/FlatFrames/Northern_Ascetic/`，完整原图镜像位于`ArtSources/Animations/Originals/`；普通攻击两帧为完整补绘版，旧坏切片仅保留在Sheets来源归档。

疲劳正式资产：Northern_Ascetic_Fatigue，位于同外观Animations目录；完整原图与运行图沿各自Fatigue子目录镜像保存。[疲劳双向采样](../../../media/art/fatigue/northern-ascetic-fatigue-native-frames.png)与[全部姿态镜像/染色](../../../media/art/fatigue/northern-ascetic-all-poses.png)均为固定镜头同尺度Edit Mode生产Controller证据，非游戏截图。[本轮完整源图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-casters-beasts-prompts.json)仅作制作追溯，实际参数以正式动画资产为准。
