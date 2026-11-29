# 哥布林小子

## 1. 基本信息与一句话描述

ID：`Goblin_GoblinBoy`；阵营：哥布林；一本普通兵种。用木棒和破方盾迎战步兵的近战单位。

## 2. 单位定位

近战前排，适合接触步兵；身体脆弱，需要控制交战位置。

## 3. 外观与武装

草绿皮肤、光头和向上挑起的尖耳，成年矮小哥布林的头部相对躯干略大。仅穿一条不透明的浅褐干草裙式短裤衩，编草腰沿与短叶片覆盖腰胯，躯干、四肢和脚裸露。右手粗木棒，左前臂支撑破木条拼成的方盾；保留木条缺口、绑绳和棒柄形制。皮肤、木材和草叶采用明显深色描边与简洁明暗块，肌肉轮廓克制。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

木棒下砸与向前上挑为同一普攻的候选姿态，风痕沿棒头运动方向收束；对步兵的附加伤害读取攻击配置。

## 5. 天生技能

当前无独立技能配置。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_GoblinBoy_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_GoblinBoy_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_GoblinBoy_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_GoblinBoy_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳 | Goblin_GoblinBoy_Fatigue | CrownAnimationNotMoving；疲劳双帧各0.8秒 |
| 双待机 | `Goblin_GoblinBoy_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_GoblinBoy_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

低头俯身喘息，持棒前臂扶腿，木棒放低、破方盾垂持；双脚维持普通待机支撑，两张独立姿态头肩胸部微动，每帧0.8秒。 每张均以本外观普通待机A核对衣装、体型、皮色、武装及深色轮廓；正式帧保留普通A倍率，以原脚底和支撑中心配准，俯身屈膝保留自然高度变化。所属阵营回合开始清除疲劳并恢复普通待机；行动、受击或施法结束按当前状态恢复。

[疲劳双向对照](../../../media/art/fatigue/goblin-boy-fatigue-native-frames.png)及[普通、疲劳与全动作红蓝镜像](../../../media/art/fatigue/goblin-boy-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_GoblinBoy_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_GoblinBoy_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位、攻击和模型分别位于`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`；模型ID=`Goblin_GoblinBoy`，攻击ID=`Goblin_GoblinBoy_PrimaryAttack`。双语文本位于`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`与`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinBoy_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_GoblinBoy`，预览键`Crown_GOB_BOY_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BOY/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinBoy/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-BOY/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinBoy/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinBoy/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinBoy/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_GoblinBoy](../../../media/art/unit-four-frame-movement/goblin-goblinboy.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Goblin_GoblinBoy_Fatigue.asset)。完整原图与运行图沿本外观FlatFrames/Fatigue子目录在Originals/Resources镜像保存，当前作者参数保存在正式资产。[成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-infantry-casters-prompts.json)。
