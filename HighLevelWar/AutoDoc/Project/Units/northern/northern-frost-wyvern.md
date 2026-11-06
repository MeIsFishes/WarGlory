# 冰霜双足飞龙

## 1. 基本信息与一句话描述

配置ID：`Northern_FrostWyvern`，北境之民二本普通单位。小型空中魔法火力单位。

## 2. 单位定位

小型空中魔法火力单位。

## 3. 外观与武装

水平悬空的冰蓝双翼龙，双翼即前肢、仅两只后足，长颈与冰晶头冠；深蓝翼膜带独立染色。

## 4. 攻击与特殊行为

Northern_FrostWyvern_Breath沿Primary发射冰息，使用独立Crown_NOR_FrostProjectile弹体和单次魔法伤害。Movement字段为Foot，Flying标签提供现有飞行通行能力，非大型1×1。

## 5. 天生技能

无。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_FrostWyvern/`；完整人物帧共7张。

| 动画ID（统一前缀`Northern_FrostWyvern_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release | CrownAnimationNotMoving；单一冰息释放姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

待机在同一角色双姿态间小幅交替。移动为完整双翼上拍、下拍姿态切换，沿公共移动时钟运行，不配置脚步事件，结束或中断释放旧序列。冰息攻击沿CrownProjectileStyle的正式释放点、弹体和速度抵达后命中，无近战剑风。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

## 9. 配置与资源索引

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_FWY_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_FrostWyvern/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_FrostWyvern/`。独立头像`Crown_NOR_FWY_Portrait`位于Units/Portraits，全身预览`Crown_NOR_FWY_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。