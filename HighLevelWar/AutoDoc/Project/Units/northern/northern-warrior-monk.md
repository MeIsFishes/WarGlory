# 僧侣战士

## 1. 基本信息与一句话描述

配置ID：`Northern_WarriorMonk`，北境之民二本普通单位。骑乘轻装反巨兽单位，以机动骑枪支援前线。

## 2. 单位定位

骑乘轻装反巨兽单位，以机动骑枪支援前线。

## 3. 外观与武装

披甲骑手、宗教披肩和十字纹布袍，棕马、鞍具、马镫与完整长矛；披肩和鞍毯为蓝色衣料。

## 4. 攻击与特殊行为

Northern_WarriorMonk_Lance沿Primary近战，Large,Flying共用一个或组；单位为非大型骑乘。

## 5. 天生技能

无。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_WarriorMonk/`；完整人物帧共8张。

| 动画ID（统一前缀`Northern_WarriorMonk_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_A / PrimaryAttack_B | CrownAnimationNotMoving；同一近战模式两候选姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

待机在同一角色双姿态间小幅交替。移动为两种完整马步，沿公共移动时钟播放两帧及蹄声事件，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影，不配置远程释放或弹体。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

## 9. 配置与资源索引

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_WMK_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_WarriorMonk/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_WarriorMonk/`。独立头像`Crown_NOR_WMK_Portrait`位于Units/Portraits，全身预览`Crown_NOR_WMK_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。