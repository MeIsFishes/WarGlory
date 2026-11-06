# 冰女巫

## 1. 基本信息与一句话描述

`Northern_IceWitch`，北境之民三本盟友：投射寒冰长矛，近身以法杖自卫。

## 2. 单位定位

护盾保护的远程魔法单位，使用贡品招募并支付盟友维护费。

## 3. 外观与武装

露出的金白长发、深蓝冬袍与毛领、木质冰晶法杖；无帽、兜帽或头冠。自然肤色、木杆及冰晶保持原材质，衣物参与阵营染色。

## 4. 攻击与特殊行为

`Northern_IceWitch_IceSpear`投射独立冰矛并播放冰霜命中，`Northern_IceWitch_Staff`为贴身物理攻击；两种模式分别路由。SP按单位规则出生满值并自然恢复。

## 5. 天生技能

`ally-upkeep`（盟友维护费）为现有被动，回合开始按单位维护费统一结算；欠费沿既有生命损失与欠费标记处理。

## 6. 可获得技能

无单位专属后续主动技能配置。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_IceWitch/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_IceWitch_Idle | NotMoving，双帧2～3秒交替 |
| 移动 | Northern_IceWitch_Movement | Moving，双帧各0.6秒 |
| 冰矛 | Northern_IceWitch_PrimaryAttack_Release | NotMoving，单施放姿态 |
| 法杖 | Northern_IceWitch_MeleeAttack_A、B | NotMoving，两个单帧候选 |
| 受击 | Northern_IceWitch_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

双待机保持法杖与身体尺度，移动完整换脚。冰矛从正式LaunchOffset发出，独立`Crown_NOR_IceSpear`沿原投射物时钟飞行，抵达后进入`Northern_FrostBreath_Impact`六帧命中；本体保持单施放姿态。法杖为独立挥击候选，受击按实际强度选择，死亡重受击渐隐。

## 9. 配置与资源索引

单位/攻击/模型及技能见各同名CSV；北境阵营及AI普通招募包含本单位。主体`Crown/Art/Units/FlatFrames/Northern_IceWitch/`，头像`Crown_NOR_WIT_Portrait`，预览`Crown_NOR_WIT_Preview`，双语`CROWN_NOR_WIT_NAME/DESC`。冰矛与命中特效为独立资源。
