# 手枪骑兵

## 1. 基本信息与一句话描述

配置ID：`Republic_PistolCavalry`。阵营：共和国。

> 城外练马时，披胸甲的骑手常绕着靶子兜圈。<br>
> 他们能快速迂回到侧翼，用手枪近距离射击。装填耗时较长，期间仍可用马刀近战。

名称键：`CROWN_UNIT_REP_PCV_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_PCV_DESCRIPTION`。

## 2. 单位定位

短程射击与马刀并用的机动骑兵；射后可切近战，主动装填需科技解锁。

## 3. 外观与武装

骑兵戴钢盔、穿蓝白制服与胸甲，骑棕马。一手持长管手枪，另一手持马刀。马具、蓝领和鞍布在跑步、射击、装填与近战时保持同款，射击枪焰从画面中的实际枪口发出。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_PistolCavalry` | `Republic_PistolCavalry` | 默认；Priority=0 | [Crown_REP_PCV_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_PCV_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 手枪射击 `Republic_PistolCavalry_PrimaryAttack` | 远程 / 物理 | `Primary` | 仅用于主动攻击，不能反击；射后有装填限制 |
| 马刀挥砍 `Republic_PistolCavalry_Sabre` | 近战 / 物理 | `Melee` | 可主动攻击及合法近身反击；手枪装填不禁用马刀 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 重装填 `reload` | 主动 | 消耗SP，立即清除装填状态；不消耗攻击动作，须先有装填状态。 | 科技「工业行会」`republic-industrial-guild`研究完成，单位满足筛选条件；主动点击施放；需要AttackBlocked装填状态 |
| 抵近射击 `technology-republic-close-shot` | 被动 | 手枪攻击骑兵时获得优势。 | 科技「抵近射击」`republic-close-shot`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |
| 践踏 `technology-republic-trampling` | 被动 | 马刀攻击步兵时获得优势。 | 科技「践踏」`republic-trampling`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以原待机A核对骑手、马匹、服装及武器；移动使用独立低迈步四帧。

| 用途 | 实际动画ID | 条件Task与播放 |
| --- | --- | --- |
| 重受击与致死 | `Republic_PistolCavalry_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| 轻受击 | `Republic_PistolCavalry_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| 双待机 | `Republic_PistolCavalry_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| 疲劳待机 | `Republic_PistolCavalry_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 近战候选 | `Republic_PistolCavalry_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |
| 近战候选 | `Republic_PistolCavalry_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |
| 手枪射击 | `Republic_PistolCavalry_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |
| 装填表现 | `Republic_PistolCavalry_Reload` | `CrownAnimationAlways`；沿原正式表现配置 |
| 骑乘移动 | `Republic_PistolCavalry_Run` | `CrownAnimationMoving`；独立四帧按移动表现时间循环 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

[`Republic_PistolCavalry_Run`](../../../../Assets/Resources/Crown/Data/Animations/Republic_PistolCavalry_Run.asset) 由 `CrownAnimationMoving` 选用，四帧各 0.3 秒，跨格连续循环。骑手举弯刀、平持手枪，蓝白鞍布随栗马前移，白袜后蹄与深色前蹄交替伸出、收拢。同一镜头下的待机与移动见[朝右](../../../media/art/movement-ground-1219/units-1-right.png)和[朝左](../../../media/art/movement-ground-1219/units-1-left.png)对照。

疲劳时骑手俯身低头，弯刀垂在马侧、手枪向下放低，坐骑低头静立。两张独立完整姿态保持同一主体、武装、体型和配色，沿普通待机A核对；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-pistol-cavalry-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/republic-pistol-cavalry-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，后者包含左右镜像及红蓝染色。 头肩与胸部小幅变化表达喘息；四蹄保留透视高度差。

待机在相近完整骑乘姿态之间停留交替。移动保持骑手坐姿、衣甲、马具和持械，马匹前腿、后腿两组分别交换近远侧的前后与承重，马蹄交替前伸、弯折和向腹下收拢。腿部从肩/髋经膝/跗关节至蹄连续，蹄毛标记随所属腿保持；骑靴始终在马镫内，缰绳连接握点和笼头。脚步声音沿原事件内容随移动帧触发，移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

移动时仍一手持马刀、一手持手枪，保持缰绳关系，不随切帧开火。射击采用单张发射姿态，主体留在原位，同姿态虚影放大并淡出。发射后立即触发目标反馈，枪声与短促火团同时起效，随后灰烟翻卷，向前上方扩散并淡出。火团与烟雾在实际枪口单独播放，左右朝向随枪口镜像。马刀按近战候选选择单姿态，位移、虚影和声音沿原表现配置。装填沿既有独立表现配置，移动切帧不重新结算装填状态。轻重受击使用各自原姿态和声音，致死复用重受击并渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_PistolCavalry_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_PistolCavalry_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_PistolCavalry/Movement/`；运行图为对应`Assets/Resources/`目录。[移动作者资产](../../../../Assets/Resources/Crown/Data/Animations/Republic_PistolCavalry_Run.asset)保留原ID与动作组，模型布局保持原值，新增帧单独按身体地标配准。


移动原图和运行帧沿用同名资源键，按骑手头盔与马蹄接地位置配准。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_PistolCavalry_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-PCV-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整提示词与来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/siege-cavalry-prompts.json)记录最终八帧。
