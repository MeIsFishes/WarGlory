# 持弩民兵

## 1. 基本信息与一句话描述

配置ID：`Republic_CrossbowMilitia`。阵营：共和国。

一句话描述：民兵在城墙上练习弩术，如今将弩机带往野战。他们能从后排射击并压制飞行目标，射击后需要装填。

名称键：`CROWN_UNIT_REP_XMIL_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_XMIL_DESCRIPTION`。

## 2. 单位定位

后排弩兵与对空火力，科技可补充塔盾外形和主动装填；射击后受武器装填限制，近战使用短刀。

## 3. 外观与武装

蓝色兜帽、浅色布衣与腰包；远程双手持弩，近战把弩贴背并换用短刀。塔盾科技另选塔盾模型；移动时以肩带背负巨盾，盾背贴在身体后背，双手仍持弩。盾面朝外背离镜头，当前前侧视角主要露窄侧边，不展开盾面或内侧木背。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_CrossbowMilitia` | `Republic_CrossbowMilitia` | 默认；Priority=0 | [Crown_REP_XMIL_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_XMIL_Preview.png) |
| `Republic_CrossbowMilitia_TowerShield` | `Republic_CrossbowMilitia_TowerShield` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;Technology,string,republic-tower-shield；Priority=10 | [Crown_REP_XMIL_TowerShield_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_XMIL_TowerShield_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 弩箭射击 `Republic_CrossbowMilitia_PrimaryAttack` | 远程 / 物理 | `Primary` | 射后有装填限制；间接射击；对Flying有攻击加成； |
| 小刀攻击 `Shared_Dagger_MeleeAttack` | 近战 / 物理 | `Melee` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 重装填 `reload` | 主动 | 消耗SP，立即清除装填状态；不消耗攻击动作，须先有装填状态。 | 科技「工业行会」`republic-industrial-guild`研究完成，单位满足筛选条件；主动点击施放；需要AttackBlocked装填状态 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

各外观沿自身待机A核对体型、配色和装备；移动为独立低迈步四帧。

| 外观 | 用途 | 实际动画ID | 条件Task与播放 |
| --- | --- | --- | --- |
| `Republic_CrossbowMilitia` | 重受击与致死 | `Republic_CrossbowMilitia_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| `Republic_CrossbowMilitia` | 轻受击 | `Republic_CrossbowMilitia_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| `Republic_CrossbowMilitia` | 双待机 | `Republic_CrossbowMilitia_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| `Republic_CrossbowMilitia` | 疲劳待机 | `Republic_CrossbowMilitia_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| `Republic_CrossbowMilitia` | 攻击/治疗候选 | `Republic_CrossbowMilitia_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Republic_CrossbowMilitia` | 攻击/治疗候选 | `Republic_CrossbowMilitia_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Republic_CrossbowMilitia` | 低迈步移动 | `Republic_CrossbowMilitia_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |
| `Republic_CrossbowMilitia` | 攻击/治疗候选 | `Republic_CrossbowMilitia_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Republic_CrossbowMilitia` | Presentation | `Republic_CrossbowMilitia_Reload` | `CrownAnimationAlways`；按正式配置 |
| `Republic_CrossbowMilitia_TowerShield` | 重受击与致死 | `Republic_CrossbowMilitia_TowerShield_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用重受击并渐隐 |
| `Republic_CrossbowMilitia_TowerShield` | 轻受击 | `Republic_CrossbowMilitia_TowerShield_HitReaction_Light` | `CrownAnimationLightHit`；单姿态；致死复用重受击并渐隐 |
| `Republic_CrossbowMilitia_TowerShield` | 双待机 | `Republic_CrossbowMilitia_TowerShield_Idle` | `CrownAnimationNotMoving`；随机停留交替 |
| `Republic_CrossbowMilitia_TowerShield` | 疲劳待机 | `Republic_CrossbowMilitia_TowerShield_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| `Republic_CrossbowMilitia_TowerShield` | 攻击/治疗候选 | `Republic_CrossbowMilitia_TowerShield_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Republic_CrossbowMilitia_TowerShield` | 攻击/治疗候选 | `Republic_CrossbowMilitia_TowerShield_MeleeAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |
| `Republic_CrossbowMilitia_TowerShield` | 低迈步移动 | `Republic_CrossbowMilitia_TowerShield_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |
| `Republic_CrossbowMilitia_TowerShield` | 攻击/治疗候选 | `Republic_CrossbowMilitia_TowerShield_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态，非循环 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时俯身倚在塔盾上，弩置于盾顶休整，裸手和盾弩保持完整。双帧沿普通待机A核对主体比例、衣甲或羽色、武装与配件；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-crossbow-militia-tower-shield-fatigue-native-frames.png)及[全部姿态对照](../../../media/art/fatigue/republic-crossbow-militia-tower-shield-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，后者覆盖左右镜像与红蓝染色。 以头肩/胸部小幅变化表达呼吸，支撑靴底沿正式帧偏移配准。

普通外观疲劳时前倾扶腿喘息，另一只裸手持向下放低的弩。两张独立完整姿态以头肩和胸部小幅变化表达喘息；普通待机A为衣甲、体型、颜色及装备参照。所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-crossbow-militia-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/fatigue/republic-crossbow-militia-all-poses.png)均为固定镜头、同尺度Edit Mode生产Controller采样；后者含左右镜像和红蓝染色。 普通与塔盾变体分别使用独立疲劳双帧。

普通与塔盾外观各自使用相近双待机；移动使用各自新绘的开步和交叉步，髋—膝—踝连接及近远腿的前后遮挡真实交换，靴子贴近地面。兜帽、长护腕、裸手、腰包和弩的弦矢保持；巨盾移动时通过肩带贴背携带，盾背贴合弩手后背，盾面朝外背离镜头，当前视角以窄侧边和身体遮挡表示，双腿完整可见。站立及其他动作仍沿各自原图持盾。脚步声随帧触发，移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。

远程采用无剑风的单张离弦姿态，射手留在原位，独立弩矢按既有弹道抵达后触发目标受击；近战贴背弩、持小刀，按条件选择单张候选，位移、虚影和声音沿近战配置。装填限制属于武器与技能规则，切换移动姿态不另行结算装填。轻重受击使用各自原姿态，致死复用重受击并渐隐；结束恢复当前站立状态。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_CrossbowMilitia_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_CrossbowMilitia_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_XMIL](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_XMIL.png) |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_CrossbowMilitia/Movement/`；`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Republic_CrossbowMilitia_TowerShield/Movement/`。运行图为对应`Assets/Resources/`目录；正式作者资产为各外观的`_Movement.asset`，保留原Frame.Scale与模型布局。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_CrossbowMilitia](../../../media/art/unit-four-frame-movement/republic-crossbowmilitia.png)、[Republic_CrossbowMilitia_TowerShield](../../../media/art/unit-four-frame-movement/republic-crossbowmilitia-towershield.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_CrossbowMilitia_Fatigue.asset)。完整源图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-XMIL-Fatigue/`，运行帧位于对应`Assets/Resources/`镜像目录；[生成提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/knight-militia-prompts.json)保留逐帧来源。

本外观疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_CrossbowMilitia_TowerShield_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-XMIL-TowerShield-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/heavy-infantry-falcon-prompts.json)保留最终八帧提示词和来源。
