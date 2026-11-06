# 维京人斧战士

## 1. 基本信息与一句话描述

ID：`Northern_VikingAxeman`，北境之民一本盟友步兵。披毛皮的维京斧手双手挥动巨斧，以更高的贡品与维护成本换取近战输出。

## 2. 单位定位

装甲近战输出，伤害高于剑盾盟友；没有圆盾护盾，需要经济支持和前排配合。

## 3. 外观与武装

钢盔、金发辫、毛皮披肩与蓝灰布甲、皮靴；双手握同一根长柄巨斧，完整斧刃与木柄透视一致。VisualId和模型`Northern_VikingAxeman`，蓝布参与玩家染色。

## 4. 攻击与特殊行为

`Northern_VikingAxeman_Axe`请求Primary，1格单次物理近战；水平横扫与斜向下劈为独立候选，双手握点沿柄分开，风痕跟随斧刃。

## 5. 天生技能

`ally-upkeep`：总部80贡品、异地120，每己方回合30黄金；欠费及恢复支付行为沿盟友维护公共规则。击败经验覆盖26。

## 6. 可获得技能

无已配置的授予途径。

## 7. 动画清单

动画ID前缀`Northern_VikingAxeman_`，位于同名Animations子目录。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机随机2～3秒 |
| Movement | CrownAnimationMoving；双帧各0.6秒 |
| PrimaryAttack_A、PrimaryAttack_B | CrownAnimationNotMoving；独立单姿态候选 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

双待机保持斧柄斜置，移动两张完整姿态交换近远腿与承重，斧柄始终经过双手，低膝迈步，双帧各0.6秒。普通攻击沿公共接触、姿态、虚影、声音与返回站位，风痕方向对应斧刃路径。轻受击后仰较小，重受击屈膝低身，致死使用重受击并渐隐。

## 9. 配置与资源索引

单位/攻击/模型/技能CSV位于`Assets/Resources/Crown/Data/`；本地化键`CROWN_UNIT_NOR_VKA_NAME/DESC`。主体`Crown_NOR_VKA_Preview`，独立头像`Crown_NOR_VKA_Portrait`。八张正式图`Crown/Art/Units/FlatFrames/Northern_VikingAxeman/`；完整原图位于`ArtSources/Animations/Originals/`对应路径，使用透明v2来源。CrownPresentationData维护共同身高与脚底，未用武器包围框归一化身体。
