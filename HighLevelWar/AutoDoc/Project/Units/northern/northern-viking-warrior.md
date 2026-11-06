# 维京人战士

## 1. 基本信息与一句话描述

ID：`Northern_VikingWarrior`，北境之民一本盟友步兵。持圆盾与短剑的维京战士用贡品缔结盟约，并持续领取黄金维护。

## 2. 单位定位

带护盾的装甲近战中坚，以防护维持接触线；依赖稳定贡品招募与黄金维护。

## 3. 外观与武装

钢盔、金发辫与毛皮肩披，蓝灰布甲、皮靴；一手圆木盾、一手完整钢剑。VisualId和模型`Northern_VikingWarrior`，蓝布可染色，钢铁、毛皮和木盾保留材质。

## 4. 攻击与特殊行为

`Northern_VikingWarrior_Sword`请求Primary，1格单次物理近战；水平前击与斜向下斩为独立候选，盾与剑始终分手持握。

## 5. 天生技能

`ally-upkeep`（盟约维护）：总部60贡品、异地90；每己方回合25黄金。欠费扣最终最大生命20%向上取整、至少留1，并显示欠薪；不扣护盾，不追缴历史债务，支付后清除。击败经验覆盖22。

## 6. 可获得技能

无已配置的授予途径。

## 7. 动画清单

动画ID前缀`Northern_VikingWarrior_`，位于同名Animations子目录。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机随机2～3秒 |
| Movement | CrownAnimationMoving；双帧各0.6秒 |
| PrimaryAttack_A、PrimaryAttack_B | CrownAnimationNotMoving；独立单姿态候选 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

待机小幅调整重心，移动真实交换近远腿，剑盾不换手、甲胄与头身保持一致；脚步声在双帧事件触发。普通攻击沿原近战接触、1.2秒姿态、虚影与切割音效，剑风跟随剑尖轨迹。轻受击保持防御，重受击后仰，死亡用同一重受击渐隐。维护扣血本身不触发战斗受击或死亡。

## 9. 配置与资源索引

单位/攻击/模型/技能CSV位于`Assets/Resources/Crown/Data/`；本地化键`CROWN_UNIT_NOR_VKW_NAME/DESC`。主体`Crown_NOR_VKW_Preview`，独立头像`Crown_NOR_VKW_Portrait`。八张正式帧`Crown/Art/Units/FlatFrames/Northern_VikingWarrior/`，原图位于`ArtSources/Animations/Originals/`对应路径。CrownPresentationData配置统一身高、朝向与脚底。
