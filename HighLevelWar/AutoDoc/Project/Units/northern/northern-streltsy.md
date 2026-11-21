# 射击军

## 1. 基本信息与一句话描述

`Northern_Streltsy`，北境之民三本普通单位：以火枪压制远敌，贴身换用手斧。

## 2. 单位定位

远程物理火力；火枪发射后需要装填，完成装填前仍可使用手斧近战。

## 3. 外观与武装

全部姿态以帝国剑士与威尔为画风参照：清晰黑色外轮廓及衣甲、手部、武器结构描边、适度渐层的体积明暗，布料褶皱、成束毛皮、皮革和钢铁具有明确材质，细节密度保持中等。普通待机、疲劳、移动、攻击和受击沿同一体型与色板；独立头像沿原配置，全身Preview从新普通待机原图生成。受击通过表情及身体倾斜表达，无惊叹号、星星或漫画符号。

厚重北境衣袍、皮毛帽、胡须、火枪与手斧；完整姿态保持枪杆、握点与肩部透视，服装可染阵营色。

## 4. 攻击与特殊行为

`Northern_Streltsy_Musket`为远程火枪，`Northern_Streltsy_Axe`为贴身手斧。火枪与斧击分别选择独立动作组，不把火枪装填限制应用到手斧。

## 5. 天生技能

无独立技能；火枪装填属于攻击定义。

## 6. 可获得技能

无单位专属后续技能配置。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_Streltsy/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_Streltsy_Idle | NotMoving，双姿态2～3秒交替 |
| 疲劳待机 | Northern_Streltsy_Fatigue | NotMoving，独立双帧各0.8秒；疲劳时切入 |
| 移动 | Northern_Streltsy_Movement | Moving，双帧各0.6秒 |
| 火枪 | Northern_Streltsy_PrimaryAttack_Release | NotMoving，单发射姿态 |
| 手斧 | Northern_Streltsy_MeleeAttack_A（内含两张候选） | NotMoving，两种单帧候选 |
| 受击 | Northern_Streltsy_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

俯身扶腿喘息，另一手握住近竖直长枪的前托，枪托接地，腰斧保留。两张完整姿态以头肩与胸部的小幅变化表达呼吸，每帧0.8秒；逐张对照普通待机A核对衣甲、身体比例、配色和武装，正式帧偏移匹配普通待机的靴底与支撑中心，不按各帧包围框缩放。行动/受击结束按当前疲劳状态恢复待机；所属阵营回合开始清除疲劳并恢复普通待机。[疲劳双向图](../../../media/art/fatigue/northern-streltsy-fatigue-native-frames.png)和[全姿态镜像/染色对照](../../../media/art/fatigue/northern-streltsy-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，非游戏截图。

待机双帧保持武器与脚底配准。移动交替承重腿，不叠加程序呼吸缩放。火枪提交发射姿态并播放`Crown_PistolShot_Single`，命中按既有射击事件提交；手斧使用各自挥击姿态与正式动作/虚影参数。受击按真实轻重选择，致死使用重受击渐隐；动作结束回待机。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_Streltsy_Transparent`，采用当前待机参照的蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位、攻击、模型分别见`CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`。普通阵营名单与北境AI普通招募包含本单位。主体帧在`Crown/Art/Units/FlatFrames/Northern_Streltsy/`，独立头像`Crown_NOR_STR_Portrait`、全身预览`Crown_NOR_STR_Preview`；双语身份键`CROWN_NOR_STR_NAME/DESC`。

[当前双向与染色姿态对照](../../../media/art/northern-outlines-2026-11-08/Northern_Streltsy-native-poses.png)：正式生产Controller的固定镜头Edit Mode采样，非游戏截图。完整新画稿与提示词归档在`ArtSources/Animations/FrameBakeSources/northern-outlines-2026-11-08/final-prompts.json`，实际动画参数以正式资产为准。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_Streltsy/Northern_Streltsy_Fatigue.asset)。完整源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_Streltsy/Fatigue/，运行帧位于对应Resources镜像目录。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/northern-outlines-2026-11-08/final-prompts.json)。

[描边修正前后同尺度对照](../../../media/art/northern-outlines-2026-11-08/Northern_Streltsy-outline-before-after.png)：上排修正前、下排正式运行图，均为180视口、每世界单位3像素，含A/B双帧与左右朝向。
