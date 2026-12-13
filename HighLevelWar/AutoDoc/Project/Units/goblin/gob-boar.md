# 野猪骑士

## 1. 基本信息与一句话描述

ID：`Goblin_BoarRider`；哥布林二本普通兵种，大王寨保留招募。无鞍无镫骑野猪、挥宽头砍刀的赤脚哥布林骑兵。

## 2. 单位定位

机动近战骑兵，适合转移和寻找侧翼；骑乘不附加野兽或额外冲锋。

## 3. 外观与武装

草绿光头成年哥布林，头部相对躯干略大、尖耳向上；仅穿不透明的浅褐干草裙式短裤衩，裸露躯干、四肢和脚。骑手右手持宽前端砍刀，左手压鬃毛，无盾、无鞍、无镫。野猪保留棕毛、深背鬃、两獠牙、猪吻、四蹄与短尾，无马具。骑手的草绿皮肤、干草裙与野猪的暖棕毛、暗鬃和灰蹄分色，毛层在肩背和四蹄周围随体形整理。

骑手与野猪按哥布林骑乘主体尺度共同登记，保留骑乘姿态与坐骑体量；蹄底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

单目标近战物理；身份Cavalry。

## 5. 天生技能

无。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_BoarRider_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_BoarRider_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_BoarRider_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_BoarRider_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳待机 | `Goblin_BoarRider_Fatigue` | `CrownAnimationNotMoving`；疲劳状态双帧各0.8秒循环 |
| 双待机 | `Goblin_BoarRider_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_BoarRider_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

疲劳时保持无鞍骑乘，骑手俯身低头喘息，空手靠鬃毛，持刀前臂靠腿并低垂砍刀，每帧0.8秒交替呼吸；保留裸上身、草裙、赤脚与无盾、无缰鞍镫的原有武装。两帧蹄底沿普通待机配准，刀柄、握点、护手和刀根保持连续同轴。行动或受击结束后按疲劳状态恢复；所属阵营回合开始清除后恢复普通双待机。

移动使用独立绘制的四张低步幅姿态；野猪前后两组近远侧腿分别交换前后与遮挡关系，四蹄贴近地面，骑手保持裸背坐姿和砍刀握法。两张砍击分别呈现连至刀尖的浅蓝上挑和下劈弧。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_BoarRider_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_BoarRider_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

疲劳画稿沿正式 `Goblin_BoarRider_Fatigue` 动作保存，双帧以肩颈和手部自然起伏区分。

- 单位/攻击/模型：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`的`Goblin_BoarRider`、CrownAttackCsvData的`Goblin_BoarRider_PrimaryAttack`、CrownUnitModelCsvData的默认Visual `Goblin_BoarRider`；名册来自CrownFactionCsvData。
- 双语表：`CROWN_UNIT_GOB_BOAR_DISPLAYNAME`、`_DESCRIPTION`、`CROWN_ATTACK_GOB_BOAR_PRIMARY_DISPLAYNAME`。
- [二本兵种正式审查](../../../DesignPlan/Review/goblin-tier-two-roster-review.md)。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_BoarRider_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_BoarRider`，全身预览键 `Crown_IdlePreview_Goblin_BoarRider`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BOAR/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_BoarRider/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-BOAR/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_BoarRider/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_BoarRider/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_BoarRider/Movement/`，与同外观其他动作共用模型布局和运行精度流程。




疲劳刀柄定向修正：[原图、选稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-weapon-handles-2026-11-08/selected-prompts.json)。刀柄从柄尾经闭握手掌、护手至刀根保持直轴连续。

[当前全动作与红青双色对照](../../../media/art/unit-redraw-20261211/goblin-boar-rider.png)由团结编辑模式下的正式动画控制器逐帧采样。每张正式画稿的生成记录见[逐帧原画和提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_BoarRider/generation-index.json)。
