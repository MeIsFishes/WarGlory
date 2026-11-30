# 边防军

## 1. 基本信息与一句话描述

配置ID：`Northern_BorderGuard`，北境之民二本普通单位。兼顾远射与反制骑兵或飞行目标的本族步兵。

## 2. 单位定位

兼顾远射与反制骑兵或飞行目标的本族步兵。

## 3. 外观与武装

全部姿态以帝国剑士与威尔为画风参照：清晰黑色外轮廓及衣甲、手部、武器结构描边、适度渐层的体积明暗，布料褶皱、成束毛皮、皮革和钢铁具有明确材质，细节密度保持中等。普通待机、疲劳、移动、攻击和受击沿同一体型与色板；独立头像沿原配置，全身Preview从新普通待机原图生成。受击通过表情及身体倾斜表达，无惊叹号、星星或漫画符号。

毛帽、蓝灰色厚棉衣、毛皮衣缘和约等身长矛；常态弓斜背贴背，箭袋背负，棕色靴与手套。前刺保留后手之后的完整矛杆。射击时双手使用稍加长的反曲弓，箭袋由肩带固定，长矛斜背在人物及箭袋后方，矛头、杆身与尾鐏沿同一轴线，尾端高于靴底。

## 4. 攻击与特殊行为

Northern_Hunter_Bow沿Primary向斜上抛射，箭矢沿高弧轨迹抵达目标，对飞行目标额外造成 4 点伤害；Northern_BorderGuard_Spear沿Melee近战，单个 Cavalry,Flying 或组只计一次克制。

## 5. 天生技能

无。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_BorderGuard/`；完整人物帧含新增疲劳共11张。

| 动画ID（统一前缀`Northern_BorderGuard_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.8秒 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release；MeleeAttack_A（内含两张候选） | 普通攻击CrownAnimationNotMoving；近战两候选、远程单发射姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

俯身低头，双手扶接地直长矛喘息，背弓、箭袋和腰袋保留。两张完整姿态以头肩与胸部的小幅变化表达呼吸，每帧0.8秒；逐张对照普通待机A核对衣甲、身体比例、配色和武装，正式帧偏移匹配普通待机的靴底与支撑中心，不按各帧包围框缩放。行动/受击结束按当前疲劳状态恢复待机；所属阵营回合开始清除疲劳并恢复普通待机。[疲劳双向图](../../../media/art/fatigue/northern-border-guard-fatigue-native-frames.png)和[全姿态镜像/染色对照](../../../media/art/border-guard-weapons-20261112/Northern_BorderGuard-native-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，非游戏截图。

待机在同一角色双姿态间小幅交替。移动为前后腿交替的完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影；远程抬弓向斜上方开弓，沿CrownProjectileStyle及Projectile_FX_Arrow_02的高弧箭矢配置，从正式配准的箭尖释放点飞行，抵达后命中，无近战剑风。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_BorderGuard_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_BorderGuard_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_BDG_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BorderGuard/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_BorderGuard/`。独立头像`Crown_NOR_BDG_Portrait`位于Units/Portraits，全身预览`Crown_NOR_BDG_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。

[当前双向与染色姿态对照](../../../media/art/border-guard-weapons-20261112/Northern_BorderGuard-native-poses.png)与[待机、前刺、射击同尺度对照](../../../media/art/border-guard-weapons-20261112/idle-melee-archery-native.png)：正式生产Controller的固定镜头Edit Mode采样，非游戏截图。射击整帧重绘后，独立矛图层统一杆轴并整体右移，人物与箭袋作为前景遮挡；完整图层、合成位置和本次提示词归档在`ArtSources/Animations/FrameBakeSources/border-guard-weapons-20261112/`。其余姿态制作来源仍见`northern-outlines-2026-11-08/final-prompts.json`，实际动画参数以正式资产为准。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_BorderGuard/Northern_BorderGuard_Fatigue.asset)。完整源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_BorderGuard/Fatigue/，运行帧位于对应Resources镜像目录。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/northern-outlines-2026-11-08/final-prompts.json)。

[描边修正前后同尺度对照](../../../media/art/northern-outlines-2026-11-08/Northern_BorderGuard-outline-before-after.png)：上排修正前、下排正式运行图，均为180视口、每世界单位3像素，含A/B双帧与左右朝向。

