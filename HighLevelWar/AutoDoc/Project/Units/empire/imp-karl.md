# 卡尔·帝国剑圣

## 1. 基本信息与一句话描述
单位ID `Empire_Karl`，英雄身份 `KARL`，帝国。以环身剑舞、临时护盾、自疗与行动恢复维持前线压力的近战英雄。沿用英雄主城招募及成长规则。

## 2. 英雄定位
近身多目标输出与生存，围绕站位和SP安排剑舞及自由动作；远程压力和持续消耗会限制其作用。

## 3. 外观与武装
每级模型行与VisualId均为`Empire_Karl_Level1`～`Empire_Karl_Level5`，由CrownModelMatch按英雄等级选择。一级锁甲红衣；二级加钢肩甲/胫甲；三级加钢护臂和完整钢战靴；四级开放盔半板甲、布大腿及完整钢战靴；五级闭面全板甲、钢护颈及完整钢战靴。四/五级银灰无锈钢甲保留红肩/红膝。

一至三级使用本级苏格兰剑、长白缠布与单护手；四/五级使用本级完整德国双手大剑，保留主护手、刃侧额外剑格、两者间棕色段、原始长柄与剑首，剑体带有与人物协调的黑色外轮廓。全部等级的普通待机、普通攻击、受击、举剑技能及八向剑舞均采用同级三维剑的完整刚体渲染拼接，武器取自本级同一三维素材，柄刃共轴，手掌/手指按真实持握遮挡；普通挥砍及八向剑舞统一带有后期补绘的淡蓝白剑风，弧线遵循当前剑刃下劈或上挑的真实路径并收束至剑尖；待机、受击和举剑生效姿态不带挥砍剑风。三级起脚背、脚踝、后跟与小腿前后均包覆钢战靴，保留本级膝甲、裤装与腿甲差异。身份胸像为232×232透明`Crown_Karl_Portrait`；等级预览为`Crown_IMP_KARL_Lx_Preview`，各512×512。


五个等级的普通双待机保留原人物与衣甲层，按两手合握范围拼接本级三维剑；一至三级保持短柄余量，四/五级保留完整德国剑的设定柄长。各等级的正式人物帧均在完整透明源图中合成剑体。战场布局对本级待机、移动、攻击、受击及技能姿态统一应用人物与武器的显示比例，并以普通待机 A 的支撑脚定位。地图移动终点虚影使用从该待机原图生成的全身预览及同一布局。

### 每一级外形

| 等级 | 当前衣甲 | 模型 / VisualId | 等级预览 |
| --- | --- | --- | --- |
| 1 | 锁甲红衣、钢盔与皮靴 | `Empire_Karl_Level1` | `Crown_IMP_KARL_L1_Preview` |
| 2 | 沿一级工装增加钢肩甲与胫甲 | `Empire_Karl_Level2` | `Crown_IMP_KARL_L2_Preview` |
| 3 | 增加钢护臂与完整钢战靴 | `Empire_Karl_Level3` | `Crown_IMP_KARL_L3_Preview` |
| 4 | 开放盔与半板甲、红肩红膝、布腿及完整钢战靴 | `Empire_Karl_Level4` | `Crown_IMP_KARL_L4_Preview` |
| 5 | 闭面盔、全板甲、钢护颈及完整钢战靴，红肩红膝 | `Empire_Karl_Level5` | `Crown_IMP_KARL_L5_Preview` |

## 4. 攻击与特殊行为
普通攻击Empire_Karl_PrimaryAttack从本级同一配置的攻击姿态列表中随机选择，帧键与PNG按01～04编号，包含原挥砍、举剑下戳与腰胸高度的横向劈砍；普通攻击为二连击，默认间隔0.6秒，每击从列表抽选且相邻不重复，最后姿态保持1.2秒，不按伤害轻重区分。横斩右侧手从上方正握、左侧手从下方反握，两手均只握剑柄，以肩胯扭转带出横向扫掠剑风。下戳后手握剑柄，前手在低阶以展开的手指和对握拇指包住白色绷带段、高阶握两层护手之间的棕色握持段，剑尖朝右下，剑尖附近带沿剑轴向前刺出的短蓝白剑风。风车剑舞由CrownSkillWindmillSequence声明八向格、对应帧与保持时间，实际结算跳过空格、友军、隐藏及已死亡目标，同一多格敌人只受击一次。仅有效命中形成姿态与时间槽，费用及伤害仍由原技能/攻击入口结算；自由恢复不占攻击次数。

