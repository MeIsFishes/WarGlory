# 卡尔·帝国剑圣

## 1. 基本信息与一句话描述
单位ID `Empire_Karl`，英雄身份 `KARL`，帝国。以环身剑舞、临时护盾、自疗与行动恢复维持前线压力的近战英雄。沿用英雄主城招募及成长规则。

## 2. 英雄定位
近身多目标输出与生存，围绕站位和SP安排剑舞及自由动作；远程压力和持续消耗会限制其作用。

## 3. 外观与武装
每级模型行与VisualId均为`Empire_Karl_Level1`～`Empire_Karl_Level5`，由CrownModelMatch按英雄等级选择。一级锁甲红衣；二级加钢肩甲/胫甲；三级加钢护臂和完整钢战靴；四级开放盔半板甲、布大腿及完整钢战靴；五级闭面全板甲、钢护颈及完整钢战靴。四/五级银灰无锈钢甲保留红肩/红膝。

一至三级使用本级苏格兰剑、长白缠布与单护手；四/五级使用本级德国双护手剑和棕色缠柄。全部等级的待机、普通攻击、受击、举剑技能及八向剑舞均采用同级三维剑的完整刚体渲染拼接，武器尺度固定，柄刃共轴，手掌/手指按真实持握遮挡；普通挥砍及八向剑舞统一带有后期补绘的淡蓝白剑风，弧线遵循当前剑刃下劈或上挑的真实路径并收束至剑尖；待机、受击和举剑生效姿态不带挥砍剑风。三级起脚背、脚踝、后跟与小腿前后均包覆钢战靴，保留本级膝甲、裤装与腿甲差异。身份胸像为1254×1254透明`Crown_Karl_Portrait`；等级预览为`Crown_IMP_KARL_Lx_Preview`，各512×512。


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

各等级普通攻击与受击为单帧，双待机自然交替；复苏之风及动作如潮共用本级举剑生效姿态。风车剑舞每级仅八张方向姿态，由Task明确选帧，不播放连续剑舞动画。

