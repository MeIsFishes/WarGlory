# 猎鹰

## 1. 基本信息与一句话描述

配置ID：`Shared_Falcon`。阵营：帝国、共和国。

> 猎鹰羽翼未丰，驯鹰人就教它们辨认军旗。<br>
> 它们飞行迅速，能越过前排，用利爪袭击落单的敌人，但缺乏护甲，容易受伤。

名称键：`CROWN_UNIT_FALCON_DISPLAYNAME`；描述键：`CROWN_UNIT_FALCON_DESCRIPTION`。

## 2. 单位定位

两阵营共享的飞行侦察和轻型袭扰单位，依靠视野与机动选择交战；没有射击武器或骑手。

## 3. 外观与武装

猎鹰的棕色翼背按覆羽和飞羽分层，浅色胸腹保留明暗分组，黑色钩喙和黄色利爪在展翅、收翅与扑击时清楚可辨。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Shared_Falcon` | `Shared_Falcon` | 默认；Priority=0 | [Crown_FALCON_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_FALCON_Preview.png) |

## 4. 攻击与特殊行为

待机按普通单位的停留节奏交替展示上下翼姿态；移动复用同一套完整帧，按移动表现时间每0.6秒交替，跨格不重置，身体配准与朝向沿用当前模型。

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 鹰爪 `Shared_Falcon_Claw` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用；表现候选为收翼啄击与爪击 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 空战 `technology-empire-aerial-combat` | 被动 | 飞行野兽的近战物理攻击增加对骑兵或飞行目标的伤害。 | 科技「空战」`empire-aerial-combat`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |
| 俯冲 `technology-empire-dive` | 被动 | 飞行野兽的近战物理攻击增加对弓弩手或法师的伤害。 | 科技「俯冲」`empire-dive`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |
| 反魔法训练 `technology-republic-anti-magic-training` | 被动 | 增加对法师的伤害；科技的魔法减伤属于另一个IncomingDamage响应，并非此被动本身。 | 科技「反魔法训练」`republic-anti-magic-training`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以 `Crown_FALCON_Idle_01` 为羽色、体型与身体结构基准。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 双待机 | `Shared_Falcon_Idle` | `CrownAnimationNotMoving`；两张姿态按随机停留间隔交替 |
| 疲劳待机 | `Shared_Falcon_Fatigue` | 疲劳时双帧循环，每帧0.4秒 |
| 移动 | `Shared_Falcon_Movement` | `CrownAnimationMoving`；复用双待机帧，按移动表现时钟循环 |
| 收翼啄击 | `Shared_Falcon_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧，不循环 |
| 爪击 | `Shared_Falcon_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧，不循环 |
| 轻受击 | `Shared_Falcon_HitReaction_Light` | `CrownAnimationLightHit`；单帧 |
| 重受击与致死 | `Shared_Falcon_HitReaction_Heavy` | `CrownAnimationHeavyHit`；致死复用并渐隐 |

两个攻击姿态属于同一攻击组，不按伤害轻重区分。详见[动画剧本](#8-动画剧本)。[全姿态双向预览](../../../media/art/militia-falcon-attacks/shared_falcon-all-poses.png)为正式运行帧通过生产Controller的固定镜头 Edit Mode 采样，非游戏截图；上排朝右、下排朝左，从左至右为待机A、待机B、收翼喙刺、爪击、轻受击、重受击。

## 8. 动画剧本

疲劳时保持悬空并低头微张喙喘息，翼姿在低位小幅交替。双帧沿普通待机A核对主体比例、衣甲或羽色、武装与配件；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/shared-falcon-fatigue-native-frames.png)及[全部姿态对照](../../../media/art/fatigue/shared-falcon-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，后者覆盖左右镜像与红蓝染色。 疲劳每帧0.4秒，胸腹主体沿悬空锚点配准，不将翼尖或爪尖吸附到地面。

待机两张姿态按随机停留间隔交替，维持原悬空位置；移动复用上拍、下拍双帧，按移动表现时钟每0.6秒交替循环并播放羽翼声。

啄击时双翼收拢贴住身体两侧、长羽向后，身体前倾近水平，头颈向前伸出，由黑色钩喙突刺；双爪收在腹下，不伸爪代替啄击。仅在喙尖前方保留一小段细淡的蓝白色剑风，沿向前突刺方向收束，不包住头部。另一个候选保留原伸爪攻击及爪尖风痕；两种动作沿用棕色翼背、浅色胸腹、黑喙和黄色爪部。

两个候选沿用同一近战接触与表现时钟，无投射物；既有表现配置驱动前探与向外扩散的虚影，接触帧播放配置的声音，结束恢复待机。轻重受击各用单帧与命中声，致死复用重受击并渐隐；不按摆动翼尖或爪尖重新确定主体尺度与悬空位置。

死亡声音：致死时沿共用死亡表现时点播放一次完整鹰叫，资源键为`Crown_Death_Falcon`，由模型表`DeathSoundKeys`配置。只保留一次完整发声及自然尾音；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Shared_Falcon_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Shared_Falcon_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 攻击原图 | [收翼喙刺](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Shared_Falcon/Crown_FALCON_Pose_PrimaryAttack_01.png)；[爪击](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Shared_Falcon/Crown_FALCON_Pose_PrimaryAttack_02.png) |
| 攻击运行帧 | [喙刺](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Shared_Falcon/Crown_FALCON_Pose_PrimaryAttack_01.png)；[爪击](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Shared_Falcon/Crown_FALCON_Pose_PrimaryAttack_02.png) |


本外观疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Shared_Falcon_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/FALCON-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/heavy-infantry-falcon-prompts.json)保留最终八帧提示词和来源。

疲劳仍持续扇动双翼：A下拍、B明显上拍，每帧0.4秒循环；头部/骑手保持疲态，躯干保持悬空位置。[上拍修正来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/wing-correction-prompts.json)。
