# 射击军

## 1. 基本信息与一句话描述

`Northern_Streltsy`，北境之民三本普通单位：以火枪压制远敌，贴身换用手斧。

## 2. 单位定位

远程物理火力；火枪发射后需要完成一个己方回合装填，近战仍可使用手斧。

## 3. 外观与武装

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
| 移动 | Northern_Streltsy_Movement | Moving，双帧各0.6秒 |
| 火枪 | Northern_Streltsy_PrimaryAttack_Release | NotMoving，单发射姿态 |
| 手斧 | Northern_Streltsy_MeleeAttack_A、B | NotMoving，两种单帧候选 |
| 受击 | Northern_Streltsy_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

待机双帧保持武器与脚底配准。移动交替承重腿，不叠加程序呼吸缩放。火枪提交发射姿态并播放`Crown_PistolShot_Single`，命中按既有射击事件提交；手斧使用各自挥击姿态与正式动作/虚影参数。受击按真实轻重选择，致死使用重受击渐隐；动作结束回待机。

## 9. 配置与资源索引

单位、攻击、模型分别见`CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`。普通阵营名单与北境AI普通招募包含本单位。主体帧在`Crown/Art/Units/FlatFrames/Northern_Streltsy/`，独立头像`Crown_NOR_STR_Portrait`、全身预览`Crown_NOR_STR_Preview`；双语身份键`CROWN_NOR_STR_NAME/DESC`。
