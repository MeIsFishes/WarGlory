# 卡尔·帝国剑圣

## 1. 基本信息与一句话描述
单位ID `Empire_Karl`，英雄身份 `KARL`，帝国。以环身剑舞、临时护盾、自疗与行动恢复维持前线压力的近战英雄。沿用英雄主城招募及成长规则。

## 2. 英雄定位
近身多目标输出与生存，围绕站位和SP安排剑舞及自由动作；远程压力和持续消耗会限制其作用。

## 3. 外观与武装
每级模型行与VisualId均为`Empire_Karl_Level1`～`Empire_Karl_Level5`，由CrownModelMatch按英雄等级选择。一级锁甲红衣；二级加钢肩甲/胫甲；三级加钢护臂和完整钢战靴；四级开放盔半板甲、布大腿及完整钢战靴；五级闭面全板甲、钢护颈及完整钢战靴。四/五级银灰无锈钢甲保留红肩/红膝。

一至三级使用本级苏格兰剑、长白缠布与单护手；四/五级使用本级单主护手三维剑和棕色缠柄。全部等级的待机、普通攻击、受击、举剑技能及八向剑舞均采用同级三维剑的完整刚体渲染拼接，武器取自本级同一三维素材，柄刃共轴，手掌/手指按真实持握遮挡；普通挥砍及八向剑舞统一带有后期补绘的淡蓝白剑风，弧线遵循当前剑刃下劈或上挑的真实路径并收束至剑尖；待机、受击和举剑生效姿态不带挥砍剑风。三级起脚背、脚踝、后跟与小腿前后均包覆钢战靴，保留本级膝甲、裤装与腿甲差异。身份胸像为1254×1254透明`Crown_Karl_Portrait`；等级预览为`Crown_IMP_KARL_Lx_Preview`，各512×512。


五个等级的双待机保留原人物与衣甲层，按两手合握范围重新拼接本级三维剑，剑柄仅在下手后保留短余量并连接剑首。完整画布、人物尺度、脚底和正式帧参数沿用原配准，等级全身预览使用当前待机原图生成。

### 每一级外形

| 等级 | 当前衣甲 | 模型 / VisualId | 等级预览 |
| --- | --- | --- | --- |
| 1 | 锁甲红衣、钢盔与皮靴 | `Empire_Karl_Level1` | `Crown_IMP_KARL_L1_Preview` |
| 2 | 沿一级工装增加钢肩甲与胫甲 | `Empire_Karl_Level2` | `Crown_IMP_KARL_L2_Preview` |
| 3 | 增加钢护臂与完整钢战靴 | `Empire_Karl_Level3` | `Crown_IMP_KARL_L3_Preview` |
| 4 | 开放盔与半板甲、红肩红膝、布腿及完整钢战靴 | `Empire_Karl_Level4` | `Crown_IMP_KARL_L4_Preview` |
| 5 | 闭面盔、全板甲、钢护颈及完整钢战靴，红肩红膝 | `Empire_Karl_Level5` | `Crown_IMP_KARL_L5_Preview` |

## 4. 攻击与特殊行为
普通攻击Empire_Karl_PrimaryAttack从两种单姿态候选中选择。风车剑舞由CrownSkillWindmillSequence声明八向格、对应帧与保持时间，实际结算跳过空格、友军、隐藏及已死亡目标，同一多格敌人只受击一次。仅有效命中形成姿态与时间槽，费用及伤害仍由原技能/攻击入口结算；自由恢复不占攻击次数。

## 5. 天生技能
- 具装甲胄 `karl-armored`：每英雄等级+1护甲；当前单位等级源改变时重挂同一技能属性来源。
- 风车剑舞 `karl-windmill`：20SP，消耗一次攻击行动；周围八格敌人逐目标按攻击力50%结算物理伤害。

## 6. 可获得技能
- 莫敢近前 `karl-keep-away`，来自 `KARL-KEEP_AWAY`：每个剑舞合法命中获得5临时盾。
- 犁庭扫穴 `karl-devastate`，来自 `KARL-DEVASTATE`：每个伤害事件40%概率在护甲后乘1.5，当前事件使用强化飘字。
- 复苏之风 `karl-second-wind`，来自 `KARL-SECOND_WIND`：自身15～25治疗，0SP，冷却3己方回合，自由动作。
- 动作如潮 `karl-action-surge`，来自 `KARL-ACTION_SURGE`：10SP，恢复本回合完整移动与一次攻击机会，冷却3己方回合，自由动作。
- 不屈意志 `karl-indomitable`，来自 `KARL-INDOMITABLE`：实际受损后存活且生命严格低于30%，获得15临时盾，冷却5己方回合。

## 7. 动画清单

