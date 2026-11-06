# 猎人

## 1. 基本信息与一句话描述

ID：`Northern_Hunter`，北境之民一本步兵。披着厚实冬衣的猎人以弓箭远射，遭遇贴身敌人时改用短斧。

## 2. 单位定位

基础远程兵与开局单位，兼具视野和贴身自卫；弓有最小射程，近战保护有限。

## 3. 外观与武装

毛皮帽、蓝灰绗缝冬衣、皮靴与腰带；背负箭袋，弓与短斧按动作换用。VisualId和默认模型均为`Northern_Hunter`，服装源蓝色参与玩家染色。

## 4. 攻击与特殊行为

`Northern_Hunter_Bow`请求Primary：2～3格单次物理间接射击，对Flying额外伤害3。`Northern_Hunter_Axe`请求Melee：1格单次物理近战，两种独立挥斧候选；候选不按伤害轻重区分。

## 5. 天生技能

无。

## 6. 可获得技能

无已配置的授予途径。

## 7. 动画清单

全部动画ID前缀`Northern_Hunter_`，位于`Assets/Resources/Crown/Data/Animations/Northern_Hunter/`。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；两张待机，随机停留2～3秒 |
| Movement | CrownAnimationMoving；双帧各0.6秒循环 |
| PrimaryAttack_Release | CrownAnimationNotMoving；单发射姿态 |
| MeleeAttack_A、MeleeAttack_B | CrownAnimationNotMoving；两张独立近战候选 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

待机保持双脚稳定，微调身体与持械；移动保持低膝低脚，近远腿交换前后与支撑，事件帧0/1触发脚步声。远射采用完整拉弓/释放姿态，箭体沿公共投射物路由抵达后命中，无剑风。近战单姿态沿公共接触位移与虚影演出，结束恢复站立；轻重受击区别受力幅度，死亡沿重受击渐隐。

## 9. 配置与资源索引

单位、攻击、模型分别见`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`；名称/描述键`CROWN_UNIT_NOR_HUN_NAME/DESC`。主体预览`Crown_NOR_HUN_Preview`，独立头像`Crown_NOR_HUN_Portrait`。九张完整姿态位于`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_Hunter/`；原图镜像位于`ArtSources/Animations/Originals/`。布局由CrownPresentationData维护，正式帧使用手工人体与脚点配准。
