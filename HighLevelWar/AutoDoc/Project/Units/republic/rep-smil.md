# 持剑民兵

## 1. 基本信息与一句话描述

配置ID：`Republic_SwordMilitia`。阵营：共和国。

一句话描述：街巷中的市民拿起剑盾，加入保卫共和国的行列。他们以较低的补给负担提供近战兵力，适合铺开防线。

名称键：`CROWN_UNIT_REP_SMIL_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_SMIL_DESCRIPTION`。

## 2. 单位定位

基础剑盾步兵，适合铺开近战防线和占领；不具备长柄反骑的专属攻击加成。

## 3. 外观与武装

蓝白布衣与钢盔，圆盾配单手剑，保持轻步兵轮廓。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_SwordMilitia` | `Republic_SwordMilitia` | 默认；Priority=0 | [Crown_REP_SMIL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_SMIL_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 主攻击 `Republic_SwordMilitia_PrimaryAttack` | 近战 / 物理 | `Primary` | 对Infantry有攻击加成； |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以原待机A作为体型、配色和装备基准。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 重受击与致死 | `Republic_SwordMilitia_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单帧；致死复用并渐隐 |
| 轻受击 | `Republic_SwordMilitia_HitReaction_Light` | `CrownAnimationLightHit`；单帧 |
| 双待机 | `Republic_SwordMilitia_Idle` | `CrownAnimationNotMoving`；双姿态按随机停留间隔交替 |
| 移动 | `Republic_SwordMilitia_Movement` | `CrownAnimationMoving`；独立低迈步双帧按移动表现时间循环 |
| 近战攻击候选 | `Republic_SwordMilitia_PrimaryAttack_Heavy` | `CrownAnimationNotMoving`；单帧；非循环 |
| 近战攻击候选 | `Republic_SwordMilitia_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧；非循环 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

待机双姿态保持相近站姿，按停留间隔交替。移动使用开步与交叉步，交换整条腿的前后与承重，低迈步且不抬膝；钢盔、灰胡茬、半指皮手套、单手剑和圆盾保持一致。脚步声音沿原事件内容随移动帧触发。移动按每0.6秒的双帧保持稳定步态。

近战接触时按正式条件从攻击候选选择一个完整姿态，位移与虚影沿已有表现配置；声音沿帧事件触发，结束恢复当前站立状态。轻重受击使用各自姿态、声音和位移/虚影，致死复用重受击并渐隐。

## 9. 配置与资源索引

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_SMIL](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_SMIL.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_SwordMilitia/Movement/`；运行图为对应`Assets/Resources/`目录，作者资产为`Republic_SwordMilitia_Movement.asset`。整帧参考原外观重新绘制，按完整头盔与靴底配准，Frame.Scale及模型布局保持原值。
