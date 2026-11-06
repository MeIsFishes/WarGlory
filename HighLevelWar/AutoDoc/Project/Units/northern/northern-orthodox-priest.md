# 正教牧师

## 1. 基本信息与一句话描述

配置ID：`Northern_OrthodoxPriest`，北境之民二本普通单位。以延迟单体祷告支援友军，同时保留近远自卫攻击。

## 2. 单位定位

以延迟单体祷告支援友军，同时保留近远自卫攻击。

## 3. 外观与武装

高冠、深蓝长袍、象牙白金边披带、十字架法器与棕靴；布料与金属独立分色。

## 4. 攻击与特殊行为

Northern_OrthodoxPriest_HolyBolt沿Primary发射圣光；Northern_OrthodoxPriest_Staff沿Melee近战。Prayer载荷虽登记在AttackIds，但SkillOnly过滤普通候选。

## 5. 天生技能

祷告（northern-prayer）：消耗20SP，占攻击并锁移动，选择3格内存活友军（含自身），到下一己方回合开始恢复20～30生命。目标离距、牧师位移/失控或任一死亡会中止，存活牧师按已付费用和当前上限退款；仅受伤不中断。吟唱与完成当次不自然恢复SP。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_OrthodoxPriest/`；完整人物帧共11张。

| 动画ID（统一前缀`Northern_OrthodoxPriest_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release；MeleeAttack_A / MeleeAttack_B；PrayerChannel | 普通攻击CrownAnimationNotMoving；近战两候选、远程单发射姿态；PrayerChannel为CrownAnimationAlways、SkillAction双帧 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

待机在同一角色双姿态间小幅交替。移动为前后腿交替的完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影；远程沿CrownProjectileStyle的正式释放点、弹体和速度抵达后命中，无近战剑风。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。祷告双姿态由CrownChannelAnimation按1.5秒轮换，无人物内烘焙特效；治疗沿目标Shared_Effects_HealingImpact独立叠层。

## 9. 配置与资源索引

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_OPR_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_OrthodoxPriest/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_OrthodoxPriest/`。独立头像`Crown_NOR_OPR_Portrait`位于Units/Portraits，全身预览`Crown_NOR_OPR_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。