| 外观 | 实际动画ID | 条件Task | 循环与剧本 |
| --- | --- | --- | --- |
| 等级1 | [Empire_Karl_Level1_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级1 | [Empire_Karl_Level1_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步双帧与原级三维剑；见第8章 |
| 等级1 | [Empire_Karl_Level1_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级1 | [Empire_Karl_Level1_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级1 | [Empire_Karl_Level1_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级1 | [Empire_Karl_Level1_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级1 | [Empire_Karl_Level1_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_Windmill.asset) | `CrownAnimationAlways` | 八向姿态库；见第8章 |
| 等级1 | [Empire_Karl_Level1_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级1 | [Empire_Karl_Level1_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level1_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级2 | [Empire_Karl_Level2_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级2 | [Empire_Karl_Level2_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步双帧与原级三维剑；见第8章 |
| 等级2 | [Empire_Karl_Level2_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级2 | [Empire_Karl_Level2_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级2 | [Empire_Karl_Level2_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级2 | [Empire_Karl_Level2_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级2 | [Empire_Karl_Level2_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_Windmill.asset) | `CrownAnimationAlways` | 八向姿态库；见第8章 |
| 等级2 | [Empire_Karl_Level2_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级2 | [Empire_Karl_Level2_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level2_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级3 | [Empire_Karl_Level3_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级3 | [Empire_Karl_Level3_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步双帧与原级三维剑；见第8章 |
| 等级3 | [Empire_Karl_Level3_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级3 | [Empire_Karl_Level3_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级3 | [Empire_Karl_Level3_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级3 | [Empire_Karl_Level3_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级3 | [Empire_Karl_Level3_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_Windmill.asset) | `CrownAnimationAlways` | 八向姿态库；见第8章 |
| 等级3 | [Empire_Karl_Level3_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级3 | [Empire_Karl_Level3_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level3_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级4 | [Empire_Karl_Level4_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级4 | [Empire_Karl_Level4_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步双帧与原级三维剑；见第8章 |
| 等级4 | [Empire_Karl_Level4_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级4 | [Empire_Karl_Level4_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级4 | [Empire_Karl_Level4_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级4 | [Empire_Karl_Level4_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级4 | [Empire_Karl_Level4_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_Windmill.asset) | `CrownAnimationAlways` | 八向姿态库；见第8章 |
| 等级4 | [Empire_Karl_Level4_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级4 | [Empire_Karl_Level4_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level4_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |
| 等级5 | [Empire_Karl_Level5_Idle](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Idle.asset) | `CrownAnimationNotMoving` | 双姿态交替；见第8章 |
| 等级5 | [Empire_Karl_Level5_Movement](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步双帧与原级三维剑；见第8章 |
| 等级5 | [Empire_Karl_Level5_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级5 | [Empire_Karl_Level5_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 普通近战候选；见第8章 |
| 等级5 | [Empire_Karl_Level5_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_HitReaction_Light.asset) | `CrownAnimationLightHit` | 轻受击；见第8章 |
| 等级5 | [Empire_Karl_Level5_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 重受击与死亡复用；见第8章 |
| 等级5 | [Empire_Karl_Level5_Windmill](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_Windmill.asset) | `CrownAnimationAlways` | 八向姿态库；见第8章 |
| 等级5 | [Empire_Karl_Level5_SecondWind](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_SecondWind.asset) | `CrownAnimationAlways` | 单张自疗生效姿态；见第8章 |
| 等级5 | [Empire_Karl_Level5_ActionSurge](../../../../Assets/Resources/Crown/Data/Animations/Empire_Karl_Level5_ActionSurge.asset) | `CrownAnimationAlways` | 单张行动恢复生效姿态；见第8章 |

## 8. 动画剧本

- 待机与移动：双待机以相近姿态交替停留；移动使用完整新绘身体双帧，原级三维剑按相同刚体尺度配准，同一新绘身体的双手遮挡握柄；近远腿交换前后与承重，低膝低脚，按0.6秒交替。沿本级布局、持械比例与共同脚底基线登记，镜像不改变人物身份。
- 普通攻击与受击：合法攻击从本级Primary候选选择单姿态，接触与目标受击同时出现；位移和虚影读取正式表现Task。轻重受击沿实际受创条件选择，致死复用重受击本体与声音并渐隐；存活者结束回待机。
- 风车剑舞：朝右时依次检查右、右上、上、左上、左、左下、下、右下，朝左仅镜像X；八张图依次下挥、上挑交替，背向下挥向后偏左下斜劈，正前方下劈由靠护手的前手向前伸、靠剑首的后手回收，保留掌指与手腕的正确旋向和前后握持。各张挥击图的剑风按对应剑刃路径绘制。有效敌格各保持0.5秒，本体不位移、虚影扩大；目标正常后退1.2秒并收拢虚影，后续挥击保留此前目标反应尾部。末尾显示待机0.5秒并收拢虚影，最后等待尚未结束的目标反应。方向、帧、时长、虚影及恢复均读取正式Task与资产参数。
- 复苏之风：显示本级单手举剑生效帧，保持持剑及衣甲细节；受疗叠层播放十二张独立绿色粒子帧，上方生成、错时下行闪烁消散，人物不随粒子运动。技能治疗沿原效果Task结算，结束回双待机。
- 动作如潮：显示本级单手举剑生效帧，衣物与复苏之风同级姿态一致；表现Task配置独立十二帧半透明白光束，保持原模型比例尺寸及地面锚点，不烘焙进人物。行动恢复沿原效果Task结算，结束回双待机。

## 9. 配置与资源索引
正式配置：`CrownUnitCsvData`、`CrownUnitModelCsvData`、`CrownAttackCsvData`、`CrownHeroCsvData`、`CrownHeroUpgradeCsvData`、`CrownSkillCsvData`，均位于`Assets/Resources/Crown/Data/`。本地化为`CROWN_KARL_*`。Task沿用CrownSkillRingTargets、CrownSkillRestore、CrownPassiveDamage等公共入口。

模型ActionGroups登记Primary、Windmill、SecondWind、ActionSurge及原公共Impact组；Empire_Karl_Windmill与Empire_Karl_Healing分别引用Windmill/SecondWind，karl-action-surge引用ActionSurge。九个333×333专属图标位于`Assets/Resources/Crown/Art/Skills/Karl/`，耐力沿艾略特同名图标/说明。白光束与治疗粒子运行帧位于`Assets/Resources/Crown/Art/Effects/SkillEffects12/`，完整源图沿`ArtSources/Animations/Originals/`登记；独立白柱资产为Shared_Effects_WhiteColumn，ActionSurge通过CrownAnimationOverlayPresentation引用。

GameStage既有动画测试入口`Assets/Resources/Editor/UnitAnimationTest.asset`的帝国玩家0包含一级Empire_Karl，格位(11,13)、无预设升级；保持原双本地玩家及全科技参数。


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
