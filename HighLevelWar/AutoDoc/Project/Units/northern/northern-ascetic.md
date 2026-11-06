# 苦修士

## 1. 基本信息与一句话描述

ID：`Northern_Ascetic`，北境之民一本步兵。衣衫褴褛的苦修者双手持杖，以积蓄的狂信支撑下一轮搏斗。

## 2. 单位定位

低防护近战，伤害波动较大；通过积累SP开启连续两个己方回合的攻击优势。

## 3. 外观与武装

灰褐破旧兜帽长袍、金色十字、蓝色腰绳，赤足，双手持同一根完整木杖。VisualId和默认模型均为`Northern_Ascetic`；仅对应蓝布参与玩家染色。

## 4. 攻击与特殊行为

`Northern_Ascetic_Staff`请求Primary，1格单次物理攻击；横向前扫与斜向下击为两张独立候选，身体前倾与双手发力不同。狂信为独立技能动作，效果见天生技能。

## 5. 天生技能

`northern-fanaticism`（狂信）：正常出生0SP，后续己方回合恢复5，最多20；施放消耗20，本次和下次己方回合非治疗攻击获得1优势，不占普通攻击，持续期间不可重复施放。右上角显示剩余己方回合，下方显示费用；下一己方回合结束移除。

## 6. 可获得技能

无已配置的授予途径。

## 7. 动画清单

动画ID前缀`Northern_Ascetic_`，目录为`Assets/Resources/Crown/Data/Animations/Northern_Ascetic/`。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机随机2～3秒 |
| Movement | CrownAnimationMoving；双帧各0.6秒 |
| PrimaryAttack_A、PrimaryAttack_B | CrownAnimationNotMoving；两张普通攻击候选 |
| Fanaticism | CrownAnimationNotMoving；独立抬杖技能姿态 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

待机双手扶杖，衣袍、足底与身体比例稳定。移动以两张完整人物图交换近远腿支撑，低脚步，不拼接腿部。普通攻击沿既有近战接触、虚影与音效演出；两张单候选各保留1.2秒表现配置。狂信抬杖，使用自身Echo，不位移身体；施放结束仍能普通攻击。轻重受击与死亡分别沿通用受力和重受击渐隐。

## 9. 配置与资源索引

单位、攻击、模型表位于`Assets/Resources/Crown/Data/`；名称/描述键`CROWN_UNIT_NOR_ASC_NAME/DESC`。技能表`CrownSkillCsvData.csv`与`CrownSkillTimedAttributes`正式Task负责效果。主体`Crown_NOR_ASC_Preview`，独立头像`Crown_NOR_ASC_Portrait`。九张完整人物图位于`Crown/Art/Units/FlatFrames/Northern_Ascetic/`，完整原图镜像位于`ArtSources/Animations/Originals/`；普通攻击两帧为完整补绘版，旧坏切片仅保留在Sheets来源归档。
