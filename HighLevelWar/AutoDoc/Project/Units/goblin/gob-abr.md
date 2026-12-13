# 重装野猪骑士

## 1. 基本信息与一句话描述

ID：`Goblin_ArmoredBoarRider`；阵营：哥布林；三本普通兵种。高阶野猪骑兵，以刀盾和护甲承担机动近战。

## 2. 单位定位

用于侧翼支援与正面补位；人口投入高于普通野猪骑士，仍需避开集中火力。

## 3. 外观与武装

草绿哥布林赤脚坐简鞍，无镫；残破红褐衣服、粗铁盔和零散甲片。身侧直背宽前端斜切刀尖砍刀，另一手握破木条圆盾背把。棕黑野猪额头一片铁片，四足步态与骑手随鞍动作组成完整单体。 成年矮小哥布林的头部相对躯干略大，尖耳向上；全套动作采用哑光锻铁、风化木盾和有磨损的皮具。野猪背鬃成簇，棕毛沿躯干与四肢分层，赤脚自然垂在鞍带旁。围巾承担主要队伍色。

骑手与野猪按哥布林骑乘主体尺度共同登记，保留骑乘姿态与坐骑体量；蹄底对齐占地底边属性条上方的共同基线。骑手、坐骑与武器在原帧中整体缩小，透明留白保留落脚位置；各动作共用现有模型布局。

## 4. 攻击与特殊行为

普通攻击为单目标近战物理。不附加冲锋、践踏或溅射。

## 5. 天生技能

无独立天生技能。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_ArmoredBoarRider_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_ArmoredBoarRider_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_ArmoredBoarRider_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_ArmoredBoarRider_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳待机 | `Goblin_ArmoredBoarRider_Fatigue` | `CrownAnimationNotMoving`；疲劳状态双帧各0.8秒循环 |
| 双待机 | `Goblin_ArmoredBoarRider_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_ArmoredBoarRider_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

疲劳时骑手保持坐姿，俯身低头喘息，持刀前臂靠腿、砍刀低垂，另一手仍持木盾，每帧0.8秒交替呼吸；保留赤脚、原简鞍与无镫结构、衣甲补片、围巾及野猪额甲。两帧蹄底沿普通待机配准，刀柄、握点、护手和刀根保持连续同轴。行动或受击结束后按疲劳状态恢复；所属阵营回合开始清除后恢复普通双待机。

移动使用独立绘制的四张低步幅姿态；野猪前后两组近远侧腿分别交换前后与遮挡关系，四蹄贴近地面，骑手保持坐姿、持械与鞍具连续。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_ArmoredBoarRider_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_ArmoredBoarRider_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

疲劳正式资产：[Goblin_ArmoredBoarRider_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Goblin_ArmoredBoarRider_Fatigue.asset)；[疲劳A/B双向](../../../media/art/fatigue/goblin-armored-boar-rider-fatigue-native-frames.png)、[十二张正式动作红青双向](../../../media/art/unit-redraw-20261211/armored-boar-rider-native.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。完整原图与运行图分别位于本外观FlatFrames的Fatigue子目录，本外观选稿和提示词见[十二张逐帧制作记录](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_ArmoredBoarRider/generation-index.json)。

单位：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`中的`Goblin_ArmoredBoarRider`；攻击：同目录`CrownAttackCsvData.csv`中的`Goblin_ArmoredBoarRider_PrimaryAttack`；默认模型：`CrownUnitModelCsvData.csv`中的`Goblin_ArmoredBoarRider`，Priority=0，VisualId=`Goblin_ArmoredBoarRider`。阵营名册为`CrownFactionCsvData.csv`的Goblin行。名称与说明在`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`和`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_ArmoredBoarRider_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_ArmoredBoarRider`，地图预览键`Crown_IdlePreview_Goblin_ArmoredBoarRider`，模型表预览键`Crown_GOB_ABR_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-ABR/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-ABR/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_ArmoredBoarRider](../../../media/art/unit-four-frame-movement/goblin-armoredboarrider.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳刀柄定向修正：[原图、选稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-weapon-handles-2026-11-08/selected-prompts.json)。刀柄从柄尾经闭握手掌、护手至刀根保持直轴连续。
