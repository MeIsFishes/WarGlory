# 哥布林大祭司

## 1. 基本信息与一句话描述

ID：`Goblin_GoblinHighPriest`；阵营：哥布林；三本普通兵种。持羽冠与水晶杖的高阶哥布林施法者，举杖引落雷打击单个敌人。

## 2. 单位定位

保持安全距离提供魔法伤害，并用延迟范围效果争夺站位；SP在己方回合开始恢复至上限。

## 3. 外观与武装

草绿皮肤、赤脚、羽冠与红白羽饰；米白/红袍固定三角纹样和金扣。双手斜握一根笔直长杖，杖尾、握点和晶石杖头共线；站姿区别于萨满的佝偻抵地姿态。 成年矮小哥布林的头部相对躯干略大，尖耳向上；全套采用明显深色描边与简洁绘画明暗块，保留职业衣甲和装备识别。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

普通待机双帧按身体尺寸与足底重新配准，第二帧补偿源图主体偏小，保留羽冠、法杖及自然呼吸差异；已从完整原图重导入并重建预览。[同尺度双向待机对照](../../../media/art/unit-registration-2026-11-09/idle-registration.png)第一行对应本单位。

相邻时双手持杖敲击，造成物理伤害。隔一格时，普通攻击「落雷」对单个敌人造成魔法伤害。大祭司单手举杖，电弧从目标上空垂直劈到目标中心。命中时呈现闪电轻击，并播放落雷音效。

## 5. 天生技能

天生主动“混沌”（goblin-chaos-orb）：选择可见地图格创建延迟区域或向同玩家其他大祭司的球注入能量，消耗SP并占用主行动。球在所属回合到期按当前站位对敌造成魔法伤害、为同玩家单位治疗；注入增强效果与阶段范围但不延期，创建者本人不能注入。选择合法格后直接施放，技能实际使用Chaos动作；球体按能量等级呈现由小而稳定到大而紊乱的不同逐帧循环特效，祭司施法动作、一束从球体正上方插入的紫色细线与注入音效同时开始；细线接触球顶后压出轻微凹陷，紫色尾迹绕球面两圈，球体随能量覆盖长大，铺满后完成换级。祭司施法时周身出现放大的同姿态虚影，向外扩散后淡出。到期爆裂注册为回合事件，等待回合横幅结束；每颗球依次将镜头移入，再播放压缩回弹和水球破裂声。液流汇入滴头后离开球面，每个受影响格的格心落一滴并溅出晕圈。首滴触地时同步显示伤害与治疗，本球和反馈结束后才轮到下一颗。普通攻击使用独立的单目标落雷。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_GoblinHighPriest_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_GoblinHighPriest_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_GoblinHighPriest_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳 | Goblin_GoblinHighPriest_Fatigue | CrownAnimationNotMoving；疲劳双帧各0.8秒 |
| 双待机 | `Goblin_GoblinHighPriest_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_GoblinHighPriest_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |
| 技能姿态 | `Goblin_GoblinHighPriest_Cast_Chaos` | `CrownAnimationNotMoving`；由对应技能表现入口选取姿态 |

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

贴身普攻使用 `Goblin_GoblinHighPriest_MeleeAttack`，从两张完整的持杖击打姿态中选取一张。

俯身低头喘息，双手倚接地水晶木杖，保留羽冠、长袍、垂带与饰件；双帧胸肩自然起伏，每帧0.8秒。 每张均以本外观普通待机A核对衣装、体型、皮色、武装及深色轮廓；正式帧保留普通A倍率，以原脚底和支撑中心配准，俯身屈膝保留自然高度变化。所属阵营回合开始清除疲劳并恢复普通待机；行动、受击或施法结束按当前状态恢复。

[疲劳双向对照](../../../media/art/fatigue/goblin-high-priest-fatigue-native-frames.png)及[普通、疲劳与全动作红蓝镜像](../../../media/art/fatigue/goblin-high-priest-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普攻在原地单手高举水晶杖，空手垂于身侧。落雷与目标轻电击反馈沿共用投射物时钟播放。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。 [举杖施法原帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-HPR/Crown_GOB_HPR_PrimaryAttack_01.png)

混沌球五级 Loop 动画通过 CompanionTaskKey 播放持续咕噜声，InteractionTaskKey 在每次注入时播放一次液体涌动声；炸裂创建独立 Burst 表现实例播放湿润爆裂声，原球循环声随原实例回收停止。声音句柄归表现实例，升级和刷新不重复启动。

五级 Loop 的 InteractionAnimationKey 均引用 `Crown_ChaosOrb_Injection`，注入序列使用十二张独立重绘的紫色细线帧（Crown_ChaosInjection_01至12，完整源帧与运行帧分别位于ArtSources/Animations/Originals/Crown/Art/Effects/ChaosInjection/和Assets/Resources/Crown/Art/Effects/ChaosInjection/），正式帧偏移表现由球体上方插入并收束消散；注入时长对齐同名音效，资源准备完成后同起。球面融合使用棋盘 Shader 形变。接触后球顶凹陷，紫色流光绕行两圈，纹理和尺寸沿覆盖前缘过渡到已捕获的新等级。祭司 Chaos 施法复用完整主体的一圈明显放大虚影，沿正式表现 Task 扩散淡出。[上方注入](../../../media/art/chaos-orb-unity/injection.png)与[施法虚影](../../../media/art/chaos-injection-2026-11-09/chaos-cast-echo.png)均为固定镜头的 Edit Mode 生产 Controller 逐帧对照。

棋盘爆裂复用当前等级球面。球缩至 30% 后回弹，抽出的液流收进独立滴头，雨滴沿连续曲线落到有效格心。爆裂本段 3.5 秒。[五级爆裂逐时采样](../../../media/art/chaos-orb-unity/burst.png)来自 Edit Mode 的棋盘表现入口。旧十二帧原画保留在 Crown/Art/Effects/ChaosBurst12/。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引


征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_GoblinHighPriest_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_GoblinHighPriest_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`中的`Goblin_GoblinHighPriest`；攻击：同目录`CrownAttackCsvData.csv`中的`Goblin_GoblinHighPriest_PrimaryAttack`；默认模型：`CrownUnitModelCsvData.csv`中的`Goblin_GoblinHighPriest`，Priority=0，VisualId=`Goblin_GoblinHighPriest`。阵营名册为`CrownFactionCsvData.csv`的Goblin行。名称与说明在`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`和`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinHighPriest_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_GoblinHighPriest`，预览键`Crown_GOB_HPR_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-HPR/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-HPR/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinHighPriest/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinHighPriest/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_GoblinHighPriest](../../../media/art/unit-four-frame-movement/goblin-goblinhighpriest.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Goblin_GoblinHighPriest_Fatigue.asset)。完整原图与运行图沿本外观FlatFrames/Fatigue子目录在Originals/Resources镜像保存，当前作者参数保存在正式资产。[成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-infantry-casters-prompts.json)。