当前五个等级共有135张唯一人物姿态，登记于45个动画资产；移动均为四相整帧，八向剑舞每级16姿态。人物的头胸腰胯与装备按本级原版待机参照，动作中的屈膝与侧倾保持自然高度变化。见[五级移动对照](../../../media/art/karl-final-2026-11-06/movement-five-levels.png)和[当前剑风方向](../../../media/art/karl-final-2026-11-06/wind-three-five-levels.png)。


各等级普通攻击与受击为单帧，双待机自然交替；复苏之风及动作如潮共用本级举剑生效姿态。风车剑舞每级包含八方向各下劈、上挑两张，共16张姿态；由Task按有效挥击选取对应方向，每次施放从下劈开始并与上挑交替。

| 外观 | 实际动画ID | 条件Task | 循环与剧本 |
| --- | --- | --- | --- |
| 等级1 | [Empire_Karl_Level1_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级1 | [Empire_Karl_Level1_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级1 | [Empire_Karl_Level1_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级1 | [Empire_Karl_Level1_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级1 | [Empire_Karl_Level1_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级1 | [Empire_Karl_Level1_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级1 | [Empire_Karl_Level1_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级1 | [Empire_Karl_Level1_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级1 | [Empire_Karl_Level1_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级2 | [Empire_Karl_Level2_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级2 | [Empire_Karl_Level2_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级2 | [Empire_Karl_Level2_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级2 | [Empire_Karl_Level2_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级2 | [Empire_Karl_Level2_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级2 | [Empire_Karl_Level2_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级2 | [Empire_Karl_Level2_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级2 | [Empire_Karl_Level2_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级2 | [Empire_Karl_Level2_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级3 | [Empire_Karl_Level3_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级3 | [Empire_Karl_Level3_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级3 | [Empire_Karl_Level3_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级3 | [Empire_Karl_Level3_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级3 | [Empire_Karl_Level3_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级3 | [Empire_Karl_Level3_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级3 | [Empire_Karl_Level3_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级3 | [Empire_Karl_Level3_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级3 | [Empire_Karl_Level3_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级4 | [Empire_Karl_Level4_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级4 | [Empire_Karl_Level4_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级4 | [Empire_Karl_Level4_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级4 | [Empire_Karl_Level4_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级4 | [Empire_Karl_Level4_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级4 | [Empire_Karl_Level4_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级4 | [Empire_Karl_Level4_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级4 | [Empire_Karl_Level4_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级4 | [Empire_Karl_Level4_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级5 | [Empire_Karl_Level5_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级5 | [Empire_Karl_Level5_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Movement.asset) | `CrownAnimationMoving` | 低迈步四相，每帧0.3秒，与本级三维剑；见第8章 |
| 等级5 | [Empire_Karl_Level5_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级5 | [Empire_Karl_Level5_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级5 | [Empire_Karl_Level5_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级5 | [Empire_Karl_Level5_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级5 | [Empire_Karl_Level5_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Windmill.asset) | `CrownAnimationAlways` | 八方向双姿态16帧；见第8章 |
| 等级5 | [Empire_Karl_Level5_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级5 | [Empire_Karl_Level5_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |

## 8. 动画剧本

- 待机与移动：双待机以相近姿态交替停留；五个等级的移动各采用四张整体绘制的人物，以本级原版待机定义体型与衣甲，携行同级短柄三维剑。顺序为A、PassingA、B、PassingB，每相0.3秒、循环1.2秒；接触、过步及对侧支撑交换近远腿，脚保持低位，肩胯与肘臂随承重转动。完整人物统一等比配准至原头部体量与支撑脚底，正式Scale、Offset、UV和事件保持。
- 普通攻击与受击：合法攻击从本级Primary候选选择单姿态，接触与目标受击同时出现；位移和虚影读取正式表现Task。轻重受击沿实际受创条件选择，致死复用重受击本体与声音并渐隐；存活者结束回待机。
- 风车剑舞：朝右时依次检查右、右上、上、左上、左、左下、下、右下，朝左仅镜像X；每个方向具备下劈与上挑，按有效挥击从下劈开始交替，跳过无效目标不改变交替相位。人物屈膝换重心、肩胯扭转并随挥击转脚，正背面也保留转圈发力姿态；双手闭握同级三维剑，柄尾缩短，保留掌指、肘膝和脚尖的前后朝向。正上方向背朝镜头向远处斩，正下朝镜头，左右下以正面为主略偏对应侧。各张挥击图的剑风按对应剑刃路径绘制；第12帧左下上挑、第14帧正下上挑的风痕在剑尖左侧向下回溯，第16帧右下上挑在剑尖右侧向下回溯。有效敌格各保持0.5秒，本体不位移、虚影扩大；目标正常后退1.2秒并收拢虚影，后续挥击保留此前目标反应尾部。末尾显示待机0.5秒并收拢虚影，最后等待尚未结束的目标反应。方向、帧、时长、虚影及恢复均读取正式Task与资产参数。
- 复苏之风：显示本级单手举剑生效帧，保持持剑及衣甲细节；受疗叠层播放十二张独立绿色粒子帧，上方生成、错时下行闪烁消散，人物不随粒子运动。技能治疗沿原效果Task结算，结束回双待机。
- 动作如潮：显示本级单手举剑生效帧，衣物与复苏之风同级姿态一致；表现Task配置独立十二帧半透明白光束，保持原模型比例尺寸及地面锚点，不烘焙进人物。行动恢复沿原效果Task结算，结束回双待机。

## 9. 配置与资源索引

正式配置位于Assets/Resources/Crown/Data/，包括CrownUnitCsvData、CrownUnitModelCsvData、CrownAttackCsvData、CrownHeroCsvData、CrownHeroUpgradeCsvData与CrownSkillCsvData；本地化沿CROWN_KARL_*。模型ActionGroups登记Primary、Windmill、SecondWind、ActionSurge及公共Impact组；技能沿CrownSkillRingTargets、CrownSkillRestore与CrownPassiveDamage等公共入口。

45个正式动画位于Assets/Resources/Crown/Data/Animations/；完整透明源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/各级模型目录，运行帧位于对应Resources目录。当前[140项图像绑定](../../../../ArtSources/Animations/Work/KarlAllFramesRepair20261103/Wave67WindFeedback121416/current-binding-140.json)包括135张唯一人物和五张等级预览；[135张复看索引](../../../../ArtSources/Animations/Work/KarlAllFramesRepair20261103/Wave67WindFeedback121416/current-review-index-135.json)登记正式hash、Controller采样与握持近景。

移动二十张的[整体绘制来源](../../../../ArtSources/Animations/Work/KarlAllFramesRepair20261103/Wave66MovementFourOriginal/imagegen-provenance.json)和[同级三维剑合成](../../../../ArtSources/Animations/Work/KarlAllFramesRepair20261103/Wave66MovementFourOriginal/composition-20.json)共同定义当前移动素材。剑风第12、14、16帧的五级对应版本由[十五张风痕合成](../../../../ArtSources/Animations/Work/KarlAllFramesRepair20261103/Wave67WindFeedback121416/composition-15.json)登记，保留人物、手部和剑体原图。

当前各级完整姿态：[一级](../../../media/art/karl-final-2026-11-06/current-poses-level1.png)、[二级](../../../media/art/karl-final-2026-11-06/current-poses-level2.png)、[三级](../../../media/art/karl-final-2026-11-06/current-poses-level3.png)、[四级](../../../media/art/karl-final-2026-11-06/current-poses-level4.png)、[五级](../../../media/art/karl-final-2026-11-06/current-poses-level5.png)。移动循环：[一级](../../../media/art/karl-final-2026-11-06/movement-level1.gif)、[二级](../../../media/art/karl-final-2026-11-06/movement-level2.gif)、[三级](../../../media/art/karl-final-2026-11-06/movement-level3.gif)、[四级](../../../media/art/karl-final-2026-11-06/movement-level4.gif)、[五级](../../../media/art/karl-final-2026-11-06/movement-level5.gif)。剑舞[一级](../../../media/art/karl-final-2026-11-06/windmill-level1.gif)与[五级](../../../media/art/karl-final-2026-11-06/windmill-level5.gif)展示完整16姿态；这些是Edit Mode正式Controller采样，16姿态展示不代表一次施法连续命中16次，实际播放按有效命中交替。

九个专属技能图标位于Assets/Resources/Crown/Art/Skills/Karl/，耐力沿艾略特同名图标与说明。治疗粒子与半透明白光束各为十二张独立帧，位于Assets/Resources/Crown/Art/Effects/SkillEffects12/，不烘焙进人物；白柱资产Shared_Effects_WhiteColumn由CrownAnimationOverlayPresentation引用。既有动画测试入口Assets/Resources/Editor/UnitAnimationTest.asset的帝国玩家0包含一级Empire_Karl，格位(11,13)，无预设升级。

## 10. 升级项
每项1点、一次、独立可选，仍受通用英雄总点数限制。

| ID | 名称 | 当前配置效果 |
|---|---|---|
| KARL-FLOWER | 帝国之花 | 剑舞系数+20个百分点，50%变70% |
| KARL-KEEP_AWAY | 莫敢近前 | 授予同名被动技能 |
| KARL-DEVASTATE | 犁庭扫穴 | 授予同名被动技能 |
| KARL-SECOND_WIND | 复苏之风 | 授予同名主动技能 |
| KARL-ACTION_SURGE | 动作如潮 | 授予同名主动技能 |
| KARL-BAPTISM | 受洗 | +5最大与购买时当前生命，明确治疗接收+40%，回合再生保持原量 |
| KARL-ENDURANCE | 耐力训练 | 与艾略特同名项相同：生命+5、移动+1，同图标及说明 |
| KARL-INDOMITABLE | 不屈意志 | 授予同名被动技能 |
