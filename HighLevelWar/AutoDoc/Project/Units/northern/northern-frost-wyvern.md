# 冰霜双足飞龙

## 1. 基本信息与一句话描述

配置ID：`Northern_FrostWyvern`，北境之民二本普通单位。小型空中魔法火力单位。

## 2. 单位定位

小型空中魔法火力单位。

## 3. 外观与武装

水平悬空的冰蓝双翼龙，双翼即前肢、仅两只后足，长颈与冰晶头冠；深蓝翼膜带独立染色。

地图主体沿统一布局放大，保持原悬空锚点，翼尖允许适度超过逻辑占地；普通、疲劳、移动、攻击及受击共用该布局。当前全姿态双向对照见[统一尺度预览](../../../media/art/unit-registration-2026-11-09/Northern_FrostWyvern-native-poses.png)。

## 4. 攻击与特殊行为

Northern_FrostWyvern_Breath沿Primary发射冰息，使用独立Crown_NOR_FrostProjectile弹体和单次魔法伤害。Movement字段为Foot，Flying标签提供现有飞行通行能力，非大型1×1。

## 5. 天生技能

无。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_FrostWyvern/`；完整人物帧共9张。

| 动画ID（统一前缀`Northern_FrostWyvern_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；独立重绘Idle_A上拍、Idle_B下拍，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.4 秒 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release | CrownAnimationNotMoving；单一冰息释放姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

疲劳时保持水平悬空，低头张口喘息；双翼A下拍、B上拍，每帧0.4秒，后足保持悬空。保留冰蓝鳞甲、冰晶冠与深蓝浅蓝分区翼膜；正式帧按躯干及骨盆位置匹配普通待机，不把翼尖或悬空爪尖落地。 所属阵营回合开始清除疲劳并恢复普通待机；行动或受击结束按当前状态恢复，移动及攻击使用各自原动作。

[疲劳双向对照](../../../media/art/fatigue/northern-frost-wyvern-fatigue-native-frames.png)及[全部动作、双向与红蓝染色](../../../media/art/fatigue/northern-frost-wyvern-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


普通待机使用图像生成整张重绘的独立Idle_A/B，双翼A上拍、B下拍，保持头部、躯干与骨盆悬空配准；按其他阵营普通待机的随机停留节奏交替。两帧均为完整人物画稿，不拼接身体与翅膀。移动仍使用原Move_A/B，沿公共移动时钟运行，不配置脚步事件，结束或中断释放旧序列。冰息攻击沿CrownProjectileStyle的正式释放点、弹体和速度抵达后命中，无近战剑风。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

[当前重绘普通双待机与镜像](../../../media/art/northern-flying-idle-redraw-20261110/Northern_FrostWyvern_Idle-native-frames.png)为固定镜头、统一尺度的Edit Mode生产Controller采样；全身预览已按上拍待机重建。[四张重绘提示词与生成记录](../../../../ArtSources/Animations/FrameBakeSources/northern-flying-idle-redraw-20261110/generation.json)。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次双足飞龙叫声，资源键为`Crown_Death_Wyvern`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_FrostWyvern_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_FrostWyvern_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_FWY_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_FrostWyvern/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_FrostWyvern/`。独立头像`Crown_NOR_FWY_Portrait`位于Units/Portraits，全身预览`Crown_NOR_FWY_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。
疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_FrostWyvern/Northern_FrostWyvern_Fatigue.asset)。完整源图与运行帧沿Originals/Resources的本外观Fatigue子目录镜像保存。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-flyers-cavalry-prompts.json)，实际动画参数以正式资产为准。
