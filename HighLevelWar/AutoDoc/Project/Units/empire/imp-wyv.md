# 飞龙骑士

## 1. 基本信息与一句话描述

配置ID：`Empire_WyvernKnight`。阵营：帝国。

> 帝国骑手历经严苛训练，才驾驭得了凶悍的飞龙。<br>
> 他们能飞越障碍和敌军前排，用阔剑袭击后方目标。厚甲使他们能持续近战。

名称键：`CROWN_UNIT_IMP_WYV_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_WYV_DESCRIPTION`。

## 2. 单位定位

重装空中近战，用于越过地形投入交锋；占两格，仍以剑击接战而非远程喷吐。

## 3. 外观与武装

骑手持剑和绯红冠盾，八张主体姿态采用同一款全封闭钢盔。待机、移动及战斗姿态以深棕描边勾勒翼尖、龙颈和长尾，灰橄榄鳞片、暖棕翼膜和钢甲以材质明暗区分。下拍时近翼经过身体前方，远翼从胸腹后露出。阵营染色作用于骑手的披风、罩衣和盾面。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_WyvernKnight` | `Empire_WyvernKnight` | 默认；Priority=0 | [Crown_IMP_WYV_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_WYV_Preview.png) |

## 4. 攻击与特殊行为

待机按普通单位的停留节奏交替展示上下翼姿态；移动复用同一套完整帧，按移动表现时间每0.6秒交替，跨格不重置，骑手与坐骑的身体配准及朝向保持一致。

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 飞龙阔剑 `Empire_WyvernKnight_SwordAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

马厩科技猎杀（empire-hunt）授予同名技能，同时获得 20 SP 上限和每回合 5 SP 自然回复。消耗 20 SP，选择 3 格内的敌人，自动飞到目标身旁最近的合法位置。Empire_WyvernKnight_Hunt 取当前飞龙阔剑伤害，基础 20～28。击杀目标可重新移动和攻击，未击杀消耗行动。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

Empire_WyvernKnight_Pounce 以双待机构成两次振翅，随后切换 Crown_IMP_WYV_Dive。

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Empire_WyvernKnight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Empire_WyvernKnight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Empire_WyvernKnight_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Empire_WyvernKnight_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Empire_WyvernKnight_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 疲劳待机 | `Empire_WyvernKnight_Fatigue` | 疲劳时双帧循环，每帧0.4秒 |
| 移动 | `Empire_WyvernKnight_Movement` | `CrownAnimationMoving`；双帧按移动表现时间循环 |

## 8. 动画剧本

猎杀时留在原格连续振翅升空，收翼俯冲到敌军身旁后再执行近战。使用左右镜像，按出发点和落点计算位移。

疲劳时骑手低头俯向鞍颈并放低剑，飞龙低头慢拍膜翼，双后爪收拢悬空。独立双帧以头肩/胸部及相应翼姿的小幅变化表达喘息，逐张沿普通待机A核对服装、体型、配色和装备；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/empire-wyvern-knight-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/empire-wyvern-knight-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，含左右镜像及红蓝染色。 疲劳每帧0.4秒，以坐骑胸腹/肩背保持悬空锚点，翼尖、蹄爪与尾部随姿态保留，不吸附地面。

移动复用上下翼两张完整姿态，按移动表现时间每0.6秒交替；身体、羽翼或翼膜及骑乘装备保持同一配准。

闲置在双待机之间停留交替。移动以每0.6秒的两张完整姿态交替；动作与受击结束后沿当前状态恢复姿态。普通攻击使用条件允许的单姿态候选，声音沿正式动画事件触发；技能和命中表现见本单位攻击与技能章节。致死复用重受击并渐隐，主体图片不烘焙程序位移或虚影。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次双足飞龙叫声，资源键为`Crown_Death_Wyvern`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_WyvernKnight_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_WyvernKnight_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Empire_WyvernKnight_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-WYV-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/flying-mounts-guard-assassin-prompts.json)保留八帧最终提示词、引用原图及修正来源。

疲劳仍持续扇动双翼：A下拍、B明显上拍，每帧0.4秒循环；头部/骑手保持疲态，躯干保持悬空位置。[上拍修正来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/wing-correction-prompts.json)。
