# 边防军

## 1. 基本信息与一句话描述

配置ID：`Northern_BorderGuard`，北境之民二本普通单位。兼顾远射与反制大型目标的本族步兵。

## 2. 单位定位

兼顾远射与反制大型目标的本族步兵。

## 3. 外观与武装

毛帽、蓝灰色厚棉衣、毛皮衣缘和长矛；弓斜背贴背，箭袋背负，棕色靴与手套。

## 4. 攻击与特殊行为

Northern_Hunter_Bow沿Primary远射；Northern_BorderGuard_Spear沿Melee近战，单个Large,Flying或组只计一次克制。

## 5. 天生技能

无。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_BorderGuard/`；完整人物帧共9张。

| 动画ID（统一前缀`Northern_BorderGuard_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release；MeleeAttack_A / MeleeAttack_B | 普通攻击CrownAnimationNotMoving；近战两候选、远程单发射姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

待机在同一角色双姿态间小幅交替。移动为前后腿交替的完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影；远程沿CrownProjectileStyle的正式释放点、弹体和速度抵达后命中，无近战剑风。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

## 9. 配置与资源索引

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_BDG_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BorderGuard/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_BorderGuard/`。独立头像`Crown_NOR_BDG_Portrait`位于Units/Portraits，全身预览`Crown_NOR_BDG_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。