# 僧侣战士

## 1. 基本信息与一句话描述

配置ID：`Northern_WarriorMonk`，北境之民二本普通单位。轻装骑乘单位，以机动骑枪支援前线。

## 2. 单位定位

轻装骑乘单位，以机动骑枪支援前线。

## 3. 外观与武装

兜帽、披肩和鞍毯的深色布面随玩家换色，浅色十字纹布袍与棕马保留本色。

披甲骑手、宗教披肩和十字纹布袍，棕马、鞍具、马镫与完整长矛；披肩和鞍毯为蓝色衣料。

## 4. 攻击与特殊行为

僧侣战士使用骑枪近战，单位具有骑兵标签。

## 5. 天生技能

无。

## 6. 可获得技能

所属玩家在王廷研究圣愚后，具有正教标签的本单位获得被动技能「圣愚」（`technology-northern-holy-fool`）。受到致死伤害时保留 1 点生命值，独立冷却 10 个己方回合。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_WarriorMonk/`；含疲劳双帧的完整人物帧共10张。

| 动画ID（统一前缀`Northern_WarriorMonk_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；独立疲劳双帧，各0.8秒 |
| Movement | CrownAnimationMoving；四张不同的完整帧各0.3秒，连续移动保持相位 |
| PrimaryAttack_A / PrimaryAttack_B | CrownAnimationNotMoving；同一近战模式两候选姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

骑手低头俯向马颈喘息，保留完整长矛、披甲、十字纹衣袍、卷毯和马具；棕马四蹄静立、头颈略低，缰绳保持连接。两张完整姿态以胸肩的小幅变化构成呼吸，不缩放或平移整图；正式帧配准保持相对普通待机A的支撑基线和体型。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

待机在同一角色双姿态间小幅交替。移动为四张完整马步，沿公共移动时钟播放姿态及蹄声事件，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影，不配置远程释放或弹体。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_WarriorMonk_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_WarriorMonk_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_WMK_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_WarriorMonk/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_WarriorMonk/`。独立头像`Crown_NOR_WMK_Portrait`位于Units/Portraits，全身预览`Crown_IdlePreview_Northern_WarriorMonk`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。
疲劳正式资产：Northern_WarriorMonk_Fatigue，位于同外观Animations目录；完整原图与运行图沿各自Fatigue子目录镜像保存。[疲劳双向采样](../../../media/art/fatigue/northern-warrior-monk-fatigue-native-frames.png)与[全部姿态镜像/染色](../../../media/art/fatigue/northern-warrior-monk-all-poses.png)均为固定镜头同尺度Edit Mode生产Controller证据，非游戏截图。[本轮完整源图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-casters-beasts-prompts.json)仅作制作追溯，实际参数以正式动画资产为准。
