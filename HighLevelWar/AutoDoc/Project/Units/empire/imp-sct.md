# 斥候骑兵

## 1. 基本信息与一句话描述

配置ID：`Empire_ScoutCavalry`。阵营：帝国。

一句话描述：斥候骑马往返于边境哨站，熟悉军队前方的道路。他们行动迅速，适合侦察、抢占村庄和迂回突袭。

名称键：`CROWN_UNIT_IMP_SCT_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_SCT_DESCRIPTION`。

## 2. 单位定位

高速地面侦察与迂回单位，适合抢占、侧袭和选择交战位置；不承担重骑兵的正面抗线职责。

## 3. 外观与武装

轻装红白骑手骑棕马，单手持剑，另一手控缰；无重甲战马轮廓。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_ScoutCavalry` | `Empire_ScoutCavalry` | 默认；Priority=0 | [Crown_IMP_SCT_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_SCT_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 主攻击 `Empire_ScoutCavalry_PrimaryAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以原待机A核对骑手、马匹、服装及武器；移动使用独立低迈步四帧。

| 用途 | 实际动画ID | 条件Task与播放 |
| --- | --- | --- |
| 重受击与致死 | `Empire_ScoutCavalry_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| 轻受击 | `Empire_ScoutCavalry_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| 双待机 | `Empire_ScoutCavalry_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| 骑乘移动 | `Empire_ScoutCavalry_Movement` | `CrownAnimationMoving`；独立四帧按移动表现时间循环 |
| 近战候选 | `Empire_ScoutCavalry_PrimaryAttack_Heavy` | `CrownAnimationNotMoving`；单姿态，按条件选取 |
| 近战候选 | `Empire_ScoutCavalry_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

待机在相近完整骑乘姿态之间停留交替。移动保持骑手坐姿、衣甲、马具和持械，马匹前腿、后腿两组分别交换近远侧的前后与承重，四蹄低迈步，不高抬膝或扬蹄。腿部从肩/髋经膝/跗关节至蹄连续，蹄毛标记随所属腿保持；骑靴始终在马镫内，缰绳连接握点和笼头。脚步声音沿原事件内容随移动帧触发，移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

近战接触时按正式条件从攻击组选择原有完整姿态；候选名称不划分伤害轻重。前探位移、虚影及声音沿已有配置，结束恢复当前站立状态。轻重受击使用各自原姿态和声音，致死复用重受击并渐隐。

## 9. 配置与资源索引

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_SCT](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_SCT.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_ScoutCavalry/Movement/`；运行图为对应`Assets/Resources/`目录。[移动作者资产](../../../../Assets/Resources/Crown/Data/Animations/Empire_ScoutCavalry_Movement.asset)保留原ID与动作组，模型布局保持原值，新增帧单独按身体地标配准。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Empire_ScoutCavalry](../../../media/art/unit-four-frame-movement/empire-scoutcavalry.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

