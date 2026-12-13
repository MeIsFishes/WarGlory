# 长矛兵

## 1. 基本信息与一句话描述

配置ID：`Empire_Spearman`。阵营：帝国。

> 各地征来的壮丁，入营先学持盾列阵。<br>
> 他们凭借护甲和盾牌掩护后排弓手，长矛突刺对骑兵和飞行单位尤其有效。

名称键：`CROWN_UNIT_IMP_SPR_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_SPR_DESCRIPTION`。

## 2. 单位定位

盾甲前排和反骑骨干，为弓手争取射击空间；移动方式为步行，依赖队列推进。

## 3. 外观与武装

暗砖红制服与披肩、暖象牙白滚边和冠纹、深灰钢盔与上臂袖层、棕色皮革。当前使用有细微纤维纹理的哑光羊毛，肩、腰和膝处的褶皱与钢盔的短边缘高光各自成组。棕色长筒皮手套连续包覆前臂、手腕和手掌，前臂没有额外钢制护板。一手冠纹盾护胸，一手平持长矛。攻击完整帧以待机为体型、配色和材质基准；上挑采用正常臂长，通过转肩、侧身和伸肘将直矛向前上方挑出。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_Spearman` | `Empire_Spearman` | 默认；Priority=0 | [Crown_IMP_SPR_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_SPR_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 长矛突刺 `Empire_Spearman_PrimaryAttack` | 近战 / 物理 | `Primary` | 对骑兵或飞行单位有攻击加成；目标同时属于两类时，同组加成只计算一次。 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 倒刺 `technology-empire-barbs` | 被动 | 长柄单位的近战物理攻击增加对骑兵或飞行目标的伤害。 | 科技「倒刺」`empire-barbs`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

本外观以`Crown_IMP_SPR_Idle_Flat_01`为体型、装备与长矛基准。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 双待机 | `Empire_Spearman_Idle` | `CrownAnimationNotMoving`；双姿态交替 |
| 疲劳双待机 | `Empire_Spearman_Fatigue` | `CrownAnimationNotMoving`；疲劳时自动选择独立双帧，所属回合开始恢复普通待机 |
| 移动 | `Empire_Spearman_Movement` | `CrownAnimationMoving`；独立四帧按移动表现时间循环 |
| 前刺 | `Empire_Spearman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧 |
| 向前上挑 | `Empire_Spearman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单帧 |
| 轻受击 | `Empire_Spearman_HitReaction_Light` | `CrownAnimationLightHit`；单帧 |
| 重受击与致死 | `Empire_Spearman_HitReaction_Heavy` | `CrownAnimationHeavyHit`；致死复用并渐隐 |

两种攻击姿态是同组候选，不按伤害轻重区分。[红方全姿态](../../../media/art/desert-style-18/empire-spearman-red.png)与[蓝方全姿态](../../../media/art/desert-style-18/empire-spearman-blue.png)为生产 Controller 固定镜头的 Edit Mode 运行帧采样，包含左右朝向、双待机、双疲劳、四张移动姿态、两种攻击姿态和两种受击姿态。

## 8. 动画剧本

疲劳待机采用低头前倾、微屈膝与长矛尾端接地支撑的双姿态，另一臂保留冠纹盾，头肩与胸部交替呼吸；脚底与矛尾通过正式帧参数保持共同支撑区，镜像沿现有模型布局。第三轮攻击演出完成后显示疲劳，所属阵营回合开始恢复普通待机；动作及受击恢复沿当前状态选择。已有[固定镜头双向采样](../../../media/art/fatigue/empire-spearman-fatigue-native-frames.png)，自动切换、双帧循环和恢复经过Edit Mode生产Controller验证，未进入游戏。

双待机保持一手握矛、一手持冠纹盾；移动使用接触、经过、对侧接触、对侧经过四张完整低迈步姿态，左右腿交换前后与支撑，双脚贴近地面；原循环速度和脚步声触发时刻保持。近战接触采用前刺或上挑的完整姿态，前探位移和向外扩散虚影由已有表现配置驱动，接触时播放原声音，结束恢复待机，无投射物。

上挑采用全新完整绘制的单帧：躯干侧转、肩部前送，持矛臂以正常上臂与前臂比例自然前伸，把直矛挑向前上方；棕色长筒皮手套包覆前臂至握拳，另一手弯臂握冠纹盾后把手。矛后段沿近侧抬臂下方经过，矛尾从腋下外侧向后露出，上臂位于后杆上方；杆身不横压上臂或穿入躯干。矛尾、唯一握点和完整矛头保持刚性直线，武器沿待机尺度，淡蓝白风痕沿上挑路径收束。见[待机与上挑双向对照](../../../media/art/spear-upswing/empire-spearman-idle-upswing.png)。

轻重受击沿各自完整帧及原位移、虚影和声音配置；致死复用重受击并渐隐。虚影和程序位移未烘焙到主体图中。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Spearman_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Spearman_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 当前来源 |
| --- | --- |
| 单位 / 攻击 / 模型 | Assets/Resources/Crown/Data/ 下 CrownUnitCsvData.csv、CrownAttackCsvData.csv、CrownUnitModelCsvData.csv；ID为 Empire_Spearman、Empire_Spearman_PrimaryAttack、Empire_Spearman |
| 布局 | Assets/Resources/Crown/Data/CrownPresentationData.asset；Empire_Spearman |
| 待机 A 与受击帧 | Crown_IMP_SPR_Idle_Flat_01、Crown_IMP_SPR_Hit_Light_Flat_03、Crown_IMP_SPR_Hit_Heavy_Flat_03 |
| 待机 B 与攻击帧 | Crown_IMP_SPR_Six_Breath（第二待机，保留历史键名）、Crown_IMP_SPR_Six_PrimaryAttack_01、Crown_IMP_SPR_Six_PrimaryAttack_02 |
| 完整原图 / 提示词 | ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-SPR-Six/；ArtSources/Animations/SpearmanSixFrames/ |
| 运行帧 | Assets/Resources/Crown/Art/Units/FlatFrames/IMP-SPR-Six/ 与 IMP-SPR/ 三张待机和受击帧；精度映射见 ArtSources/Animations/manifest.json |
| 技能及科技 | CrownSkillCsvData.csv、CrownTechnologyCsvData.csv 中第6章实际ID |
| 帧浏览工具 | Crown/单位帧预览；中文名/ID查询、模型/动作选择、统一取景及镜像；按动作类型筛选自身姿态，不展示公共逃马散件 |

当前完整姿态与配准参考见第7、8章的固定镜头双向预览；这些图片来自Edit Mode，非正式游戏截图。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Spearman/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Empire_Spearman/Movement/`，与同外观其他动作共用模型布局和运行精度流程。

[四帧移动双向对照](../../../media/art/unit-four-frame-movement/empire-spearman.png)来自生产Controller统一尺度的Edit Mode采样，非游戏截图；两张新增过渡姿态为完整生图，未拼接身体或肢体。
