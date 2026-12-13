# 骑士

## 1. 基本信息与一句话描述

配置ID：`Empire_Knight`。阵营：帝国。

> 骑士从各处封地赶来，宣誓效忠帝国。<br>
> 他们以骑枪突刺，近战伤害高。重甲和护盾使他们适合从正面突破敌阵。

名称键：`CROWN_UNIT_IMP_KNT_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_KNT_DESCRIPTION`。

## 2. 单位定位

重甲盾骑兵，兼有护盾与长枪，承担正面冲击和抗线；地面骑乘的机动与空中单位不同。

## 3. 外观与武装

骑手戴与弓箭手同式的可露出眼鼻的钢盔，身披重甲，乘深鬃长尾的棕色战马。披风、白边马衣和冠盾按阵营染色。长枪的枪尖与柄尾沿动作枪轴配准。平刺的后杆从前臂下方露出，上挑时后杆斜落至腰侧，两张均可见圆木柄尾。冲锋时长枪沿握点水平前伸，保留较长的前伸段和可见柄尾。[普攻枪杆同尺度对照](../../../media/art/empire-charge/knight-attack-lance-rear.png)。冲锋和冲锋推击共用一帧。平枪姿态沿用待机 A 的暗砖红织物、暖灰哑光钢、棕皮和木杆色阶，披风下沿、马腿、马蹄和长枪保留深棕轮廓。[冲锋与待机材质对照](../../../media/art/empire-charge/knight-charge-idle-material.png)。[六张长枪修复帧同尺度对照](../../../media/art/empire-charge/knight-lance-restoration.png)。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_Knight` | `Empire_Knight` | 默认；Priority=0 | [Crown_IMP_KNT_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_KNT_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 骑枪突刺 `Empire_Knight_PrimaryAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 倒刺 `technology-empire-barbs` | 被动 | 长柄单位的近战物理攻击增加对骑兵或飞行目标的伤害。 | 科技「倒刺」`empire-barbs`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

| 冲锋！ `empire-charge` | 主动 | 选择正交方向沿平地冲锋，首个敌我单位停止，按距离提高面板攻击伤害；树林或长柄目标反伤，敌军尝试后退；消耗攻击行动。 | 科技「冲锋！」`empire-charge`完成后，当前与以后招募的本方骑士获得 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以原待机A核对骑手、马匹、服装及武器；移动使用独立低迈步四帧。

| 用途 | 实际动画ID | 条件Task与播放 |
| --- | --- | --- |
| 重受击与致死 | `Empire_Knight_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| 轻受击 | `Empire_Knight_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| 双待机 | `Empire_Knight_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| 疲劳待机 | `Empire_Knight_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 骑乘移动 | `Empire_Knight_Movement` | `CrownAnimationMoving`；独立四帧按移动表现时间循环 |
| 近战候选 | `Empire_Knight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |
| 近战候选 | `Empire_Knight_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，按条件选取 |

| 冲锋平枪 | `Empire_Knight_Charge` | `CrownAnimationNotMoving`；独立平枪单帧，起步虚影放大并加速直线位移 |
| 冲锋命中虚影 | `Empire_Knight_ChargePush` | `CrownAnimationNotMoving`；复用同一平枪姿态，虚影随目标后退并渐隐 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时骑手低头伏向马颈，持矛与盾保持，坐骑静立并略低头。两张独立完整姿态以头肩和胸部小幅变化表达喘息；普通待机A为衣甲、体型、颜色及装备参照。所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/empire-knight-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/empire-knight-all-poses.png)均为固定镜头、同尺度Edit Mode生产Controller采样；后者含左右镜像和红蓝染色。

待机在相近完整骑乘姿态之间停留交替。移动保持骑手坐姿、衣甲、马具和持械，马匹前腿、后腿两组分别交换近远侧的前后与承重，四蹄低迈步，不高抬膝或扬蹄。腿部从肩/髋经膝/跗关节至蹄连续，蹄毛标记随所属腿保持；骑靴始终在马镫内，缰绳连接握点和笼头。脚步声音沿原事件内容随移动帧触发，移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

近战接触时按正式条件从攻击组选择原有完整姿态；候选名称不划分伤害轻重。前探位移、虚影及声音沿已有配置，结束恢复当前站立状态。轻重受击使用各自原姿态和声音，致死复用重受击并渐隐。

冲锋开始立即切换独立完整平枪姿态：枪杆水平、后段置于腋下，骑手俯身，马匹伸展前冲；加速移动与起步虚影放大同时开始，到达停止格即进入撞击表现。命中敌人的一刻显示伤害，敌人立即转向面对骑士，同时受击并沿冲锋方向后退；冲锋越远，击退距离越长，骑士本体留在停止格，平枪虚影在命中时按冲锋距离增加放大幅度，并沿敌人位移渐隐；击退受阻则敌人仍在原格播放受击后退、虚影原地淡出；存活与致死共用一次受击过程，存活恢复待机，致死使用重受击并渐隐，不追加死亡动画。没有新增技能音效，结束恢复原待机。动画参数来自正式作者资产的表现Task配置。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Knight_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Knight_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 冲锋规则图 | [扫描与效果图集](../../../Task/TaskGraph/CrownSkillCharge.md)；范围与效果共享扫描配置，距离输出供图内倍率与击退计算 |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_IMP_KNT](../../../../Assets/Resources/Crown/Art/Units/Crown_IMP_KNT.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Knight/Movement/`；运行图为对应`Assets/Resources/`目录。[移动作者资产](../../../../Assets/Resources/Crown/Data/Animations/Empire_Knight_Movement.asset)保留原ID与动作组，模型布局保持原值，新增帧单独按身体地标配准。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Empire_Knight](../../../media/art/unit-four-frame-movement/empire-knight.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

冲锋原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Knight/Crown_IMP_KNT_Charge.png`；运行图使用同相对目录。正式[冲锋动画](../../../../Assets/Resources/Crown/Data/Animations/Empire_Knight_Charge.asset)与[命中虚影动画](../../../../Assets/Resources/Crown/Data/Animations/Empire_Knight_ChargePush.asset)分别接入表现图；[同尺度正式帧对照](../../../media/art/empire-charge/knight-lance-official-poses.png)覆盖双待机、四张移动帧、疲劳、普攻、冲锋与推击、轻重受击和红蓝双向。

疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Empire_Knight_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-KNT-Fatigue/`，运行帧位于对应`Assets/Resources/`镜像目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/knight-militia-prompts.json)保留逐帧来源。
