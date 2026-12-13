# 持剑民兵

## 1. 基本信息与一句话描述

配置ID：`Republic_SwordMilitia`。阵营：共和国。

> 昨天还在街头做买卖的邻人，今天便成了民兵。<br>
> 他们用剑盾近战，对步兵伤害更高。征募所需粮食较少，便于补充前线兵力。

名称键：`CROWN_UNIT_REP_SMIL_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_SMIL_DESCRIPTION`。

## 2. 单位定位

基础剑盾步兵，适合铺开近战防线和占领；不具备长柄反骑的专属攻击加成。

## 3. 外观与武装

亮蓝布衣与围巾、米白镶边、钢灰头盔与盾框，圆盾配单手剑，保持原有结实体型与轻步兵轮廓。棕色皮手套完整包覆手指、拇指与手掌；全部姿态采用与持矛民兵一致的简洁绘画明暗和配色。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_SwordMilitia` | `Republic_SwordMilitia` | 默认；Priority=0 | [Crown_REP_SMIL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_SMIL_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 挥剑劈砍 `Republic_SwordMilitia_PrimaryAttack` | 近战 / 物理 | `Primary` | 对Infantry有攻击加成； |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以待机A `Crown_REP_SMIL_Idle_Flat_01` 作为体型、配色和装备基准；双待机、双移动、两种攻击及轻重受击均为同风格完整透明帧，保留既有身形与动作配准。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 重受击与致死 | `Republic_SwordMilitia_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单帧；致死复用并渐隐 |
| 轻受击 | `Republic_SwordMilitia_HitReaction_Light` | `CrownAnimationLightHit`；单帧 |
| 双待机 | `Republic_SwordMilitia_Idle` | `CrownAnimationNotMoving`；双姿态按随机停留间隔交替 |
| 疲劳待机 | `Republic_SwordMilitia_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 移动 | `Republic_SwordMilitia_Movement` | `CrownAnimationMoving`；独立低迈步四帧按移动表现时间循环 |
| 近战攻击候选 | `Republic_SwordMilitia_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧；非循环 |
| 近战攻击候选 | `Republic_SwordMilitia_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧；非循环 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时低头屈膝，以接地单手剑支撑，另一臂保留圆盾。两张独立完整姿态以头肩和胸部小幅变化表达喘息；普通待机A为衣甲、体型、颜色及装备参照。所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-sword-militia-fatigue-native-frames.png)使用固定镜头、同尺度的 Edit Mode 生产 Controller 采样。

待机双姿态保持相近站姿，按停留间隔交替。移动使用开步与交叉步，交换整条腿的前后与承重，低迈步且不抬膝；钢盔、灰胡茬、闭指皮手套、单手剑和圆盾保持一致。脚步声音沿原事件内容随移动帧触发。移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

近战接触时按正式条件选择上挑或下劈。上挑使用中性灰白剑风。下劈时肩臂自然收在圆盾后，蓝白剑风从头顶上方沿原挥砍弧线收窄至剑尖。位移与虚影沿已有表现配置，声音沿帧事件触发，结束恢复当前站立状态。轻重受击使用各自姿态、声音和位移/虚影，致死复用重受击并渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_SwordMilitia_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_SwordMilitia_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_SMIL](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_SMIL.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_SwordMilitia/Movement/`；运行图为对应`Assets/Resources/`目录，作者资产为`Republic_SwordMilitia_Movement.asset`。整帧参考原外观重新绘制，按完整头盔与靴底配准，模型布局保持原值，新增帧单独按身体地标配准。

双待机与受击原图位于 `ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-SMIL/`，攻击原图位于相邻 `Republic_SwordMilitia/`。攻击运行帧为[上挑](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Republic_SwordMilitia/Crown_REP_SMIL_Pose_PrimaryAttack_01.png)和[下劈](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Republic_SwordMilitia/Crown_REP_SMIL_Pose_PrimaryAttack_02.png)。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_SwordMilitia](../../../media/art/unit-four-frame-movement/republic-swordmilitia.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_SwordMilitia_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-SMIL-Fatigue/`，运行帧位于对应`Assets/Resources/`镜像目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/knight-militia-prompts.json)保留逐帧来源。
