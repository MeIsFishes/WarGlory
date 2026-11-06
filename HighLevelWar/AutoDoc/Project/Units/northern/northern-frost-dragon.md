# 冰霜巨龙

## 1. 基本信息与一句话描述

`Northern_FrostDragon`，北境之民三本神话单位：飞行巨龙以魔法吐息压制并冰冻邻近敌军。

## 2. 单位定位

永久人口的2×2巨型飞行单位，首都仪式取得，与北极熊和半猛犸共用唯一名额。

## 3. 外观与武装

双足双翼、长颈长尾、浅冰青鳞甲与灰白角膜；翼带参与阵营染色，鳞甲与骨质保持自然材质，不增加前肢。

## 4. 攻击与特殊行为

`Northern_FrostDragon_Breath`为单体魔法普通吐息；`Northern_FrostDragon_FrostBreath`是独立SkillOnly区域载荷，不能被普通攻击或反击选作武器。两者分别使用动作组，独立冰霜流与命中特效不烘入本体。

## 5. 天生技能

`northern-frost-breath`：选择完整占地一侧的固定相邻2×2区域，消耗SP并占用攻击，对相交敌军去重结算魔法伤害与冰冻。冻结持续到目标下个己方回合结束，限制移动、攻击、反击和主动技能并中断持续施法；受攻击时攻击者获得一层优势。

## 6. 可获得技能

无单位专属后续技能来源。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_FrostDragon/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_FrostDragon_Idle | NotMoving，双姿态2～3秒 |
| 飞行 | Northern_FrostDragon_Movement | Moving，上下翼双帧各0.6秒 |
| 普通吐息 | Northern_FrostDragon_PrimaryAttack_Release | NotMoving，单施放姿态 |
| 冰霜吐息 | Northern_FrostDragon_FrostBreath | 独立SkillAction单姿态 |
| 受击 | Northern_FrostDragon_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

移动以相反翼相位飞行，保持既定悬空高度。普通吐息叠加`Northern_FrostBreath_Stream`十二帧，朝本次捕获的目标方向；主动吐息使用四主轴定向。特效延迟后沿原表现时钟播放，伤害命中走独立六帧`Northern_FrostBreath_Impact`，暂停/跳过沿共用表现生命周期。受击保持龙的体量与翼膜配准。

## 9. 配置与资源索引

单位/攻击/模型/技能及仪式见对应CSV。主体`Crown/Art/Units/FlatFrames/Northern_FrostDragon/`，特效`Crown/Art/Effects/Northern_FrostBreath/`，头像`Crown_NOR_FDR_Portrait`，预览`Crown_NOR_FDR_Preview`，双语`CROWN_NOR_FDR_NAME/DESC`。仪式`northern-frost-dragon`，普通招募排除，北境AI具有独立战术与技能候选。
