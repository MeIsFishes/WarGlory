# 征召农兵

## 1. 基本信息与一句话描述

配置ID：`Empire_PeasantLevy`。阵营：帝国。

> 农奴应征时，扛来的还是田里那把三齿草叉。<br>
> 他们用草叉近身突刺，克制骑兵和飞行单位。农兵征募费用低，适合占领村庄，但缺乏护甲，不宜久守。

名称键：`CROWN_UNIT_IMP_MIL_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_MIL_DESCRIPTION`。

## 2. 单位定位

低成本补线与占领单位，依靠长柄武器对骑兵或飞行目标的攻击加成发挥作用；缺乏盾甲，避免独自承受集火。

## 3. 外观与武装

无盾农兵，棕帽、灰布衣与红领巾；双手控制同一把三齿草叉。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_PeasantLevy` | `Empire_PeasantLevy` | 默认；Priority=0 | [Crown_IMP_MIL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_MIL_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 长柄突刺 `Empire_PeasantLevy_PrimaryAttack` | 近战 / 物理 | `Primary` | 对骑兵或飞行单位有攻击加成；目标同时属于两类时，同组加成只计算一次。 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 倒刺 `technology-empire-barbs` | 被动 | 长柄单位的近战物理攻击增加对骑兵或飞行目标的伤害。 | 科技「倒刺」`empire-barbs`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Empire_PeasantLevy_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Empire_PeasantLevy_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Empire_PeasantLevy_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Empire_PeasantLevy_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Empire_PeasantLevy_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 疲劳待机 | `Empire_PeasantLevy_Fatigue` | 疲劳时双帧循环；每帧0.8秒 |
| 移动 | `Empire_PeasantLevy_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

## 8. 动画剧本

疲劳时扶腿前倾，另一手扶接地草叉喘息。两张独立完整姿态通过头肩与胸部的小幅变化表达呼吸，沿普通待机A核对服饰、体型、配色与装备；所属阵营回合开始恢复普通待机。攻击、移动及受击继续使用原动作，结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/empire-peasant-levy-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/empire-peasant-levy-all-poses.png)为同尺度Edit Mode生产Controller采样，含左右镜像及红蓝阵营染色。

移动使用独立绘制的四张低迈步姿态，近远侧腿交换前后位置与承重关系；脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_PeasantLevy_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_PeasantLevy_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_MIL](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_MIL.png) |

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_PeasantLevy/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Empire_PeasantLevy/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Empire_PeasantLevy](../../../media/art/unit-four-frame-movement/empire-peasantlevy.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Empire_PeasantLevy_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-MIL-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/infantry-casters-prompts.json)保留八张原图制作记录。
