# 维京人战士

## 1. 基本信息与一句话描述

ID：`Northern_VikingWarrior`，北境之民一本盟友步兵。持圆盾与短剑的维京战士用贡品缔结盟约，并持续领取黄金维护。

## 2. 单位定位

带护盾的装甲近战中坚，以防护维持接触线；依赖稳定贡品招募与黄金维护。

## 3. 外观与武装

布甲和披风的阵营色贯穿待机、移动与挥击，钢盔和剑风保留原色。

十张动作帧参照狼人剑士的人形底稿重绘。冷色暗部和暖色受光按体积成组，毛皮、旧钢、圆盾木纹与皮革各自保留细节，轮廓以局部深线收束。待机、疲劳、移动、攻击和受击沿同一体型与色板。全身预览由普通待机新图生成。轻重受击随身体倾斜程度区分。

钢盔、金发辫与毛皮肩披，蓝灰布甲、皮靴；一手圆木盾、一手加长的完整直钢剑。剑刃约为普通站立身高的一半，待机、移动、攻击、受击与扶剑疲劳保持相同剑制与长度。VisualId和模型`Northern_VikingWarrior`，蓝布可染色，钢铁、毛皮和木盾保留材质。

## 4. 攻击与特殊行为

`Northern_VikingWarrior_Sword`请求Primary，1格单次物理近战；水平前击与斜向下斩为独立候选，盾与剑始终分手持握。

## 5. 天生技能

`ally-upkeep`（盟约维护）：总部60贡品、异地90；每己方回合25黄金。欠费扣最终最大生命20%向上取整、至少留1，并显示欠薪；不扣护盾，不追缴历史债务，支付后清除。击败经验覆盖22。

## 6. 可获得技能

军营科技「维京狂暴」授予主动技能强力一击（`northern-power-strike`）。消耗 SP 和攻击行动，按攻击列表中第一项近战普攻对相邻敌军造成强化伤害。

## 7. 动画清单

动画ID前缀`Northern_VikingWarrior_`，位于同名Animations子目录。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机随机2～3秒 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.8秒 |
| Movement | CrownAnimationMoving；四帧各0.3秒 |
| PrimaryAttack_A（内含两张候选） | CrownAnimationNotMoving；独立单姿态候选 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

屈膝俯身，以接地直剑支撑并垂圆盾，保留裸手、金发辫和毛皮披肩。两张完整姿态以头肩与胸部的小幅变化表达呼吸，每帧0.8秒。疲劳与普通待机共用靴底基线，配准按身体高度与支撑中心核对。行动或受击结束按当前疲劳状态恢复待机，所属阵营回合开始清除疲劳并恢复普通待机。

待机小幅调整重心，移动真实交换近远腿，剑盾不换手、甲胄与头身保持一致；脚步声在双帧事件触发。普通攻击沿原近战接触、1.2秒姿态、虚影与切割音效，剑风跟随剑尖轨迹。轻受击保持防御，重受击后仰，死亡用同一重受击渐隐。维护扣血本身不触发战斗受击或死亡。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

强力一击先在施放者身上播放蓄力金光，随后复用直剑近战攻击帧，目标在接触时出现红白冲击光线。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_VikingWarrior_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_VikingWarrior_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位/攻击/模型/技能CSV位于`Assets/Resources/Crown/Data/`；本地化键`CROWN_UNIT_NOR_VKW_NAME/DESC`。主体`Crown_IdlePreview_Northern_VikingWarrior`，独立头像`Crown_NOR_VKW_Portrait`。含疲劳在内十张正式帧`Crown/Art/Units/FlatFrames/Northern_VikingWarrior/`，原图位于`ArtSources/Animations/Originals/`对应路径。CrownPresentationData配置统一身高、朝向与脚底；整套姿态按普通待机双脚支撑中心对齐单元格中心，脚底采用同类步兵基线，移动终点虚影沿同一布局与归一预览配准。

[当前双向与染色姿态对照](../../../media/art/unit-redraw-20261211/northern-viking-warrior-native.png)取自正式控制器在编辑器中的固定镜头采样，覆盖十张姿态及红、青两种玩家色。[独立画稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Northern_VikingWarrior/generation-index.json)。


疲劳姿态使用[正式动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_VikingWarrior/Northern_VikingWarrior_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_VikingWarrior/Fatigue/`，运行帧位于对应的 Resources 目录。

[描边修正前后同尺度对照](../../../media/art/northern-outlines-2026-11-08/Northern_VikingWarrior-outline-before-after.png)：上排修正前、下排正式运行图，均为180视口、每世界单位3像素，含A/B双帧与左右朝向。
