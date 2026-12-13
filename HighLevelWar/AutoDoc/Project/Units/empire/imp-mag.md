# 法师

## 1. 基本信息与一句话描述

配置ID：`Empire_Mage`。阵营：帝国。

> 夜里熄了灯，法师还在温习学了多年的咒文。<br>
> 他们发射的奥术火弹能无视护甲，但射程较短。法师自身脆弱，需要友军掩护。

名称键：`CROWN_UNIT_IMP_MAG_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_MAG_DESCRIPTION`。

## 2. 单位定位

魔法远程火力，能绕开纯物理火力分工；身体防护有限，需友军保护，法杖近战仅作补充。

## 3. 外观与武装

砖红色兜帽长袍以交叠肩襟、暖象牙袖口和束腰后的自然长褶表现面料。胸前保留冠纹，双手握同一根木质琥珀晶体法杖，施法与近战共用法杖。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_Mage` | `Empire_Mage` | 默认；Priority=0 | [Crown_IMP_MAG_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_MAG_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 奥术火弹 `Empire_Mage_PrimaryAttack` | 远程 / 魔法 | `Primary` | 蓄火后射向目标模型中心，命中时触发火焰轻击和奥术旋涡 |
| 法杖敲击 `Shared_Staff_MeleeAttack` | 近战 / 物理 | `Melee` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

| 用途 | 正式动画ID | 条件与播放 |
| --- | --- | --- |
| 重受击与致死 | `Empire_Mage_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Empire_Mage_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Empire_Mage_Idle` | `CrownAnimationNotMoving`；相近完整姿态按停留间隔交替 |
| 疲劳待机 | `Empire_Mage_Fatigue` | 疲劳时双帧循环；每帧0.8秒 |
| 攻击候选 | `Empire_Mage_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Empire_Mage_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 移动 | `Empire_Mage_Movement` | `CrownAnimationMoving`；四帧低迈步按表现时间循环 |
| 攻击候选 | `Empire_Mage_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时俯身以双手扶接地水晶木杖喘息。两张独立完整姿态通过头肩与胸部的小幅变化表达呼吸，沿普通待机A核对服饰、体型、配色与装备；所属阵营回合开始恢复普通待机。攻击、移动及受击继续使用原动作，结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/empire-mage-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/empire-mage-all-poses.png)为同尺度Edit Mode生产Controller采样，含左右镜像及红蓝阵营染色。

双待机保持同一水晶木杖、长袍和头身体型，按各自停留间隔交替。移动使用接触、过步、对侧接触、对侧过步四帧，近远腿交换前后与支撑，袍摆随短步幅折叠，两脚贴近地面。每帧0.3秒，循环仍为1.2秒，原脚步声保留在0与0.6秒。[四帧双向对照](../../../media/art/unit-four-frame-movement/empire-mage.png)为Edit Mode生产Controller采样。

远程主攻击用 Shader 绘制蓄火、飞行的火核和尾迹，以及命中后的奥术旋涡。火核从施法姿态的杖头晶石中心出发，出手点随朝向镜像。投射物抵达目标受击模型中心时播放火焰轻击音效，火光贴着目标轮廓，缩小后的旋涡随模型后退。近战从现有法杖攻击候选选取完整姿态，双方位移、命中、虚影及声音沿现有表现配置。轻重受击各用对应单姿态，致死复用重受击并渐隐，结束恢复或回收。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Mage_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Mage_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_MAG](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_MAG.png) |


移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Mage/Movement/`；运行图为对应`Assets/Resources/`目录。新增过步整帧生图，无肢体拼接；按面部与支撑脚底地标设置新帧Scale/Offset，原模型布局保留。

疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Empire_Mage_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-MAG-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/infantry-casters-prompts.json)保留八张原图制作记录。
