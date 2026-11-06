# 北极熊

## 1. 基本信息与一句话描述

`Northern_PolarBear`，北境之民二本神话单位：以撕咬和利爪冲击阵线的大型白熊。

## 2. 单位定位

永久人口的2×2近战猛兽，由有效二本及以上首都仪式取得，与其他北境神话共用唯一名额。

## 3. 外观与武装

紧凑厚重四足、白色皮毛、圆耳黑鼻及深蓝围巾。围巾参与阵营染色，毛皮和阴影保持自然白灰，不配骑手、盔甲或武器。

## 4. 攻击与特殊行为

`Northern_PolarBear_Claws`为单次普通物理攻击，咬击和横爪是两个候选姿态，不额外结算两次攻击。无召唤寿命、无盟友维护费，使用正常人口与出生行动规则。

## 5. 天生技能

无独立主动或被动技能。

## 6. 可获得技能

无单位专属后续技能配置。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_PolarBear/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_PolarBear_Idle | NotMoving，双帧2～3秒 |
| 移动 | Northern_PolarBear_Movement | Moving，真实反相换脚双帧各0.6秒 |
| 咬/爪 | Northern_PolarBear_PrimaryAttack_A、B | NotMoving，两个单帧候选 |
| 受击 | Northern_PolarBear_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

待机略微调整颈部，移动交替近远前后腿承重，低脚不跳跃。A前探张嘴咬击，B近侧前掌向前横扫，风痕只随爪路；两者都是完整本体。轻受击缩颈偏肩，重受击明显屈肢后仰但不改体型，致死直接重受击渐隐。所有姿态按同一布局与脚底基线显示。

## 9. 配置与资源索引

单位/攻击/模型及`northern-polar-bear`仪式见同名CSV。主体八帧`Crown/Art/Units/FlatFrames/Northern_PolarBear/`，头像`Crown_NOR_PBR_Portrait`，预览`Crown_NOR_PBR_Preview`，双语`CROWN_NOR_PBR_NAME/DESC`。北境AI具有本单位战术，普通招募名单不包含本单位。
