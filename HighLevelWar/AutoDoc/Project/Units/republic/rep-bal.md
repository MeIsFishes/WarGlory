# 弩车

## 1. 基本信息与一句话描述

配置ID：`Republic_Ballista`。阵营：共和国。

> 军械库的工匠给巨弩装上了车轮。<br>
> 弩车能从远处发射重弩箭，对骑兵和飞行单位格外有效，但移动缓慢，射击后需要装填。

名称键：`CROWN_UNIT_REP_BAL_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_BAL_DESCRIPTION`。

## 2. 单位定位

重型远程及对空支援，依靠射程与站位提供火力；机动有限，射后装填限制需要安排节奏。

## 3. 外观与武装

木轮、弩臂和牵弦滑轨采用与投石车一致的暖棕木色、深灰铁件和浅麻色绳索。蓝色塔旗标出共和国身份，弩矢沿发射帧滑轨前端出发。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_Ballista` | `Republic_Ballista` | 默认；Priority=0 | [Crown_REP_BAL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_BAL_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 重弩发射 `Republic_Ballista_PrimaryAttack` | 远程 / 物理 | `Primary` | 射后有装填限制；间接射击；对骑兵或飞行单位有攻击加成； |

Primary轻重候选共用同套发射姿态，按轻重条件分别选择时长；装填限制不自动授予主动装填技能。

## 5. 天生技能

**构装体**（`construct`，被动）：不会疲劳；由单位表的 `SkillIds` 天生授予，图标为扳手与齿轮。



## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 重装填 `reload` | 主动 | 消耗SP，立即清除装填状态；不消耗攻击动作，须先有装填状态。 | 科技「工业行会」`republic-industrial-guild`研究完成，单位满足筛选条件；主动点击施放；需要AttackBlocked装填状态 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

| 用途 | 正式动画ID | 条件Task与播放 |
| --- | --- | --- |
| 轻重受击 | `Republic_Ballista_HitReaction_Heavy` | `CrownAnimationHeavyHit`；原单张反应，致死复用重受击并渐隐 |
| 轻重受击 | `Republic_Ballista_HitReaction_Light` | `CrownAnimationLightHit`；原单张反应，致死复用重受击并渐隐 |
| 双待机 | `Republic_Ballista_Idle` | `CrownAnimationNotMoving`；停留交替 |
| 轮式移动 | `Republic_Ballista_Movement` | `CrownAnimationMoving`；轮面相位四帧，按表现时间循环 |
| 发射候选 | `Republic_Ballista_PrimaryAttack` | `CrownAnimationNotMoving`；原单张发射姿态 |
| 独立机械表现 | `Republic_Ballista_Reload` | `CrownAnimationAlways`；沿原正式表现配置 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

本单位具有构装体被动，不会疲劳，沿用普通待机，行动和受击结束后恢复普通待机，不配置疲劳动画。

待机仍使用原有完整双姿态。移动使用四张完整车体：各可见木轮面改变拼板或纹理相位，轮心、直径、金属轮缘、轮毂、轴与车架固定。投臂与石弹、弩臂与弩弦、阵营旗等各自固定附属保持原形，不随移动切帧发射。每帧0.3秒，机械声保留原事件内容并保留原时刻触发，移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

攻击与装填沿原正式动作和技能：发射姿态不因移动循环改变，独立投射物抵达后才产生目标反馈。轻重受击使用原姿态及声音，致死复用重受击并渐隐，机械碎片与离场表现沿原配置。移动时序不改变装填限制、射程或逻辑占地。

死亡声音：致死时沿共用死亡表现时点播放木构件折断，资源键为`Crown_Death_WoodMachine`，由模型表`DeathSoundKeys`配置。保留完整的一次损毁过程；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_Ballista_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_Ballista_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_BAL](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_BAL.png) |


移动A直接复用原清晰待机A完整原图与资源键；B完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_Ballista/Movement/`，运行图沿同名Resources目录。Frame.Scale/Offset及模型布局保持原值，轮廓与轮底沿同一基准。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_Ballista](../../../media/art/unit-four-frame-movement/republic-ballista.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


构装体被动配置为 `CrownSkillCsvData.csv` 的 `construct`，图标：[扳手与齿轮](../../../../Assets/Resources/Crown/Art/Skills/Crown_Skill_Construct.png)。当前[普通全姿态红蓝双向对照](../../../media/art/constructs/Republic_Ballista-native-poses.png)来自固定镜头Edit Mode生产Controller，不含疲劳帧。
