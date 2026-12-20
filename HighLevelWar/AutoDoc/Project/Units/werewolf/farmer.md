# 农夫

## 1. 基本信息与一句话描述

ID 为 Werewolf_Farmer。狼人阵营兵种。

> 农夫至今留着当年开荒用的那把锄头。<br>
> 他是用锄头近战的民兵，招募只需粮食。月圆化狼后改用利爪，移动更快，近战伤害更高。

## 2. 单位定位

低阶近战步兵，常态用于占点和阻挡，狼形态强化近战。

## 3. 外观与武装

人形戴草帽、握长柄锄头。狼形以爪为武器。

## 4. 攻击与特殊行为

人形用锄头近战，狼形改为爪击。

## 5. 天生技能

无。

## 6. 可获得技能

庄稼汉使生产所需食物从 140 减至 120。

## 7. 动画清单

- Werewolf_Farmer · Werewolf_Farmer_Idle（CrownAnimationNotMoving）、Werewolf_Farmer_Move（CrownAnimationMoving）、Werewolf_Farmer_Hit_Light（CrownAnimationLightHit）、Werewolf_Farmer_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Farmer_Primary（CrownAnimationNotMoving）、Werewolf_Farmer_Fatigue（CrownAnimationNotMoving）。
- Werewolf_Farmer_Wolf · Werewolf_Farmer_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Farmer_Wolf_Move（CrownAnimationMoving）、Werewolf_Farmer_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Farmer_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Farmer_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Farmer_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Farmer_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Farmer_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形前腿屈膝承重，后腿蹬地，上身前倾。后手握近柄尾，前手从下方托握锄柄中段偏后处。[下砸](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Farmer/farmer-human-primary-a.png)时俯身压肩，锄柄斜向前下方，锄刃在前脚外侧落到接近靴底的高度。[上挑](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Farmer/farmer-human-primary-b.png)时后手下压，前手托起锄柄，锄刃朝上。风痕沿锄头的挥动轨迹收尖。

狼形[横劈](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Farmer/farmer-wolf-primary-a.png)时转腰送肩，三道爪风从腰前横扫。[下劈](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Farmer/farmer-wolf-primary-b.png)时前腿屈膝承重，上身前倾，近侧肩臂带着利爪压向前膝外侧，另一爪收在胸前。三道爪风自上而下落在爪尖前方。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

狼形被投石机抛出后，双脚分开重踏，屈膝俯身，以拳撑地。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_FARMER_NAME 与 CROWN_WEREWOLF_FARMER_DESC。征募头像键为 Crown_Avatar_Werewolf_Farmer_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Farmer/farmer-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
