# 信鸽

## 1. 基本信息与一句话描述

ID 为 Werewolf_Pigeon。狼人阵营兵种。

> 边境两头的家书，常靠白鸽传递。<br>
> 飞行单位攻击信鸽时处于劣势，所有远程攻击也有此限制。变成恐蝠后失去这项保护，近战伤害提高。

## 2. 单位定位

高机动飞行单位，可快速跨越地面阻隔。

## 3. 外观与武装

常态为白鸽，狼形为恐蝠，两态都在空中展翼。

## 4. 攻击与特殊行为

两形态攻击相邻目标。常态依靠灵巧飞行削弱来袭的空对空和远程攻击。

## 5. 天生技能

- 灵巧飞行（werewolf-nimble-flight）。飞行单位或远程攻击者对信鸽具有劣势。

## 6. 可获得技能

无。

## 7. 动画清单

- Werewolf_Pigeon · Werewolf_Pigeon_Idle（CrownAnimationNotMoving）、Werewolf_Pigeon_Move（CrownAnimationMoving）、Werewolf_Pigeon_Hit_Light（CrownAnimationLightHit）、Werewolf_Pigeon_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Pigeon_Primary（CrownAnimationNotMoving）、Werewolf_Pigeon_Fatigue（CrownAnimationNotMoving）。
- Werewolf_Pigeon_Wolf · Werewolf_Pigeon_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Pigeon_Wolf_Move（CrownAnimationMoving）、Werewolf_Pigeon_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Pigeon_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Pigeon_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Pigeon_Wolf_Fatigue（CrownAnimationNotMoving）。

## 8. 动画剧本

白鸽与恐蝠待机时交替上举和下拍双翼。移动时分别复用本形态的这两张待机帧，每帧 0.6 秒。轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_PIGEON_NAME 与 CROWN_WEREWOLF_PIGEON_DESC。征募头像键为 Crown_Avatar_Werewolf_Pigeon_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。
