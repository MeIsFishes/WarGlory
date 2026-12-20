# 追猎者

## 1. 基本信息与一句话描述

ID 为 Werewolf_Hunter。狼人阵营兵种。

> 猎户临出门，总看看谁家晾肉的绳上空了。<br>
> 他投掷标枪对付飞行单位，近身持矛迎击骑兵和巨人。化狼后移动更快。

## 2. 单位定位

兼顾常态投掷和近身护卫的步兵，适合拦截飞行目标。

## 3. 外观与武装

人形使用狩猎标枪，狼形携带更粗大的长投枪。

## 4. 攻击与特殊行为

两态可投枪攻击飞行目标，也可近身刺击骑兵和大型单位。

## 5. 天生技能

无。

## 6. 可获得技能

临时充饥（werewolf-hunger）让狼形追猎者每亲自击杀一名敌军恢复 10 HP。

## 7. 动画清单

- Werewolf_Hunter · Werewolf_Hunter_Idle（CrownAnimationNotMoving）、Werewolf_Hunter_Move（CrownAnimationMoving）、Werewolf_Hunter_Hit_Light（CrownAnimationLightHit）、Werewolf_Hunter_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Hunter_Primary（CrownAnimationNotMoving）、Werewolf_Hunter_Melee（CrownAnimationNotMoving）、Werewolf_Hunter_Fatigue（CrownAnimationNotMoving）。
- Werewolf_Hunter_Wolf · Werewolf_Hunter_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Hunter_Wolf_Move（CrownAnimationMoving）、Werewolf_Hunter_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Hunter_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Hunter_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Hunter_Wolf_Melee（CrownAnimationNotMoving）、Werewolf_Hunter_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Hunter_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Hunter_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形近战时压低重心平刺，或蹬地转肩向上挑，两手分握矛杆后半段，后手留出一截矛尾。狼形上挑时双臂前送。刺击的风痕收在矛尖附近，上挑的弧线从下方扬起。远投时不显示近战风痕。

待机的两张姿态按配置间隔交替。人形疲劳时一手扶膝，另一手撑住长矛，呼气时闭眼低头，双脚保持着地。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

狼形被投石机抛出后，双脚重踏，单手握矛，另一爪撑地。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_HUNTER_NAME 与 CROWN_WEREWOLF_HUNTER_DESC。征募头像键为 Crown_Avatar_Werewolf_Hunter_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Hunter/hunter-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
