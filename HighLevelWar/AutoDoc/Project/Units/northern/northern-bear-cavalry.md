# 熊骑兵

## 1. 基本信息与一句话描述

配置ID：`Northern_BearCavalry`，北境之民二本普通单位。以贡品招募、黄金维护的重型反步兵盟友。

## 2. 单位定位

以贡品招募、黄金维护的重型反步兵盟友。

## 3. 外观与武装

披甲棕熊、头部和胸前钢甲、蓝色鞍毯与披风；骑手戴钢盔，双手使用月刃斧，坐姿与马镫连接完整。

## 4. 攻击与特殊行为

Northern_BearCavalry_Axe沿Primary挥斩/下劈；由骑手月刃斧攻击，步兵加成7。单位为大型骑乘，但完整占地仍1×1。

## 5. 天生技能

盟约维护（ally-upkeep）展示每回合40黄金；统一经济入口扣款，欠薪按现有Arrears状态和最大生命20%处理，不重复执行被动扣费。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_BearCavalry/`；完整人物帧共8张。

| 动画ID（统一前缀`Northern_BearCavalry_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_A / PrimaryAttack_B | CrownAnimationNotMoving；同一近战模式两候选姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

待机在同一角色双姿态间小幅交替。移动为熊前后肢交替的两种完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影，不配置远程释放或弹体。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

## 9. 配置与资源索引

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_BRC_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BearCavalry/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_BearCavalry/`。独立头像`Crown_NOR_BRC_Portrait`位于Units/Portraits，全身预览`Crown_NOR_BRC_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。