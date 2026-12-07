# 边防军

## 1. 基本信息与一句话描述

配置ID：`Northern_BorderGuard`，北境之民二本普通单位。兼顾远射与反制骑兵或飞行目标的本族步兵。

## 2. 单位定位

兼顾远射与反制骑兵或飞行目标的本族步兵。

## 3. 外观与武装

边防军与猎人共用同一套冬装画稿。毛帽、灰蓝菱格棉衣、三枚黄铜衣扣、奶油色毛边、肩带、箭袋和窄筒靴采用相同体型与色板。常规动作在离线阶段合成独立背弓，手持直矛和握持的手在整帧里共同绘制。前刺沿待机造型重绘，后手推进，前手承托，双手握点和矛杆共用一条直轴。射击与猎人共用抬弓底图，独立长矛挂在箭袋背侧，尾端高于靴底。全身预览源于普通待机 A，独立头像仍沿用当前配置。

## 4. 攻击与特殊行为

Northern_Hunter_Bow沿Primary向斜上抛射，箭矢沿高弧轨迹抵达目标，对飞行目标额外造成 4 点伤害；Northern_BorderGuard_Spear沿Melee近战，单个 Cavalry,Flying 或组只计一次克制。

## 5. 天生技能

无。

## 6. 可获得技能

军营科技「操练」授予主动技能强力一击（`northern-power-strike`）。消耗 SP 和攻击行动，按攻击列表中第一项近战普攻对相邻敌军造成强化伤害。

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

俯身低头，双手扶接地直长矛喘息，背弓、箭袋和腰袋保留。两张完整姿态以头肩与胸部的小幅变化表达呼吸，每帧0.8秒；逐张对照普通待机A核对衣甲、身体比例、配色和武装，正式帧偏移匹配普通待机的靴底与支撑中心，不按各帧包围框缩放。行动/受击结束按当前疲劳状态恢复待机；所属阵营回合开始清除疲劳并恢复普通待机。[疲劳双向图](../../../media/art/northern-shared-uniform-20261207/Northern_BorderGuard-native-poses.png)和[全姿态镜像/染色对照](../../../media/art/northern-shared-uniform-20261207/Northern_BorderGuard-native-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，非游戏截图。

待机在同一角色双姿态间小幅交替。移动为前后腿交替的完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战前刺以肩、胯和前腿共同前压，双手与贯通的矛杆一体绘制，浅蓝白风痕沿矛尖方向。在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影；远程抬弓向斜上方开弓，沿CrownProjectileStyle及Projectile_FX_Arrow_02的高弧箭矢配置，从正式配准的箭尖释放点飞行，抵达后命中，无近战剑风。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

强力一击先在施放者身上播放蓄力金光，随后复用长矛近战攻击帧，目标在接触时出现红白冲击光线。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_BorderGuard_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_BorderGuard_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_BDG_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BorderGuard/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_BorderGuard/`。独立头像`Crown_NOR_BDG_Portrait`位于Units/Portraits，全身预览`Crown_IdlePreview_Northern_BorderGuard`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。

[当前双向与染色姿态对照](../../../media/art/northern-shared-uniform-20261207/Northern_BorderGuard-native-poses.png)覆盖十一张姿态，含红蓝染色和左右镜像，来自正式 Controller 的同镜头 Edit Mode 采样。[原稿与重绘提示索引](../../../../ArtSources/Animations/FrameBakeSources/northern-shared-uniform-20261207/generation-index.json)。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_BorderGuard/Northern_BorderGuard_Fatigue.asset)。完整源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_BorderGuard/Fatigue/，运行帧位于对应Resources镜像目录。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/northern-shared-uniform-20261207/generation-index.json)。

[描边修正前后同尺度对照](../../../media/art/northern-outlines-2026-11-08/Northern_BorderGuard-outline-before-after.png)：上排修正前、下排正式运行图，均为180视口、每世界单位3像素，含A/B双帧与左右朝向。

