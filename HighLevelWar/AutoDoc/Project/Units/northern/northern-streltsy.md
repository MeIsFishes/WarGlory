# 射击军

## 1. 基本信息与一句话描述

`Northern_Streltsy`，北境之民三本普通单位：以火枪压制远敌，贴身换用长柄月刃斧。

## 2. 单位定位

远程物理火力；火枪发射后需要装填，完成装填前仍可使用长柄斧近战。

## 3. 外观与武装

射击军的全套姿态沿用猎人和边防军的头身比例与手绘材质。蓝灰菱格冬衣配奶油色毛边、垂尖毛帽、棕色手套和窄筒靴，弹药木筒挂在胸前斜带下方。待机与移动均双手持同款长柄月刃斧，斧杆从左下伸向右上，刃口位于右下侧。两手握距沿用待机配准。刃腹宽阔，上尖和游离的下尖清晰可辨。直管火绳枪在非射击姿态斜背，由人物遮挡中段。武器另有独立透明底原画，斧和角色的持握共同画在主帧内，背枪独立合成。全套以正式射击帧的布料、毛领与皮木色调为准，经透明边缘去色晕校对。

## 4. 攻击与特殊行为

`Northern_Streltsy_Musket`为远程火枪，`Northern_Streltsy_Axe`为近战双手斧，外形为长柄月刃斧。火枪与斧击分别选择独立动作组，不把火枪装填限制应用到长斧。

## 5. 天生技能

无独立技能；火枪装填属于攻击定义。

## 6. 可获得技能

军营科技「操练」授予主动技能强力一击（`northern-power-strike`）。消耗 SP 和攻击行动，按攻击列表中第一项近战普攻对相邻敌军造成强化伤害。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_Streltsy/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_Streltsy_Idle | NotMoving，双姿态2～3秒交替 |
| 疲劳待机 | Northern_Streltsy_Fatigue | NotMoving，独立双帧各0.8秒；疲劳时切入 |
| 移动 | Northern_Streltsy_Movement | Moving，四帧各0.3秒 |
| 火枪 | Northern_Streltsy_PrimaryAttack_Release | NotMoving，单发射姿态 |
| 双手斧 | Northern_Streltsy_MeleeAttack_A（内含两张候选） | NotMoving，两种单帧候选 |
| 受击 | Northern_Streltsy_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

疲劳时前俯，长柄斧竖立接地作为支撑，刃口朝角色前方。右向原画中，刃口位于竖杆右侧，两张共用定稿独立斧的宽月刃轮廓，火枪留在背后。两张疲劳姿态以头肩和扶斧手势的细微变化表达呼吸。移动四帧交替表现落脚和过步，双手沿用待机斜持角度和握距。轻受击小幅后撤，重受击屈膝后仰。两帧的宽月刃都朝右下，致死沿重受击渐隐。

横劈时前腿承重，前手从下方托握斧柄中段并向前送，后手从上方握住斧柄后段。斧头伸过前手，宽月刃位于横杆下侧，靠柄一尖上翘，内弧平顺收至铁箍。风痕从斧头上方起笔，沿细尾向右下逐渐变亮、加宽，接在前端刃尖。另一候选为斜向下劈，风痕沿下劈方向收束到刃尖，粗细与横劈接近。两帧的火枪均斜背。射击时斧柄竖杵在前，火枪架在斧头顶部，双手持枪，发射帧播放专用音效 `Crown_Streltsy_MusketShot`。枪口使用与手枪骑兵相同的 Shader，先闪出橙白火光，余烟随后向前上方扩散并淡出。

[全姿态镜像与阵营染色对照](../../../media/art/unit-redraw-20261211/northern-streltsy-native.png)采用正式 Controller 同尺度 Edit Mode 采样。[横劈正式原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_Streltsy/Crown_Northern_Streltsy_MeleeAttack_01.png)。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

强力一击先在施放者身上播放蓄力金光，随后复用长柄月刃斧近战攻击帧，目标在接触时出现红白冲击光线。

[十张重绘原稿及提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Northern_Streltsy/generation-index.json)

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_Streltsy_Transparent`，采用既有蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位、攻击、模型分别见`CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`。普通阵营名单与北境AI普通招募包含本单位。主体帧在`Crown/Art/Units/FlatFrames/Northern_Streltsy/`，独立头像`Crown_NOR_STR_Portrait`、全身预览`Crown_IdlePreview_Northern_Streltsy`；双语身份键`CROWN_NOR_STR_NAME/DESC`，近战攻击名称键为`CROWN_NOR_ATTACK_STRELTSY_AXE`。

[当前双向与染色姿态对照](../../../media/art/unit-redraw-20261211/northern-streltsy-native.png)来自正式 Controller 的固定镜头 Edit Mode 采样。[射击色板浅底与深底对照](../../../media/art/northern-streltsy-shot-palette-20261208/Northern_Streltsy-shot-palette.png)。[完整原画、独立武器与生成索引](../../../../ArtSources/Animations/FrameBakeSources/northern-streltsy-bardiche-alignment-20261207/generation-index.json)。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_Streltsy/Northern_Streltsy_Fatigue.asset)。完整源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_Streltsy/Fatigue/，运行帧位于对应Resources镜像目录。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/northern-streltsy-bardiche-alignment-20261207/generation-index.json)。

[描边修正前后同尺度对照](../../../media/art/northern-outlines-2026-11-08/Northern_Streltsy-outline-before-after.png)：上排修正前、下排正式运行图，均为180视口、每世界单位3像素，含A/B双帧与左右朝向。
