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

## 8. 动画剧本

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_FARMER_NAME 与 CROWN_WEREWOLF_FARMER_DESC。征募头像键为 Crown_Avatar_Werewolf_Farmer_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。
