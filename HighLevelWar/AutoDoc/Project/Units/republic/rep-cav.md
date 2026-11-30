# 公民骑兵

## 1. 基本信息与一句话描述

配置ID：`Republic_CitizenCavalry`。阵营：共和国。

一句话描述：有马的市民响应征召，以骑兵身份履行守土义务。他们兼有机动与护甲，适合支援战线和侧翼交锋。

名称键：`CROWN_UNIT_REP_CAV_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_CAV_DESCRIPTION`。

## 2. 单位定位

机动地面持矛单位，支援侧翼与抢占；当前为无盾布衣外观，防护依赖配置和科技。

## 3. 外观与武装

无盾、无重甲的蓝白布衣骑手骑棕马，一手持长矛、一手控缰。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_CitizenCavalry` | `Republic_CitizenCavalry` | 默认；Priority=0 | [Crown_REP_CAV_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_CAV_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 骑矛突刺 `Republic_CitizenCavalry_PrimaryAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以原待机A核对骑手、马匹、服装及武器；移动使用独立低迈步四帧。

| 用途 | 实际动画ID | 条件Task与播放 |
| --- | --- | --- |
| 重受击与致死 | `Republic_CitizenCavalry_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| 轻受击 | `Republic_CitizenCavalry_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| 双待机 | `Republic_CitizenCavalry_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| 疲劳待机 | `Republic_CitizenCavalry_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 骑乘移动 | `Republic_CitizenCavalry_Movement` | `CrownAnimationMoving`；独立四帧按移动表现时间循环 |
| 近战候选 | `Republic_CitizenCavalry_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |
| 近战候选 | `Republic_CitizenCavalry_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时骑手俯向马颈，保持持矛和控缰，坐骑低头静立。两张独立完整姿态保持同一主体、武装、体型和配色，沿普通待机A核对；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-citizen-cavalry-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/republic-citizen-cavalry-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，后者包含左右镜像及红蓝染色。 头肩与胸部小幅变化表达喘息；四蹄保留透视高度差。

待机在相近完整骑乘姿态之间停留交替。移动保持骑手坐姿、衣甲、马具和持械，马匹前腿、后腿两组分别交换近远侧的前后与承重，四蹄低迈步，不高抬膝或扬蹄。腿部从肩/髋经膝/跗关节至蹄连续，蹄毛标记随所属腿保持；骑靴始终在马镫内，缰绳连接握点和笼头。脚步声音沿原事件内容随移动帧触发，移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

近战接触时按正式条件从攻击组选择原有完整姿态；候选名称不划分伤害轻重。前探位移、虚影及声音沿已有配置，结束恢复当前站立状态。轻重受击使用各自原姿态和声音，致死复用重受击并渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_CitizenCavalry_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_CitizenCavalry_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_CAV](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_CAV.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_CitizenCavalry/Movement/`；运行图为对应`Assets/Resources/`目录。[移动作者资产](../../../../Assets/Resources/Crown/Data/Animations/Republic_CitizenCavalry_Movement.asset)保留原ID与动作组，模型布局保持原值，新增帧单独按身体地标配准。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_CitizenCavalry](../../../media/art/unit-four-frame-movement/republic-citizencavalry.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_CitizenCavalry_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-CAV-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整提示词与来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/siege-cavalry-prompts.json)记录最终八帧。
