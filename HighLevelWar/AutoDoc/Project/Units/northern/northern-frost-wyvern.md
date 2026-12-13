# 冰霜双足飞龙

## 1. 基本信息与一句话描述

配置ID：`Northern_FrostWyvern`，北境之民二本普通单位。小型空中魔法火力单位。

## 2. 单位定位

占地 2×1 的空中魔法火力单位。招募消耗 240 食物，拥有 35 点生命和 1 点护甲。飞行途中可以越过其他单位，落点的两格都必须空着。

## 3. 外观与武装

冰霜双足飞龙水平悬空，双翼即前肢，仅有两只后足。长颈与冰晶头冠覆有银白叠鳞，翼膜呈蓝灰色。靠近肩部的颈根以金扣系住一条向后飘的金边长布，布上的白色八芒星与北境旗帜一致。只有布底随玩家换色。

普通、疲劳、移动、攻击及受击共用 103.68 地图单位的显示尺度。以待机 A 的爪底配准至占地中心下方约 16.07 地图单位，保留飞行悬空，翼尖随姿态展开。

## 4. 攻击与特殊行为

`Northern_FrostWyvern_Breath` 发射独立冰息弹体，对 1～2 格内的单个敌军造成 8～14 点魔法伤害，忽略护甲。飞行标签提供飞行通行能力。

## 5. 天生技能

无。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

动画位于 `Assets/Resources/Crown/Data/Animations/Northern_FrostWyvern/`，全身帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Northern_FrostWyvern/`。六段动画共使用七张独立全身帧，移动复用两张普通待机图。

| 动画ID（统一前缀`Northern_FrostWyvern_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；独立重绘Idle_A上拍、Idle_B下拍，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.4 秒 |
| Movement | CrownAnimationMoving；复用普通待机的上下翼全身帧，各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release | CrownAnimationNotMoving；单一冰息释放姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

[各动作红蓝双向对照](../../../media/art/northern-dye/frost-wyvern-poses.png)按同一镜头在编辑模式采样，依次为疲劳、待机、移动、冰息、重受击和轻受击。

## 8. 动画剧本

移动时，每轮翼姿循环播放一次短促的拍翼声。

疲劳时保持水平悬空，低头张口喘息；双翼A下拍、B上拍，每帧0.4秒，后足保持悬空。保留冰蓝鳞甲、冰晶冠与深蓝浅蓝分区翼膜；正式帧按躯干及骨盆位置匹配普通待机，不把翼尖或悬空爪尖落地。 所属阵营回合开始清除疲劳并恢复普通待机；行动或受击结束按当前状态恢复，移动及攻击使用各自原动作。

[疲劳双向对照](../../../media/art/northern-dye/frost-wyvern-fatigue.png)与[北境换色对照](../../../media/art/northern-dye/northern-dye-final.png)均为编辑模式预览。


普通待机使用图像生成整张重绘的独立Idle_A/B，双翼A上拍、B下拍，保持头部、躯干与骨盆悬空配准；按其他阵营普通待机的随机停留节奏交替。两帧均为完整人物画稿，不拼接身体与翅膀。移动复用普通待机图 Idle_A/B，沿公共移动时钟运行，不配置脚步事件，结束或中断释放旧序列。冰息攻击在相邻和隔格距离都沿正式喷口发射弧形 Shader 冰弹，命中时扩散成冰雾并播放冰霜轻受击和音效。单位自身按受击轻重条件切换动作，沿 `CrownAnimationHitPresentation` 配置位移和虚影，致死复用重受击渐隐。

[普通双待机与镜像](../../../media/art/northern-dye/frost-wyvern-idle.png)由正式控制器在编辑模式以固定镜头采样。全身预览使用上拍待机图。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次双足飞龙叫声，资源键为`Crown_Death_Wyvern`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_FrostWyvern_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_FrostWyvern_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_FWY_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_FrostWyvern/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_FrostWyvern/`。独立头像`Crown_NOR_FWY_Portrait`位于Units/Portraits，全身预览`Crown_IdlePreview_Northern_FrostWyvern`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。
疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_FrostWyvern/Northern_FrostWyvern_Fatigue.asset)。完整源图与运行帧沿Originals/Resources的本外观Fatigue子目录镜像保存。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-flyers-cavalry-prompts.json)，实际动画参数以正式资产为准。
