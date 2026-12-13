# 飞马骑士

## 1. 基本信息与一句话描述

配置ID：`Republic_PegasusKnight`。阵营：共和国。

> 共和国的女骑士常在云间操练长枪。<br>
> 她们驾驭飞马快速绕到敌军侧翼，以长枪近身突刺，对骑兵和飞行单位伤害更高。

名称键：`CROWN_UNIT_REP_PEG_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_PEG_DESCRIPTION`。

## 2. 单位定位

高速空中持枪骑兵，用于跨地形迂回，针对骑兵或飞行目标；占两格，需考虑落点空间。

## 3. 外观与武装

女骑手戴带窄护鼻的开面钢盔，棕发束在盔后，身穿深蓝衣袍、象牙白领袖和长裤，配棕色手套与马靴。她半伏在白色飞马背上，右手在胸侧低握长矛，矛尖指向斜前方，左手控缰。飞马配灰鬃、棕色马具和蓝白鞍布。展翼及下翼保留两层覆羽与长飞羽，浅色翼面按羽束分区。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_PegasusKnight` | `Republic_PegasusKnight` | 默认；Priority=0 | [Crown_REP_PEG_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_PEG_Preview.png) |

## 4. 攻击与特殊行为

待机按普通单位的停留节奏交替展示上下翼姿态；移动复用同一套完整帧，按移动表现时间每0.6秒交替，跨格不重置，骑手与坐骑的身体配准及朝向保持一致。

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 飞马长枪 `Republic_PegasusKnight_LanceAttack` | 近战 / 物理 | `Primary` | 对骑兵或飞行目标伤害 +6，同时满足也只计一次。 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 反魔法训练 `technology-republic-anti-magic-training` | 被动 | 增加对法师的伤害；科技的魔法减伤属于另一个IncomingDamage响应，并非此被动本身。 | 科技「反魔法训练」`republic-anti-magic-training`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 平刺 | `Republic_PegasusKnight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；第一帧候选，长矛水平向前刺出，风痕随矛尖向前收束 |
| 下刺 | `Republic_PegasusKnight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；第二帧候选，飞马低头俯冲，骑手伏身向前下方刺出，风痕沿斜下方向收在矛尖 |
| 重受击与致死 | `Republic_PegasusKnight_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Republic_PegasusKnight_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Republic_PegasusKnight_Idle` | `CrownAnimationNotMoving`；上拍和下拍各为一张完整姿态，暖白羽翼采用同样的深棕描边和分层阴影 |
| 疲劳待机 | `Republic_PegasusKnight_Fatigue` | 疲劳时双帧循环，每帧0.4秒 |
| 移动 | `Republic_PegasusKnight_Movement` | `CrownAnimationMoving`；双帧按移动表现时间循环 |

## 8. 动画剧本

普通待机和移动共用上拍、下拍两张完整飞行姿态。疲劳时骑手低头伏向马颈，右手仍握矛，左手控缰。白飞马以明显的下拍、上拍交替维持悬空，疲劳待机每帧0.4秒。所属阵营回合开始恢复普通待机，行动和受击结束后按当前疲劳状态恢复。 [疲劳双向对照](../../../media/art/fatigue/republic-pegasus-knight-fatigue-native-frames.png)

移动复用上下翼两张完整姿态，按移动表现时间每0.6秒交替；身体、羽翼或翼膜及骑乘装备保持同一配准。

闲置在双待机之间停留交替。移动以每0.6秒的两张完整姿态交替；动作与受击结束后沿当前状态恢复姿态。普通攻击在平刺和向前下刺两张单姿态候选之间选择，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_PegasusKnight_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_PegasusKnight_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_PegasusKnight_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-PEG-Fatigue/`，运行帧位于对应`Assets/Resources/`目录。

普通待机完整原图见[上拍](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FlyingIdle-REP-PEG/Crown_FlyingIdle_REP_PEG_Idle_Flat_01.png)与[下拍](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FlyingIdle-REP-PEG/Crown_FlyingIdle_REP_PEG_Idle_Flat_05.png)。
