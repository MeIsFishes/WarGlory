# 重装哥布林

## 1. 基本信息与一句话描述

ID：`Goblin_ArmoredGoblin`；哥布林二本普通兵种，大王寨保留招募。以简甲、木盾和单手斧迎战步兵的哥布林前排。

## 2. 单位定位

有护甲的近战前排，擅长对抗步兵；依赖接近目标。

## 3. 外观与武装

草绿皮肤，双尖耳/獠牙、铆钉铁盔与简陋铁甲，棕粗布破边、腰带与对角背带、露脚；颈部原有同形布围改为中暗红色，作为可染所属色，其他棕皮革/木材保持原色。右手单手斧（木柄、金属斧头）、左臂规整竖木板盾（金属边和中心圆脐）。斧刃方向：守势斧刃向身体前方（屏幕右），斧背向后；动作中保持同一斧头绕柄的刚性朝向，不再次反装。盾形与斧柄长度在各动作保持一致。 成年矮小哥布林的头部相对躯干略大，尖耳向上；十二张姿态采用哑光铁甲、磨损木盾和带破边的粗布。围巾承担队伍色。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

单目标近战物理，对Infantry固定增加3点，再交统一伤害结算；

## 5. 天生技能

无。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_ArmoredGoblin_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_ArmoredGoblin_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_ArmoredGoblin_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_ArmoredGoblin_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳 | Goblin_ArmoredGoblin_Fatigue | CrownAnimationNotMoving；疲劳双帧各0.8秒 |
| 双待机 | `Goblin_ArmoredGoblin_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_ArmoredGoblin_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

俯身低头喘息，持斧前臂扶腿、斧头放低，另一手扶垂落鸢盾；保留全部衣甲及原脚底支撑，双帧各0.8秒。 每张均以本外观普通待机A核对衣装、体型、皮色、武装及深色轮廓；正式帧保留普通A倍率，以原脚底和支撑中心配准，俯身屈膝保留自然高度变化。所属阵营回合开始清除疲劳并恢复普通待机；行动、受击或施法结束按当前状态恢复。

[疲劳双向对照](../../../media/art/fatigue/goblin-armored-goblin-fatigue-native-frames.png)及[全部正式动作红青双向](../../../media/art/unit-redraw-20261211/armored-goblin-native.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_ArmoredGoblin_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_ArmoredGoblin_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

- 单位/攻击/模型：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`的`Goblin_ArmoredGoblin`、CrownAttackCsvData的`Goblin_ArmoredGoblin_PrimaryAttack`、CrownUnitModelCsvData的默认Visual `Goblin_ArmoredGoblin`；名册来自CrownFactionCsvData。
- 双语表：`CROWN_UNIT_GOB_ARM_DISPLAYNAME`、`_DESCRIPTION`、`CROWN_ATTACK_GOB_ARM_PRIMARY_DISPLAYNAME`。
- [二本兵种正式审查](../../../DesignPlan/Review/goblin-tier-two-roster-review.md)。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_ArmoredGoblin_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_ArmoredGoblin`，预览键`Crown_GOB_ARM_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-ARM/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_ArmoredGoblin/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-ARM/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_ArmoredGoblin/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_ArmoredGoblin/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_ArmoredGoblin/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_ArmoredGoblin](../../../media/art/unit-four-frame-movement/goblin-armoredgoblin.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Goblin_ArmoredGoblin_Fatigue.asset)。完整原图与运行图沿本外观FlatFrames/Fatigue子目录在Originals/Resources镜像保存，当前作者参数保存在正式资产。[十二帧原稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_ArmoredGoblin/generation-index.json)。
