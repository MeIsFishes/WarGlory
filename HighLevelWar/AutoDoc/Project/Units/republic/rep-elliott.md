# 艾略特 · 战争英雄

## 1. 基本信息与一句话描述

配置ID：`Republic_Elliott`。阵营：共和国。英雄身份ID：`ELLIOTT`；称号：战争英雄。

一句话描述：从城镇民兵队长走上前线。他不以血统号令军队，而以守住阵线、亲身破敌赢得追随。

名称键：`CROWN_HERO_ELLIOTT_DISPLAYNAME`；描述键：`CROWN_HERO_ELLIOTT_DESCRIPTION`。

## 2. 英雄定位

剑盾前线英雄，依靠亲自击杀触发天生战场楷模支援附近友军；升级可向输出、生存或团队增益发展。

## 3. 外观与武装

露面钢盔、蓝披风、剑与圆盾构成连续身份；随等级增加护臂、锁甲、腿甲及金属盾面，详见逐级外形。

### 每一级外形

| 等级 | 当前外形 | 模型 / VisualId | 等级预览 |
| --- | --- | --- | --- |
| 1 | 蓝白布衣、蓝披风、皮护臂与蓝面圆盾。 | `Republic_Elliott_Level1` / `Republic_Elliott_Level1` | ![艾略特 · 战争英雄等级1预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L1_Preview.png) |
| 2 | 保留披风与蓝盾，增加金属前臂护具。 | `Republic_Elliott_Level2` / `Republic_Elliott_Level2` | ![艾略特 · 战争英雄等级2预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L2_Preview.png) |
| 3 | 增加锁甲裙摆和金属手套，仍为蓝面盾。 | `Republic_Elliott_Level3` / `Republic_Elliott_Level3` | ![艾略特 · 战争英雄等级3预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L3_Preview.png) |
| 4 | 全套金属臂腿甲，圆盾转为金属面。 | `Republic_Elliott_Level4` / `Republic_Elliott_Level4` | ![艾略特 · 战争英雄等级4预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L4_Preview.png) |
| 5 | 延续全甲与金属盾，头盔增加面颊/颈部防护。 | `Republic_Elliott_Level5` / `Republic_Elliott_Level5` | ![艾略特 · 战争英雄等级5预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L5_Preview.png) |

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_Elliott_Level1` | `Republic_Elliott_Level1` | 默认；Priority=0 | [Crown_REP_ELLIOTT_L1_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L1_Preview.png) |
| `Republic_Elliott_Level2` | `Republic_Elliott_Level2` | CrownModelMatch；MinimumLevel,double,2;MaximumLevel,double,2；Priority=2 | [Crown_REP_ELLIOTT_L2_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L2_Preview.png) |
| `Republic_Elliott_Level3` | `Republic_Elliott_Level3` | CrownModelMatch；MinimumLevel,double,3;MaximumLevel,double,3；Priority=3 | [Crown_REP_ELLIOTT_L3_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L3_Preview.png) |
| `Republic_Elliott_Level4` | `Republic_Elliott_Level4` | CrownModelMatch；MinimumLevel,double,4;MaximumLevel,double,4；Priority=4 | [Crown_REP_ELLIOTT_L4_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L4_Preview.png) |
| `Republic_Elliott_Level5` | `Republic_Elliott_Level5` | CrownModelMatch；MinimumLevel,double,5;MaximumLevel,double,5；Priority=5 | [Crown_REP_ELLIOTT_L5_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_REP_ELLIOTT_L5_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 单手剑 `Republic_Elliott_PrimaryAttack` | 近战 / 物理 | `Primary` | 按当前攻击目标与合法性条件使用 |

## 5. 天生技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 战场楷模 `elliott-battle-example` | 被动 | 本人击杀敌军后，使附近其他友军在各自下一个本人回合获得伤害增益；同名效果不叠加，鼓舞和旗帜升级可扩展治疗与范围。 | 单位初始SkillIds；获得后自动挂载，不可点击选中 |

## 6. 可获得技能

无。当前配置未声明此类技能。

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画与候选

| 外观 | 正式动画 | 条件 | 表现 |
| --- | --- | --- | --- |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.6秒 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level1 | [Republic_Elliott_Level1_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level1_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.6秒 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level2 | [Republic_Elliott_Level2_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level2_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.6秒 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level3 | [Republic_Elliott_Level3_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level3_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.6秒 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level4 | [Republic_Elliott_Level4_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level4_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_HitReaction_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_HitReaction_Heavy.asset) | `CrownAnimationHeavyHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_HitReaction_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_HitReaction_Light.asset) | `CrownAnimationLightHit` | 按轻重受创条件选择 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_Idle](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_Idle.asset) | `CrownAnimationNotMoving` | 双待机停留交替 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_Movement](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_Movement.asset) | `CrownAnimationMoving` | 完整新绘低迈步四帧，每帧0.6秒 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_PrimaryAttack_Heavy](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_PrimaryAttack_Heavy.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |
| Republic_Elliott_Level5 | [Republic_Elliott_Level5_PrimaryAttack_Light](../../../../Assets/Resources/Crown/Data/Animations/Republic_Elliott_Level5_PrimaryAttack_Light.asset) | `CrownAnimationNotMoving` | 单手剑攻击姿态 |

## 8. 动画剧本

- 待机与移动：闲置在本级双待机间停留；移动为五级各四张完整重新生成的剑盾低迈步画稿，以原级图作身份、画风和装备参考，整图配准原站高和脚底。开步A与交叉步B交换近远腿前后和承重，双脚贴地、膝盖保持低位。按每帧0.3秒循环，总长仍为1.2秒。
- 剑盾与成长：外侧手闭握直剑，剑刃斜向右上；内侧手持胸前圆盾。一级皮护腕、二级皮胸甲与钢护腕、三级肩甲/锁甲/钢手套、四级全身板甲与灰木盾、五级护颊盔/塔徽战袍与金属盾分别保持。披风随步势自然垂落。
- 攻击与受击：单手剑沿原合法目标与Primary候选表现，剑盾与衣甲保持当级身份；轻重受击沿实际条件选择，死亡复用重受击并渐隐，结束恢复待机。移动之外的正式画稿与配置保持。

## 9. 配置与资源索引

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 初始头像 | [Crown_Elliott_Level1](../../../../Assets/Resources/Crown/Art/Heroes/Elliott/Crown_Elliott_Level1.png) |
| 英雄身份、升级与成长 | [CrownHeroCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv)；[CrownHeroUpgradeCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)；[CrownHeroProgression.asset](../../../../Assets/Resources/Crown/Data/CrownHeroProgression.asset) |



四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Republic_Elliott_Level1](../../../media/art/unit-four-frame-movement/republic-elliott-level1.png)、[Republic_Elliott_Level2](../../../media/art/unit-four-frame-movement/republic-elliott-level2.png)、[Republic_Elliott_Level3](../../../media/art/unit-four-frame-movement/republic-elliott-level3.png)、[Republic_Elliott_Level4](../../../media/art/unit-four-frame-movement/republic-elliott-level4.png)、[Republic_Elliott_Level5](../../../media/art/unit-four-frame-movement/republic-elliott-level5.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。

## 10. 升级项

| 升级 | 当前效果 | 点数 / 前置 / 互斥 | 入口Task |
| --- | --- | --- | --- |
| 剑锋所向 `ELLIOTT-SWORD_EDGE` | 提高剑攻击的伤害上下限。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 剑斗术 `ELLIOTT-SWORDSMANSHIP` | 剑攻击步兵获得优势。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 越战越勇 `ELLIOTT-BATTLE_VIGOR` | 本人击杀敌军恢复自身生命。 | 1点；前置：无；互斥：无 | Attributes;DeathsSettled → CrownTechnologyApply;CrownKillRecovery |
| 鼓舞 `ELLIOTT-INSPIRE` | 战场楷模额外治疗受影响友军。 | 1点；前置：无；互斥：无 | Attributes;UnitModifiers → CrownTechnologyApply;CrownTechnologyModifier |
| 旌旗犹在 `ELLIOTT-BANNER` | 扩大战场楷模及鼓舞的影响半径。 | 1点；前置：无；互斥：无 | Attributes;UnitModifiers → CrownTechnologyApply;CrownTechnologyModifier |
| 耐力训练 `ELLIOTT-ENDURANCE` | 生命上限+5、移动力+1。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 体质增强 `ELLIOTT-CONSTITUTION` | 生命上限+10，本人回合开始恢复5生命。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |
| 屹立不倒 `ELLIOTT-UNYIELDING` | 受到骑兵近战攻击时，使来袭攻击增加劣势。 | 1点；前置：无；互斥：无 | Attributes → CrownTechnologyApply |

升级入口只应用当前英雄实例的效果与授予；点数、前置、互斥和已学状态由英雄升级动作统一维护。未授予技能ID的升级效果仍在本章列出，不混入技能表。
