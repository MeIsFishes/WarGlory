# 熊骑兵

## 1. 基本信息与一句话描述

配置ID：`Northern_BearCavalry`，北境之民二本普通单位。以贡品招募、黄金维护的重型反步兵盟友。

## 2. 单位定位

以贡品招募、黄金维护的重型反步兵盟友。

## 3. 外观与武装

披甲棕熊、头部和胸前钢甲、蓝色鞍毯与披风；骑手戴钢盔，使用木柄、侧装银色新月形刃的月刃斧，斧刃保留内凹轮廓与两端尖角；木柄从柄尾、握点至金属斧眼保持笔直，并穿过斧眼露出短柄端，斧刃固定在柄轴侧面。双待机及移动持斧时，凸起的刃口朝熊头所在的正面；普通攻击双手握柄。坐姿与马镫连接完整。

## 4. 攻击与特殊行为

Northern_BearCavalry_Axe沿Primary挥斩/下劈；由骑手月刃斧攻击，步兵加成7。两张攻击均保留侧装月刃和穿眼直柄。PrimaryAttack_01的淡蓝白半透明风痕从上方向下收束到刃缘；PrimaryAttack_02为横向劈砍，斧刃转入水平挥砍平面，风痕从远离镜头的内侧扫向刃口，位于柄轴和刃面后方。单位为大型骑乘，但完整占地仍1×1。

## 5. 天生技能

盟约维护（ally-upkeep）展示每回合40黄金；统一经济入口扣款，欠薪按现有Arrears状态和最大生命20%处理，不重复执行被动扣费。

## 6. 可获得技能

当前无该单位专属的后续技能授予配置。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_BearCavalry/`；完整人物帧共10张。

| 动画ID（统一前缀`Northern_BearCavalry_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.8 秒 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_A / PrimaryAttack_B | CrownAnimationNotMoving；同一近战模式两候选姿态 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

疲劳时骑手保持乘熊，低头俯身，一手扶腿、另一手握稳原有竖直月刃斧；熊四爪支撑稳定。头肩胸部微动表达呼吸，每帧0.8秒；服装、毛领圆扣、直柄侧装月刃、马镫及熊头甲与普通A逐张对照。正式偏移按普通待机的爪底与支撑中心配准。 所属阵营回合开始清除疲劳并恢复普通待机；行动或受击结束按当前状态恢复，移动及攻击使用各自原动作。

[疲劳双向对照](../../../media/art/fatigue/northern-bear-cavalry-fatigue-native-frames.png)及[全部动作、双向与红蓝染色](../../../media/art/fatigue/northern-bear-cavalry-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


待机在同一角色双姿态间小幅交替。移动为熊前后肢交替的两种完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按CrownAnimationActionPresentation的正式Motion/Echo配置表现前探与虚影，不配置远程释放或弹体。受击按轻重条件切换，沿CrownAnimationHitPresentation位移和虚影配置，致死复用重受击渐隐。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_BearCavalry_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_BearCavalry_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_BRC_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BearCavalry/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；原始姿态表在`ArtSources/Animations/Originals/Crown/Art/Units/Sheets/Northern_BearCavalry/`。独立头像`Crown_NOR_BRC_Portrait`位于Units/Portraits，全身预览`Crown_NOR_BRC_Preview`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。



疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_BearCavalry/Northern_BearCavalry_Fatigue.asset)。完整源图与运行帧沿Originals/Resources的本外观Fatigue子目录镜像保存。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-flyers-cavalry-prompts.json)，实际动画参数以正式资产为准。
