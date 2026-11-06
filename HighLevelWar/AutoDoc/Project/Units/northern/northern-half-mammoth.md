# 半猛犸

## 1. 基本信息与一句话描述

`Northern_HalfMammoth`，北境之民三本神话单位：以巨型身躯和长矛稳住阵线。

## 2. 单位定位

永久人口的2×2巨型近战单位，通过首都仪式取得，使用三种神话共用的唯一名额。

## 3. 外观与武装

短吻、额前向上弯曲的巨角、厚重白毛与长矛，四足承重兽躯及覆毛双臂，无象鼻；灰色皮肤、巨角和金属保持中性色，腰布及绑带参与染色。

## 4. 攻击与特殊行为

`Northern_HalfMammoth_Spear`为长矛近战攻击，使用完整占地距离与通用物理结算；仪式出生满生命/SP并沿普通招募当回合行动规则。

## 5. 天生技能

天生主动技能：巨角抛物（northern-horn-toss）。消耗20SP并占攻击行动，从一侧两格抓取区选一名友/敌单位，将完整占地沿半猛犸相应中轴线镜像到对侧，保持朝向；可抛飞行及多格。落地一次12～20物理伤害，非法完整落点不消费。普通长矛不附加到技能。

## 6. 可获得技能

无已配置的后续技能来源。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_HalfMammoth/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_HalfMammoth_Idle | NotMoving，双帧2～3秒交替 |
| 移动 | Northern_HalfMammoth_Movement | Moving，双帧各0.6秒 |
| 长矛 | Northern_HalfMammoth_PrimaryAttack_A、B | NotMoving，两个单帧候选 |
| 巨角抛物 | Northern_HalfMammoth_HornToss | 单次抬角姿态，目标沿独立位移事件飞行 |
| 受击 | Northern_HalfMammoth_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

待机及移动保持头部、额角和长矛尺度；长矛候选分别前刺与不同角度发力，握点与直杆完整。程序动作与虚影由正式参数驱动；受击使用独立轻重姿态，致死复用重受击渐隐。本体布局统一，多格脚底按占地下缘配准。

## 9. 配置与资源索引

单位/攻击/模型见同名CSV，仪式`northern-half-mammoth`见`CrownMythicRitualCsvData.csv`；不属于普通招募名单，SupportsFaction识别北境归属。主体`Crown/Art/Units/FlatFrames/Northern_HalfMammoth/`，头像`Crown_NOR_MAM_Portrait`、预览`Crown_NOR_MAM_Preview`，双语`CROWN_NOR_MAM_NAME/DESC`。