## 5. 天生技能

- 英雄之路 `hero-road`：升级时提高生命、攻击、护盾与SP上限，在偶数等级增加SP恢复；成长百分比在共用乘区相加。
- 英雄坚韧 `hero-tenacity`：本人回合开始恢复生命，达到技能等级门槛后提高恢复量。

- 二连击 `double-strike`：双剑图标提示普通攻击的连续打击特征，无额外结算效果。
- 具装甲胄 `karl-armored`：每英雄等级+1护甲；当前单位等级源改变时重挂同一技能属性来源。
- 风车剑舞 `karl-windmill`：消耗SP及一次攻击行动；周围八格敌人逐目标按剑舞独立配置的基础区间结算物理伤害。

## 6. 可获得技能
- 莫敢近前 `karl-keep-away`，来自 `KARL-KEEP_AWAY`：每个剑舞合法命中获得5临时盾。
- 犁庭扫穴 `karl-devastate`，来自 `KARL-DEVASTATE`：每个伤害事件40%概率在护甲后乘1.5，当前事件使用强化飘字。
- 复苏之风 `karl-second-wind`，来自 `KARL-SECOND_WIND`：自身15～25治疗，0SP，冷却3己方回合，自由动作。
- 动作如潮 `karl-action-surge`，来自 `KARL-ACTION_SURGE`：10SP，恢复本回合完整移动与一次攻击机会，冷却3己方回合，自由动作。
- 不屈意志 `karl-indomitable`，来自 `KARL-INDOMITABLE`：实际受损后存活且生命严格低于30%，获得15临时盾，冷却5己方回合。

## 7. 动画清单

当前五个等级共有155张唯一人物姿态，登记于45个正式动画资产；每级普通攻击资产含四个候选帧，移动为四相整帧，八向剑舞每级16姿态。人物的头胸腰胯与装备按本级原版待机参照，动作中的屈膝与侧倾保持自然高度变化。当前全等级攻击Controller对照见[固定尺度预览](../../../media/art/karl-horizontal-slash/attack-comparison.png)，包含左右朝向与玩家染色。 新增疲劳各级两张独立呼吸帧，原有145张姿态及作者字段保留。


各等级普通攻击列表每次只显示选中的单张完整姿态，受击仍为单帧，双待机自然交替；复苏之风及动作如潮共用本级举剑生效姿态。风车剑舞每级包含八方向各下劈、上挑两张，共16张姿态；由Task按有效挥击选取对应方向，每次施放从下劈开始并与上挑交替。

