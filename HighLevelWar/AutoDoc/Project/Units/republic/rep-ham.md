# 战锤兵

## 1. 基本信息与一句话描述

配置ID：`Republic_WarhammerInfantry`。阵营：共和国。

> 共和国的工匠常拿旧甲试新锤。<br>
> 战锤兵身披重甲，近战重击无视目标一半护甲。研究破甲锤后，攻击原始护甲不低于5点的敌人时获得一层优势。

名称键：`CROWN_UNIT_REP_HAM_DISPLAYNAME`；描述键：`CROWN_UNIT_REP_HAM_DESCRIPTION`。

## 2. 单位定位

战锤兵擅长近战破甲，研究「破甲锤」后对原始护甲不低于5点的敌人获得一层优势。基础护甲达到「铁匠行会」门槛，研究后获得护甲加成。

## 3. 外观与武装

露面钢盔、蓝白重甲与双手战锤。各姿态保留深棕外缘，以哑光钢片、蓝布褶面和棕皮绑带区分材质，短高光沿甲片弧面收束。战锤保留两块错位方形锤头、背侧尖刺及金属柄尾；锤柄为同一直轴，双手拇指与四指对握，让木柄穿过虎口，不能贴在拳背或悬在掌边。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_WarhammerInfantry` | `Republic_WarhammerInfantry` | 默认；Priority=0 | [Crown_REP_HAM_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_HAM_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 战锤重击 `Republic_WarhammerInfantry_PrimaryAttack` | 近战 / 物理 | `Primary` | 穿甲攻击，由现有构建入口计算目标护甲折减； |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 破甲锤 `technology-republic-armor-shred` | 被动 | 战锤兵攻击原始护甲不低于5点的敌人时获得一层优势。 | 科技「破甲锤」`republic-armor-shred`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

| 用途 | 正式动画ID | 条件与播放 |
| --- | --- | --- |
| 重受击与致死 | `Republic_WarhammerInfantry_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Republic_WarhammerInfantry_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 双待机 | `Republic_WarhammerInfantry_Idle` | `CrownAnimationNotMoving`；两张自然站姿按停留间隔交替 |
| 疲劳待机 | `Republic_WarhammerInfantry_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 移动 | `Republic_WarhammerInfantry_Movement` | `CrownAnimationMoving`；四张独立低迈步姿态按表现时间循环 |
| 下劈候选 | `Republic_WarhammerInfantry_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态；在同一Primary组内按合法条件选取 |
| 上挑候选 | `Republic_WarhammerInfantry_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态；在同一Primary组内按合法条件选取 |

详见[动画剧本](#8-动画剧本)。

## 8. 动画剧本

疲劳时双手扶接地长柄战锤喘息，保持方锤面与背镐。双帧沿普通待机A核对主体比例、衣甲或羽色、武装与配件；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/republic-warhammer-infantry-fatigue-native-frames.png)及[全部姿态对照](../../../media/art/fatigue/republic-warhammer-infantry-all-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，后者覆盖左右镜像与红蓝染色。 以头肩/胸部小幅变化表达呼吸，支撑靴底沿正式帧偏移配准。

- 待机：两张持锤站姿交替，一张屈膝待战，另一张稍站直；保持同一体型、衣甲和哑光材质，双手持续虎口包握直柄。
- 移动：近远腿和膝胫甲真实交换前后与承重，短步贴地、不高抬脚或抬膝，双手与战锤稳定；移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。
- 攻击：上挑结束于右上，细风痕沿身体右侧向上收束到锤头；下劈结束于右下，风痕由右上沿右侧向下收束到锤头，不从左上斜穿身体。两手虎口包握，后手外保留完整柄尾，锤头、直柄及风痕不遮住握点。命中、双方位移、图层、声音和攻击虚影沿原近战表现配置，结束恢复当前站立。
- 受击与结束：轻重受击以不同后仰和屈膝表达受创，双手不松脱；致死复用重受击并渐隐，受击声音、虚影及回收沿原表现配置。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_WarhammerInfantry_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_WarhammerInfantry_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_REP_HAM](../../../../Assets/Resources/Crown/Art/Units/Crown_REP_HAM.png) |

完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/HammerPolish/`与`Republic_WarhammerInfantry/`，运行帧为对应`Assets/Resources/`路径；`Movement/`保存独立四移动帧。动画参数仍由正式.asset维护，模型MapSize/MapOffset保留，新增帧单独按身体地标配准，原图按身体地标和原支撑脚底登记。完整重绘与风痕提示词保存在`ArtSources/Animations/FrameBakeSources/two-frame-movement-2026-11-01/hammer-all-redraw-idle-a-prompt.txt`、`hammer-all-redraw-prompts.json`、`hammer-attack-body-prompts.json`和`hammer-down-right-wind-prompt.txt`。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_WarhammerInfantry](../../../media/art/unit-four-frame-movement/republic-warhammerinfantry.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


本外观疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Republic_WarhammerInfantry_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/REP-HAM-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/heavy-infantry-falcon-prompts.json)保留最终八帧提示词和来源。
