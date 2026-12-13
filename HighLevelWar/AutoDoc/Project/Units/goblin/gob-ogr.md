# 食人魔

## 1. 基本信息与一句话描述

ID：`Goblin_Ogre`；哥布林二本普通兵种，大王寨保留招募。双手持直轴巨棒、完整占地四格的绿色巨型打击者。

## 2. 单位定位

宽厚近战大型单位，通路须容纳完整2×2；主动打击强，反击受固有被动削弱。

## 3. 外观与武装

宽厚绿色大体型、较大裸头、尖耳/下獠牙、红斜肩带/红破腰裙、棕腕绑带与原画裹踝，独立染衣。双手握一根同轴笔直粗木棒，从棒尾过双掌到棒头连续，材质/粗细一致；全动作均持单棒。 全套采用明显深色描边与简洁绘画明暗块，减少皮肤和材质的细碎写实纹理，保留本物种体量与结构。

地图自然身体约为多数普通人类的两倍高，更多覆盖原有2×2格；双脚踩在四格占地的下排两格，脚底对齐占地底边属性条上方的共同基线；属性条按占地宽度加长并留边，位置不随模型画布大小改变。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

普通待机双帧保持同一主体比例，第二帧修正源画布中的横向和足底偏差，已从完整原图重导入并重建预览。[普通双待机与镜像](../../../media/art/ogre-idle/idle-pair.png)左侧两列为食人魔。

单目标近战物理；四格是一个Id、一份生命和行动；范围覆盖多个占格不重复命中。

## 5. 天生技能

**防守不周**（`goblin-poor-defense`）：自己发起的真实反击伤害降低50%，每击一次；不影响主动攻击、承伤、反击资格/次数/射程，不消耗SP。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_Ogre_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_Ogre_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_Ogre_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_Ogre_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳 | Goblin_Ogre_Fatigue | CrownAnimationNotMoving；疲劳双帧各0.8秒 |
| 双待机 | `Goblin_Ogre_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_Ogre_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

下砸沿原木棒末端保留短窄的蓝色风痕。 [正式控制器双向采样](../../../media/art/unit-redraw-20261211/goblin-ogre-regular.png)

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

保持大型食人魔体格，俯身低头喘息，木棒粗头接地、双手扶棒柄上端；双脚稳定，胸肩微动，双帧各0.8秒。 每张均以本外观普通待机A核对衣装、体型、皮色、武装及深色轮廓；正式帧保留普通A倍率，以原脚底和支撑中心配准，俯身屈膝保留自然高度变化。所属阵营回合开始清除疲劳并恢复普通待机；行动、受击或施法结束按当前状态恢复。

[疲劳双向对照](../../../media/art/fatigue/goblin-ogre-fatigue-native-frames.png)及[普通、疲劳与全动作红蓝镜像](../../../media/art/fatigue/goblin-ogre-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_Ogre_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_Ogre_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

[正式全姿态双向染色对照](../../../media/art/fatigue/goblin-ogre-all-poses.png)：重受击采用完整重绘帧，棒尾经双手握点至棒头同轴笔直，保持绿色皮肤、红布和原屈膝支撑关系；致死沿同一重受击帧复用。

- 单位/攻击/模型：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`的`Goblin_Ogre`、CrownAttackCsvData的`Goblin_Ogre_PrimaryAttack`、CrownUnitModelCsvData的默认Visual `Goblin_Ogre`；名册来自CrownFactionCsvData。
- 双语表：`CROWN_UNIT_GOB_OGR_DISPLAYNAME`、`_DESCRIPTION`、`CROWN_ATTACK_GOB_OGR_PRIMARY_DISPLAYNAME`。
- 固有被动：CrownSkillCsvData的`goblin-poor-defense`，复用被动Task与CounterDamageReduction投影。
- [二本兵种正式审查](../../../DesignPlan/Review/goblin-tier-two-roster-review.md)。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_Ogre_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_Ogre`，预览键`Crown_GOB_OGR_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-OGR/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Ogre/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-OGR/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_Ogre/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Ogre/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_Ogre/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_Ogre](../../../media/art/unit-four-frame-movement/goblin-ogre.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Goblin_Ogre_Fatigue.asset)。完整原图与运行图沿本外观FlatFrames/Fatigue子目录在Originals/Resources镜像保存，当前作者参数保存在正式资产。[成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-infantry-casters-prompts.json)。

食人魔全动作表使用240世界单位宽视口、1.5像素/世界单位，完整保留举棒动作的棒头；疲劳原生双向图为相同240视口、3像素/世界单位。原有多格脚底基线保留，未套用矮小哥布林高度。
