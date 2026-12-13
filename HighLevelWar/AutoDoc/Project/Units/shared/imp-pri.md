# 牧师

## 1. 基本信息与一句话描述

配置ID：`Shared_Priest`。阵营：帝国、共和国。

> 拔营前，国教会的牧师总要问问伤兵睡得可好。<br>
> 他们能在后排祷告，为附近的友军恢复生命，也能用圣光弹攻击敌人。

名称键：`CROWN_UNIT_IMP_PRI_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_PRI_DESCRIPTION`。

## 2. 单位定位

两阵营共享的治疗支援，兼具圣光与杖击；应在友军保护下选择治疗或攻击，不把治疗当作伤害。帝国在王宫研发圣餐礼后可提升己方牧师的生命上限。

## 3. 外观与武装

砖红兜帽和象牙色祭衣沿肩披、内襟和下摆分层。牧师一臂抱经书，一手持太阳轮杖，圣光弹从举杖帧的轮心出发。两阵营共用模型。

待机时兜帽到支撑靴底的高度与剑士接近。地图主体的各个动作保留原支撑脚底和持杖姿势。[同尺度待机对照](../../../media/art/republic-unit-size/idle-comparison.png)

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Shared_Priest` | `Shared_Priest` | 默认，Priority=0 | [Crown_IdlePreview_Shared_Priest](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Shared_Priest.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 治疗 `Shared_Priest_Healing` | 友军治疗 | `Heal` | 绿色粒子由受疗模型表面向上飘散，生效时播放「竖琴 · 上行」 |
| 圣光弹 `Shared_Priest_HolyBolt` | 远程 / 魔法 | `Holy` | 仅用于主动攻击，静音出手，每跳抵达目标模型中心时触发圣光轻击、集中的光芒和「圣光迸裂」 |
| 法杖敲击 `Shared_Staff_MeleeAttack` | 近战 / 物理 | `Melee` | 可主动攻击，也可在敌人处于合法近战距离且满足其他资格时反击 |

共和国在市民广场完成「异端审判」后，牧师的圣光弹可从上一个命中目标弹向附近最近的可见敌人。每跳命中即发出下一段投射物，上一目标的受击反馈继续播放。整次攻击只消耗一个行动。

共和国在市民广场完成「经院哲学」后，牧师的圣光弹可以攻击更远的首目标。

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

各外观沿自身待机A核对体型、配色和装备；移动为四帧低迈步循环。

| 外观 | 用途 | 实际动画ID | 条件Task与播放 |
| --- | --- | --- | --- |
| `Shared_Priest` | 攻击/治疗候选 | `Shared_Priest_Healing_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Shared_Priest` | 重受击与致死 | `Shared_Priest_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| `Shared_Priest` | 轻受击 | `Shared_Priest_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| `Shared_Priest` | 攻击/治疗候选 | `Shared_Priest_HolyBolt_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Shared_Priest` | 双待机 | `Shared_Priest_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| `Shared_Priest` | 疲劳待机 | `Shared_Priest_Fatigue` | 疲劳时双帧循环；每帧0.8秒 |
| `Shared_Priest` | 攻击/治疗候选 | `Shared_Priest_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Shared_Priest` | 攻击/治疗候选 | `Shared_Priest_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Shared_Priest` | 低迈步移动 | `Shared_Priest_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时低头前倾，抱住经书并以接地太阳轮杖支撑。两张独立完整姿态通过头肩与胸部的小幅变化表达呼吸，沿普通待机A核对服饰、体型、配色与装备；所属阵营回合开始恢复普通待机。攻击、移动及受击继续使用原动作，结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/shared-priest-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/shared-priest-all-poses.png)为同尺度Edit Mode生产Controller采样，含左右镜像及红蓝阵营染色。

待机在抱经书持太阳轮杖的两张相近姿态之间停留交替。移动使用接触、过步、对侧接触、对侧过步四帧，低位双脚与袍褶、圣带配合交换前后承重，祭衣保持踝长。法杖、经书、手部及头身体积保持；每帧0.3秒，循环仍为1.2秒，原脚步声保留在0与0.6秒。[四帧双向对照](../../../media/art/unit-four-frame-movement/shared-priest.png)为Edit Mode生产Controller采样。

治疗采用单张生效人物姿态，Shader 按受疗模型当前帧的透明轮廓生成向上飘散的绿粒。圣光弹和模型中心的金白色光芒均由 Shader 绘制，圣光轻击沿目标轮廓展开。杖击按近战候选选择单姿态，位移、虚影与声音沿正式表现配置。轻重受击分别使用原姿态，致死复用重受击并渐隐，结束后恢复当前站立状态。治疗音效采用原调的 CC0 片段。[ivanmilic · Ascending Harp](https://freesound.org/people/ivanmilic/sounds/513855/)

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Shared_Priest_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Shared_Priest_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_PRI](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_PRI.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Shared_Priest/Movement/`。运行图为对应`Assets/Resources/`目录；正式作者资产为各外观的`_Movement.asset`。新增过步整帧生图，无肢体拼接；新帧按头部与支撑脚底设置Scale/Offset，原模型布局保留。

疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Shared_Priest_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-PRI-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/infantry-casters-prompts.json)保留八张原图制作记录。