| 外观 | 实际动画ID | 条件Task | 循环与剧本 |
| --- | --- | --- | --- |
| 等级1 | [Empire_Karl_Level1_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级1 | [Empire_Karl_Level1_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级1 | [Empire_Karl_Level1_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选列表；见第8章 |
| 等级1 | [Empire_Karl_Level1_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级1 | [Empire_Karl_Level1_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级1 | [Empire_Karl_Level1_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级1 | [Empire_Karl_Level1_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级1 | [Empire_Karl_Level1_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级2 | [Empire_Karl_Level2_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级2 | [Empire_Karl_Level2_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级2 | [Empire_Karl_Level2_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选列表；见第8章 |
| 等级2 | [Empire_Karl_Level2_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级2 | [Empire_Karl_Level2_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级2 | [Empire_Karl_Level2_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级2 | [Empire_Karl_Level2_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级2 | [Empire_Karl_Level2_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级3 | [Empire_Karl_Level3_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级3 | [Empire_Karl_Level3_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级3 | [Empire_Karl_Level3_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选列表；见第8章 |
| 等级3 | [Empire_Karl_Level3_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级3 | [Empire_Karl_Level3_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级3 | [Empire_Karl_Level3_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级3 | [Empire_Karl_Level3_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级3 | [Empire_Karl_Level3_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级4 | [Empire_Karl_Level4_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级4 | [Empire_Karl_Level4_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级4 | [Empire_Karl_Level4_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选列表；见第8章 |
| 等级4 | [Empire_Karl_Level4_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级4 | [Empire_Karl_Level4_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级4 | [Empire_Karl_Level4_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级4 | [Empire_Karl_Level4_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级4 | [Empire_Karl_Level4_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级5 | [Empire_Karl_Level5_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级5 | [Empire_Karl_Level5_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级5 | [Empire_Karl_Level5_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通攻击候选列表；见第8章 |
| 等级5 | [Empire_Karl_Level5_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级5 | [Empire_Karl_Level5_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级5 | [Empire_Karl_Level5_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级5 | [Empire_Karl_Level5_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级5 | [Empire_Karl_Level5_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |

| 等级1 | [Empire_Karl_Level1_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒；见第8章 |
| 等级2 | [Empire_Karl_Level2_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒；见第8章 |
| 等级3 | [Empire_Karl_Level3_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒；见第8章 |
| 等级4 | [Empire_Karl_Level4_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒；见第8章 |
| 等级5 | [Empire_Karl_Level5_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Fatigue.asset) | `CrownAnimationNotMoving` | 疲劳双帧各0.8秒；见第8章 |

疲劳当前双向呼吸对照：[1级](../../../media/art/fatigue/empire-karl-level1-fatigue-native-frames.png)、[2级](../../../media/art/fatigue/empire-karl-level2-fatigue-native-frames.png)、[3级](../../../media/art/fatigue/empire-karl-level3-fatigue-native-frames.png)、[4级](../../../media/art/fatigue/empire-karl-level4-fatigue-native-frames.png)、[5级](../../../media/art/fatigue/empire-karl-level5-fatigue-native-frames.png)；普通/疲劳同尺度红蓝镜像：[1级](../../../media/art/fatigue/empire-karl-level1-idle-fatigue.png)、[2级](../../../media/art/fatigue/empire-karl-level2-idle-fatigue.png)、[3级](../../../media/art/fatigue/empire-karl-level3-idle-fatigue.png)、[4级](../../../media/art/fatigue/empire-karl-level4-idle-fatigue.png)、[5级](../../../media/art/fatigue/empire-karl-level5-idle-fatigue.png)。完整全动作索引：[1级](../../../media/art/fatigue/empire-karl-level1-all-poses.png)、[2级](../../../media/art/fatigue/empire-karl-level2-all-poses.png)、[3级](../../../media/art/fatigue/empire-karl-level3-all-poses.png)、[4级](../../../media/art/fatigue/empire-karl-level4-all-poses.png)、[5级](../../../media/art/fatigue/empire-karl-level5-all-poses.png)。全部为Edit Mode生产Controller采样，非游戏截图。

## 8. 动画剧本

- 疲劳：各级屈膝俯身、低头喘息，双手放低合握本级大剑，完整剑尖朝上；胸肩和头部小幅呼吸，两张独立画稿各0.8秒。人物保留本级衣甲、红色衣料/甲片及黑色轮廓；身体整体按普通待机的头盔体量和靴底配准。剑直接取自本级三维刚体渲染，沿普通同级尺度等比旋转与平移，低阶使用实际短柄注册，高阶保留完整长柄、额外剑格和剑首；手指前景遮挡剑柄，不单独缩放手或拉伸剑体。所属回合开始恢复普通待机。

- 待机与移动：双待机以相近姿态交替停留；五个等级的移动各采用四张整体绘制的人物，以本级原版待机定义体型与衣甲，携行同级三维剑，其中四/五级保留完整德国剑的长柄、主护手和额外剑格。顺序为A、PassingA、B、PassingB，每相0.3秒、循环1.2秒；接触、过步及对侧支撑交换近远腿，脚保持低位，肩胯与肘臂随承重转动。完整人物统一等比配准至原头部体量与支撑脚底，正式Scale、Offset、UV和事件保持。
- 普通攻击与受击：合法攻击由普通攻击表现Task从本级Primary帧列表随机抽取，每击保持本击姿态，相邻击次不重复，按攻击间隔切换，末姿态保持1.2秒；接触与本次目标受击同时出现；下戳候选在剑尖附近显示向前刺出的短剑风，随朝向镜像。位移和虚影读取正式表现Task。连击前几击为轻受击，最后一击为重受击，固定后退距离的曲线覆盖整段受击时长；单击轻重沿实际受创条件选择，致死复用重受击本体与声音并渐隐；存活者结束回待机。
- 风车剑舞：朝右时依次检查右、右上、上、左上、左、左下、下、右下，朝左仅镜像X；每个方向具备下劈与上挑，按有效挥击从下劈开始交替，跳过无效目标不改变交替相位。人物屈膝换重心、肩胯扭转并随挥击转脚，正背面也保留转圈发力姿态；双手闭握同级三维剑；一至三级保留短柄余量，四/五级保留完整德国剑的设定柄长与额外剑格，保留掌指、肘膝和脚尖的前后朝向。正上方向背朝镜头向远处斩，正下朝镜头，左右下以正面为主略偏对应侧。各张挥击图的剑风按对应剑刃路径绘制；第12帧左下上挑、第14帧正下上挑的风痕在剑尖左侧向下回溯，第16帧右下上挑在剑尖右侧向下回溯。有效敌格各保持0.5秒，本体不位移、虚影扩大；目标正常后退1.2秒并收拢虚影，后续挥击保留此前目标反应尾部。末尾显示待机0.5秒并收拢虚影，最后等待尚未结束的目标反应。方向、帧、时长、虚影及恢复均读取正式Task与资产参数。
- 复苏之风：显示本级单手举剑生效帧，保持持剑及衣甲细节；受疗叠层播放十二张独立绿色粒子帧，上方生成、错时下行闪烁消散，人物不随粒子运动。技能治疗沿原效果Task结算，结束回双待机。
- 动作如潮：显示本级单手举剑生效帧，衣物与复苏之风同级姿态一致；表现 Task 播放独立十二帧光柱，起手同时播放「闪光施法」。地面先短促闪出明亮的暖金白光，实心白柱沿原轴线收窄、缩短，亮度逐帧降低直至消失。光柱沿本级模型比例显示，落点固定在脚边。行动恢复沿原效果Task结算，结束回双待机。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位简版头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Karl_Transparent`，以当前5级正常待机帧为参考，采用透明背景、三头身、无五官像素全身像。招募身份头像由英雄表 `PortraitKey` 配置：`Crown_Karl_Portrait`，钢盔、棕须、红罩袍和锁甲采用深色轮廓与块面明暗。

疲劳新身体稿、原始参考及提示词见[身体来源](../../../../ArtSources/Animations/FrameBakeSources/fatigue-karl-rigid-2026-11-08/body-registration.json)，各帧OBJ、完整描边剑、统一倍率、旋转与掌指蒙版见[三维剑制作图层](../../../../ArtSources/Animations/FrameBakeSources/fatigue-karl-rigid-2026-11-08/composition.json)。

正式配置位于Assets/Resources/Crown/Data/，包括CrownUnitCsvData、CrownUnitModelCsvData、CrownAttackCsvData、CrownHeroCsvData、CrownHeroUpgradeCsvData与CrownSkillCsvData；本地化沿CROWN_KARL_*。模型ActionGroups登记Fatigue、Primary、Windmill、SecondWind、ActionSurge及公共Impact组；技能沿CrownSkillRingTargets、CrownSkillRestore与CrownPassiveDamage等公共入口。

45个正式动画位于Assets/Resources/Crown/Data/Animations/；完整透明源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/各级模型目录，运行帧位于对应Resources目录。原有[150项图像绑定](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/current-binding-150.json)包括145张唯一人物姿态和五张等级预览。 新增十张疲劳帧见[正式配准与源图绑定](../../../../ArtSources/Animations/FrameBakeSources/fatigue-karl-rigid-2026-11-08/formal-registration.json)。

移动二十张的[整体绘制来源](../../../../ArtSources/Animations/Work/KarlAllFramesRepair20261103/Wave66MovementFourOriginal/imagegen-provenance.json)保留各级身体依据。四/五级原有54张姿态沿[完整德国剑合成记录](../../../../ArtSources/Animations/Work/KarlFullGermanSword20261107/current-composition-54.json)，使用库内原始德国剑及黑色外轮廓；一至三级原有81张姿态沿[原剑体配准补黑色轮廓](../../../../ArtSources/Animations/Work/KarlAttackList20261107/outline-registration-81.json)，保留原不透明人物与武器像素。各级新增下戳的[身体绘制提示词](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/body-redraw-prompts-complete.json)、[原三维剑拼接与配准](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/composition-5.json)记录身体与握点来源。五个等级的正式普通攻击 03 均沿原握点重拼本级三维剑，剑面朝镜头转动，四、五级保留完整双护手，短风痕与剑尖对齐。低阶下戳另按原三维剑转轴重渲染，使用较窄的绷带投影配合原掌宽的关节包握；[手指关节与尺寸修正](../../../../ArtSources/Animations/Work/KarlRicassoGrip20261107/joint-scale-prompts.json)保留前景绘制输入。

下戳剑风的原始制作参见[旧版五级剑尖近景](../../../media/art/karl-ricasso-grip/tip-wind.png)，[透明风痕提示词](../../../../ArtSources/Animations/Work/KarlDownThrustWind20261107/generation-prompt.json)与[剑尖配准记录](../../../../ArtSources/Animations/Work/KarlDownThrustWind20261107/wind-composition-5.json)记录原始后期来源。

横斩采用[五级整体重绘原稿与提示词](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/WholeRedraw/final-selected-provenance.json)，身体、双臂和正反握双手一次绘制，随后拼接本级三维剑与[横斩风痕](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/horizontal-wind-provenance.json)；[配准记录](../../../../ArtSources/Animations/Work/KarlHorizontalSlash20261107/horizontal-composition-5.json)及[握柄近景](../../../media/art/karl-horizontal-slash/grip-comparison.png)记录当前制作来源。

原有动作对照：[一级](../../../media/art/karl-horizontal-slash/Empire_Karl_Level1-native-poses.png)、[二级](../../../media/art/karl-horizontal-slash/Empire_Karl_Level2-native-poses.png)、[三级](../../../media/art/karl-horizontal-slash/Empire_Karl_Level3-native-poses.png)、[四级](../../../media/art/karl-horizontal-slash/Empire_Karl_Level4-native-poses.png)、[五级](../../../media/art/karl-horizontal-slash/Empire_Karl_Level5-native-poses.png)。行序为蓝色向右、蓝色向左、红色向右、红色向左，各列对应正式动作及帧序；见[映射](../../../media/art/karl-horizontal-slash/mapping.txt)。这些是Edit Mode正式Controller采样，剑舞全部姿态展示不代表一次施法连续命中，实际播放按有效命中交替。

九个专属技能图标位于Assets/Resources/Crown/Art/Skills/Karl/，耐力沿艾略特同名图标与说明。治疗粒子与半透明白光束各为十二张独立帧，位于Assets/Resources/Crown/Art/Effects/SkillEffects12/，不烘焙进人物；白柱资产Shared_Effects_WhiteColumn由CrownAnimationOverlayPresentation引用。既有动画测试入口Assets/Resources/Editor/UnitAnimationTest.asset的帝国玩家0包含一级Empire_Karl，格位(11,13)，无预设升级。

## 10. 升级项
每项1点、一次、独立可选，仍受通用英雄总点数限制。

| ID | 名称 | 当前配置效果 |
|---|---|---|
| KARL-FLOWER | 帝国之花 | 以固定加成提高风车剑舞伤害下限和上限 |
| KARL-KEEP_AWAY | 莫敢近前 | 授予同名被动技能 |
| KARL-DEVASTATE | 犁庭扫穴 | 授予同名被动技能 |
| KARL-SECOND_WIND | 复苏之风 | 授予同名主动技能 |
| KARL-ACTION_SURGE | 动作如潮 | 授予同名主动技能。升级图标为浅蓝底双右箭头，主动图标使用同一箭头意象和深蓝底。 |
| KARL-BAPTISM | 受洗 | +5最大与购买时当前生命，明确治疗接收+40%，回合再生保持原量 |
| KARL-ENDURANCE | 耐力训练 | 与艾略特同名项相同：生命+5、移动+1，同图标及说明 |
| KARL-INDOMITABLE | 不屈意志 | 授予同名被动技能 |
