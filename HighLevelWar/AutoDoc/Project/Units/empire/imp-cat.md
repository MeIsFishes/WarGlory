# 投石车

## 1. 基本信息与一句话描述

配置ID：`Empire_Catapult`。阵营：帝国。

> 随军工匠一路推着亲手组装的投石车。<br>
> 它能远距离抛射石弹，压制密集敌军，但散射可能误伤友军，发射后还需装填。

名称键：`CROWN_UNIT_IMP_CAT_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_CAT_DESCRIPTION`。

## 2. 单位定位

远程曲射与范围散射压制，借主动投石技能打击敌阵；移动缓慢且攻击后有装填限制。

## 3. 外观与武装

木质四轮车架以暖棕木纹、暗钢轮箍和麻绳区分结构，红色冠旗随阵营染色。装填与发射保留各自投臂姿态，石弹从发射帧投兜中心出发。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_Catapult` | `Empire_Catapult` | 默认；Priority=0 | [当前待机预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Empire_Catapult.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 巨石抛射 `Empire_Catapult_PrimaryAttack` | 远程 / 物理 | `Primary` | 仅由技能使用，不作为普通攻击选项；射后有装填限制；间接射击； |

投石车的投石由天生技能发起；Primary轻重候选共用同套完整姿态，按轻重条件分别选择时长。

## 5. 天生技能

**构装体**（`construct`，被动）：不会疲劳；由单位表的 `SkillIds` 天生授予，图标为扳手与齿轮。

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 散射投石 `catapult` | 主动 | 选择远处目标区域作随机落点投石，消耗攻击动作；射击后进入装填限制。 | 单位初始SkillIds；主动点击施放 |

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

| 用途 | 正式动画ID | 条件Task与播放 |
| --- | --- | --- |
| 轻重受击 | `Empire_Catapult_HitReaction_Heavy` | `CrownAnimationHeavyHit`；原单张反应，致死复用重受击并渐隐 |
| 轻重受击 | `Empire_Catapult_HitReaction_Light` | `CrownAnimationLightHit`；原单张反应，致死复用重受击并渐隐 |
| 双待机 | `Empire_Catapult_Idle` | `CrownAnimationNotMoving`；停留交替 |
| 轮式移动 | `Empire_Catapult_Movement` | `CrownAnimationMoving`；轮面相位四帧，按表现时间循环 |
| 发射候选 | `Empire_Catapult_PrimaryAttack` | `CrownAnimationNotMoving`；原单张发射姿态 |
| 独立机械表现 | `Empire_Catapult_Reload` | `CrownAnimationAlways`；沿原正式表现配置 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

本单位具有构装体被动，不会疲劳，沿用普通待机，行动和受击结束后恢复普通待机，不配置疲劳动画。

两张待机图和四张移动图的投斗中均可见灰石，停车与起步时载荷一致。[双向全姿态对照](../../../media/art/constructs/Empire_Catapult-native-poses.png)中，前两列为待机，接下来四列为移动。移动时木轮拼板纹理由竖直转为右斜、水平、左斜，轮心和车架保持对齐。每帧 0.3 秒，一圈 1.2 秒，机械声按原时刻触发。

攻击与装填沿原正式动作和技能：发射姿态不因移动循环改变，独立投射物抵达后才产生目标反馈。轻重受击使用原姿态及声音，致死复用重受击并渐隐，机械碎片与离场表现沿原配置。移动时序不改变装填限制、射程或逻辑占地。

死亡声音：致死时沿共用死亡表现时点播放木构件折断，资源键为`Crown_Death_WoodMachine`，由模型表`DeathSoundKeys`配置。保留完整的一次损毁过程；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Catapult_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Catapult_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [当前待机预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Empire_Catapult.png) |


移动A直接复用原清晰待机A完整原图与资源键；B完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Catapult/Movement/`，运行图沿同名Resources目录。全套完整帧已统一为朝右，横向登记与发射点随源帧校正，轮廓与轮底沿同一基准；运行时按移动或战斗朝向使用通用镜像，不再对投石车使用反向素材补偿。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Empire_Catapult](../../../media/art/unit-four-frame-movement/empire-catapult.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


构装体被动配置为 `CrownSkillCsvData.csv` 的 `construct`，图标：[扳手与齿轮](../../../../Assets/Resources/Crown/Art/Skills/Crown_Skill_Construct.png)。当前[普通全姿态原生红蓝对照](../../../media/art/unit-native-orientation/empire-catapult.png)来自固定镜头Edit Mode生产Controller，不含疲劳帧。
