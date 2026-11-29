# 蝙蝠

## 1. 基本信息与一句话描述

ID：`Goblin_Bat`；阵营：哥布林；一本普通兵种。无骑手的飞行野兽，以扑咬和前爪攻击邻近目标。

## 2. 单位定位

飞行机动近战单位，适合利用地形移动；身板脆弱。

## 3. 外观与武装

无骑手、褐色毛躯干、大尖耳、两只完整皮膜翼、固定翼指/翼骨比例、两只后爪。尺度独立于哥布林。所有非死亡状态保持离地，阴影与高度由现有飞行单位表现处理，不生成地面底板。 全套采用明显深色描边与简洁绘画明暗块，减少皮肤和材质的细碎写实纹理，保留本物种体量与结构。 毛发以整簇色块表现，翼骨、翼指和皮膜保持清楚。

地图主体保持蝙蝠自身的翼展与悬空高度；整套动作沿同一模型布局登记，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

待机按普通单位的停留节奏交替展示上下翼姿态；移动复用同一套完整帧，按移动表现时间每0.6秒交替，跨格不重置，身体与翼膜保持同一模型配准。

攻击使用同一物理伤害配置。上挑姿态为身体半后仰、挺胸收腹，双后爪朝前上方挥出，双翼向后展开平衡；仅保留一对攻击爪，不附加悬垂肢体。

## 5. 天生技能

突袭（`goblin-bat-ambush`），天生被动。攻击目标当前生命严格低于最大生命的一半时具有优势；每次攻击及反击重新判断。图标可悬停查看说明，不能主动选择，不提供主动SP资格。

## 6. 可获得技能

吸血蝙蝠（`technology-goblin-vampiric-bats`），由哥布林二本斗场科技授予。扑咬及反击命中敌人后，按实际造成的生命和护盾损失比例回复自身生命。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_Bat_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Goblin_Bat_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_Bat_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_Bat_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳待机 | `Goblin_Bat_Fatigue` | `CrownAnimationNotMoving`；疲劳状态双帧各0.4秒循环 |
| 双待机 | `Goblin_Bat_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_Bat_Movement` | `CrownAnimationMoving`；双帧按移动表现时间循环 |

## 8. 动画剧本

移动时，每轮翼姿循环播放一次短促的拍翼声。

疲劳时低头张口喘息，A下拍、B上拍持续扇动双翼，每帧0.4秒；保留褐色毛躯干、浅褐颈毛、粉色耳内和翼指、深褐翼膜。身体沿普通待机的悬空躯干锚点配准，不以翼尖定高，不落地。行动或受击结束后按疲劳状态恢复；所属阵营回合开始清除后恢复普通双待机。

移动复用上下翼两张完整姿态，按移动表现时间每0.6秒交替；身体、羽翼或翼膜及骑乘装备保持同一配准。

闲置在双待机之间停留交替。移动以每0.6秒的两张完整姿态交替；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死时沿共用死亡表现时点播放一声蝙蝠尖叫，资源键为`Crown_Death_Bat`，由模型表`DeathSoundKeys`配置。只保留一次完整发声及自然尾音；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_Bat_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_Bat_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

疲劳正式资产：[Goblin_Bat_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Goblin_Bat_Fatigue.asset)；[疲劳A/B双向](../../../media/art/fatigue/goblin-bat-fatigue-native-frames.png)、[普通/疲劳及全动作红蓝双向](../../../media/art/fatigue/goblin-bat-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。完整原图与运行图分别位于本外观FlatFrames的Fatigue子目录，选稿和提示词见[制作记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-specialists-prompts.json)。

单位、攻击和模型分别位于`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`；模型ID=`Goblin_Bat`，攻击ID=`Goblin_Bat_PrimaryAttack`。双语文本位于`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`与`Loc_en_US.csv`。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_Bat_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_Bat`，预览键`Crown_GOB_BAT_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-BAT/`、`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_Bat/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-BAT/`、`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_Bat/`。精度映射：`ArtSources/Animations/manifest.json`。
