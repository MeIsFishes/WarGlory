# 重装野猪骑士

## 1. 基本信息与一句话描述

ID：`Goblin_ArmoredBoarRider`；阵营：哥布林；三本普通兵种。高阶野猪骑兵，以刀盾和护甲承担机动近战。

## 2. 单位定位

用于侧翼支援与正面补位；人口投入高于普通野猪骑士，仍需避开集中火力。

## 3. 外观与武装

草绿哥布林赤脚坐简鞍，无镫；残破红褐衣服、粗铁盔和零散甲片。身侧直背宽前端斜切刀尖砍刀，另一手握破木条圆盾背把。棕黑野猪额头一片铁片，四足步态与骑手随鞍动作组成完整单体。 成年矮小哥布林的头部相对躯干略大，尖耳向上；全套采用明显深色描边与简洁绘画明暗块，保留职业衣甲和装备识别。 野猪鬃毛以整簇色块表现，保留鞍具、额甲、獠牙和四蹄。

骑手与野猪按哥布林骑乘主体尺度共同登记，保留骑乘姿态与坐骑体量；蹄底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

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
| 攻击候选 | `Goblin_ArmoredBoarRider_PrimaryAttack_Heavy` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_ArmoredBoarRider_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_ArmoredBoarRider_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_ArmoredBoarRider_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Goblin_ArmoredBoarRider_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_ArmoredBoarRider_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

移动使用独立绘制的四张低步幅姿态；野猪前后两组近远侧腿分别交换前后与遮挡关系，四蹄贴近地面，骑手保持坐姿、持械与鞍具连续。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

## 9. 配置与资源索引

单位：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`中的`Goblin_ArmoredBoarRider`；攻击：同目录`CrownAttackCsvData.csv`中的`Goblin_ArmoredBoarRider_PrimaryAttack`；默认模型：`CrownUnitModelCsvData.csv`中的`Goblin_ArmoredBoarRider`，Priority=0，VisualId=`Goblin_ArmoredBoarRider`。阵营名册为`CrownFactionCsvData.csv`的Goblin行。名称与说明在`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`和`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_ArmoredBoarRider_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_ArmoredBoarRider`，预览键`Crown_GOB_ABR_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-ABR/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-ABR/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_ArmoredBoarRider/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_ArmoredBoarRider](../../../media/art/unit-four-frame-movement/goblin-armoredboarrider.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

