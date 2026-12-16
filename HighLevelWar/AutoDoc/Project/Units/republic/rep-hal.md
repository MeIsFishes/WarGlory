# 长戟兵

## 1. 基本信息与一句话描述

配置ID：`Republic_Halberdier`。阵营：共和国。

> 城门下的守军日日披甲列队操练。<br>
> 长戟兵兼有护甲和护盾，能承受正面攻击。他们双手持戟刺击，对骑兵和飞行单位伤害更高。

名称键：`CROWN_UNIT_REP_HAL_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_HAL_DESCRIPTION`。

## 2. 单位定位

长戟兵在前排对抗骑兵和飞行单位，双手持戟，不具备持盾标签。基础护甲达到「铁匠行会」门槛，研究后获得护甲加成。

## 3. 外观与武装

长戟兵戴露面钢盔，穿蓝白制服和金属护甲，双手持长戟。蓝布褶面、象牙衣边与哑光钢甲分层，矛尖、斧刃和钩仍连在同一柄上。本地化传记提到盾列，当前模型与标签并非持盾兵。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_Halberdier` | `Republic_Halberdier` | 默认；Priority=0 | [Crown_REP_HAL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_HAL_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 长戟刺击 `Republic_Halberdier_PrimaryAttack` | 近战 / 物理 | `Primary` | 对骑兵或飞行单位有攻击加成；目标同时属于两类时，同组加成只计算一次。 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以原待机A作为体型、配色和装备基准。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 重受击与致死 | `Republic_Halberdier_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单帧；致死复用并渐隐 |
| 轻受击 | `Republic_Halberdier_HitReaction_Light` | `CrownAnimationLightHit`；单帧 |
| 双待机 | `Republic_Halberdier_Idle` | `CrownAnimationNotMoving`；双姿态按随机停留间隔交替 |
| 疲劳待机 | `Republic_Halberdier_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 移动 | `Republic_Halberdier_Movement` | `CrownAnimationMoving`；独立低迈步四帧按移动表现时间循环 |
| 近战攻击候选 | `Republic_Halberdier_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧；非循环 |
| 近战攻击候选 | `Republic_Halberdier_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧；非循环 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时俯身以接地的直立长戟支撑，低头喘息。双帧沿普通待机A核对主体比例、衣甲或羽色、武装与配件；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-halberdier-fatigue-native-frames.png)及[全部姿态对照](../../../media/art/fatigue/republic-halberdier-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，后者覆盖左右镜像与红蓝染色。 以头肩/胸部小幅变化表达呼吸，支撑靴底沿正式帧偏移配准。

待机双姿态保持相近站姿，按停留间隔交替。移动使用新绘的开步与交叉步，交换整条腿的前后与承重，低迈步且不抬膝；原锁甲头套、胸甲、护膝及胫甲与蓝白制服保持；两手虎口握直杆，完整戟头与柄尾保留，开步/交叉步交换带甲双腿。脚步声音保持原事件内容并随移动帧触发。移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

近战接触时按正式条件从攻击候选选择一个完整姿态，位移与虚影沿已有表现配置；声音沿帧事件触发，结束恢复当前站立状态。轻重受击使用各自姿态、声音和位移/虚影，致死复用重受击并渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_Halberdier_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_Halberdier_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_HAL](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_HAL.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_Halberdier/Movement/`；运行图为对应`Assets/Resources/`目录，作者资产为`Republic_Halberdier_Movement.asset`。整帧参考原外观重新绘制，按完整头盔与靴底配准，模型布局保持原值，新增帧单独按身体地标配准。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_Halberdier](../../../media/art/unit-four-frame-movement/republic-halberdier.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


本外观疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_Halberdier_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-HAL-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/heavy-infantry-falcon-prompts.json)保留最终八帧提示词和来源。
