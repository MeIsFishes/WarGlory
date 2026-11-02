# 剑士

## 1. 基本信息与一句话描述

配置ID：`Empire_Swordsman`。阵营：帝国。

一句话描述：经历战阵的剑士披上重甲，成为帝国步兵的中坚。他们适合正面近战，用坚实的防护顶住敌军。

名称键：`CROWN_UNIT_IMP_SWD_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_SWD_DESCRIPTION`。

## 2. 单位定位

重甲持盾近战中坚，适合正面交锋和对付步兵；没有独立远程攻击。

## 3. 外观与武装

钢盔、重甲与红白布衣；一手长剑、一手冠纹盾。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_Swordsman` | `Empire_Swordsman` | 默认；Priority=0 | [Crown_IMP_SWD_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_SWD_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 主攻击 `Empire_Swordsman_PrimaryAttack` | 近战 / 物理 | `Primary` | 对Infantry有攻击加成。 |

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
| 移动 | `Empire_Swordsman_Movement` | `CrownAnimationMoving`；独立低迈步双帧按移动表现时间循环 |
| 攻击候选 | `Empire_Swordsman_PrimaryAttack_Heavy` | `CrownAnimationNotMoving`；单姿态候选 |
| 攻击候选 | `Empire_Swordsman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

待机在相近姿态之间停留交替。移动使用开步和交叉步两张低迈步姿态，近远侧腿交换前后与支撑，双脚贴近地面；保留原头身、剑盾、衣甲与配准，移动按每0.6秒的双帧保持稳定步态。

近战按正式条件选取完整攻击姿态，命中、位移、虚影和声音沿现有表现配置；结束恢复当前站立状态。轻重受击按条件选择，致死复用重受击并渐隐。

## 9. 配置与资源索引

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_SWD](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_SWD.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Swordsman/Movement/`；运行图为对应`Assets/Resources/`目录。新帧保留原上半身、剑盾及衣料，只替换低迈步腿部；沿原画布精度导入。
