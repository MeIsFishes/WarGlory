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
| 疲劳 | Northern_IceWitch_Fatigue | NotMoving，独立双帧各0.8秒 |
| 移动 | Northern_IceWitch_Movement | Moving，双帧各0.6秒 |
| 冰矛 | Northern_IceWitch_PrimaryAttack_Release | NotMoving，单施放姿态 |
| 法杖 | Northern_IceWitch_MeleeAttack_A、B | NotMoving，两个单帧候选 |
| 受击 | Northern_IceWitch_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

低头俯身，一手扶接地冰晶法杖，另一只戴手套的手扶腿喘息；保留金白长发、毛领、雪花纹裙与腰袋。两张完整姿态以胸肩的小幅变化构成呼吸，不缩放或平移整图；正式帧配准保持相对普通待机A的支撑基线和体型。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

双待机保持法杖与身体尺度，移动完整换脚。冰矛从正式LaunchOffset发出，独立`Crown_NOR_IceSpear`沿原投射物时钟飞行，抵达后进入`Northern_FrostBreath_Impact`六帧命中；本体保持单施放姿态。法杖为独立挥击候选，受击按实际强度选择，死亡重受击渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_IceWitch_Transparent`，采用当前待机参照的蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位/攻击/模型及技能见各同名CSV；北境阵营及AI普通招募包含本单位。主体`Crown/Art/Units/FlatFrames/Northern_IceWitch/`，头像`Crown_NOR_WIT_Portrait`，预览`Crown_NOR_WIT_Preview`，双语`CROWN_NOR_WIT_NAME/DESC`。冰矛与命中特效为独立资源。

疲劳正式资产：Northern_IceWitch_Fatigue，位于同外观Animations目录；完整原图与运行图沿各自Fatigue子目录镜像保存。[疲劳双向采样](../../../media/art/fatigue/northern-ice-witch-fatigue-native-frames.png)与[全部姿态镜像/染色](../../../media/art/fatigue/northern-ice-witch-all-poses.png)均为固定镜头同尺度Edit Mode生产Controller证据，非游戏截图。[本轮完整源图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-casters-beasts-prompts.json)仅作制作追溯，实际参数以正式动画资产为准。
