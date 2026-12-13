# 剑士

## 1. 基本信息与一句话描述

配置ID：`Empire_Swordsman`。阵营：帝国。

> 新兵初入军营，常跟着久经战阵的剑士操练。<br>
> 剑士凭重甲和盾牌稳守前线，以长剑近身劈砍，对敌军步兵伤害更高。

名称键：`CROWN_UNIT_IMP_SWD_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_SWD_DESCRIPTION`。

## 2. 单位定位

重甲持盾近战中坚，适合正面交锋和对付步兵；没有独立远程攻击。

## 3. 外观与武装

一手握长剑，另一手持绯红冠纹盾。暗砖红罩衣沿肩、胸和腰带呈不同方向的褶面，象牙滚边区分短袍下缘。前臂钢片、手套及翻口马靴沿待机的人体比例绘制，过步时保留抬剑与护胸的盾位。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_Swordsman` | `Empire_Swordsman` | 默认；Priority=0 | [Crown_IMP_SWD_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_SWD_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 长剑斩击 `Empire_Swordsman_PrimaryAttack` | 近战 / 物理 | `Primary` | 对Infantry有攻击加成。 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 重受击与致死 | `Empire_Swordsman_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| 轻受击 | `Empire_Swordsman_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Empire_Swordsman_Idle` | `CrownAnimationNotMoving`；双姿态按停留间隔交替 |
| 疲劳待机 | `Empire_Swordsman_Fatigue` | 疲劳时双帧循环；每帧0.8秒 |
| 移动 | `Empire_Swordsman_Movement` | `CrownAnimationMoving`；四帧低迈步按移动表现时间循环 |
| 攻击候选 | `Empire_Swordsman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Empire_Swordsman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时低头俯身，以接地长剑支撑，盾牌下垂。两张独立完整姿态通过头肩与胸部的小幅变化表达呼吸，沿普通待机A核对服饰、体型、配色与装备；所属阵营回合开始恢复普通待机。攻击、移动及受击继续使用原动作，结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/empire-swordsman-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/empire-swordsman-all-poses.png)为同尺度Edit Mode生产Controller采样，含左右镜像及红蓝阵营染色。

待机在相近姿态之间停留交替。移动使用接触、过步、对侧接触、对侧过步四张姿态，近远侧腿交换前后与支撑，双脚贴近地面；保留原头身、剑盾和衣甲。每帧0.3秒，循环仍为1.2秒，原脚步声保留在0与0.6秒。[四帧双向对照](../../../media/art/unit-four-frame-movement/empire-swordsman.png)为Edit Mode生产Controller采样。

近战按正式条件选取完整攻击姿态，命中、位移、虚影和声音沿现有表现配置；结束恢复当前站立状态。轻重受击按条件选择，致死复用重受击并渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Swordsman_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Swordsman_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_SWD](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_SWD.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Swordsman/Movement/`；运行图为对应`Assets/Resources/`目录。新增过步为完整人物生图，无身体或肢体拼接；按原画真实长宽、头盔与支撑脚底设置新帧Scale/Offset，模型布局保留。

疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Empire_Swordsman_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-SWD-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/infantry-casters-prompts.json)保留八张原图制作记录。
