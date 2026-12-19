# 火枪军士

## 1. 基本信息与一句话描述

ID 为 Werewolf_GunnerSergeant。狼人阵营兵种。

> 村头岗楼上，军士总给搭档留个位置。<br>
> 他用火枪远射，克制飞行单位，射后需装填。化狼后用粗管猎枪贴身射击，霰弹波及目标身后横排三格。

## 2. 单位定位

普通人形在中距离用火枪牵制，换装人形和狼形以近战和近距离扩散攻击为主。

## 3. 外观与武装

常态带火枪与剑，狼形用爪和粗管霰弹枪。

换装人形保留羽帽和腰间佩剑，改持短身、宽口的粗管猎枪。

## 4. 攻击与特殊行为

普通人形射击进入装填，近身用剑。换装人形改用近战普攻，另可主动施放霰弹射击。狼形爪击与霰弹分别走普通攻击和主动技能。

## 5. 天生技能

- 霰弹射击（werewolf-shotgun）。射击相邻目标。弹丸向其身后 3 格扩散，扩散伤害为 50%。
- 霰弹扩散（werewolf-shotgun-spread）。霰弹射击向后方三个单元格扩散。

## 6. 可获得技能

铁匠对本单位施放精良武器（werewolf-fine-weapons）后，人形也能使用霰弹射击（werewolf-shotgun）和霰弹扩散（werewolf-shotgun-spread）。与狼形共用技能状态，月落后在剩余期限内保留换装。

常备军提高人形和换装形态的生命上限与护甲，生命上限加成可与皮糙肉厚叠加。喇叭枪（werewolf-blunderbuss）使狼形及换装时的霰弹射击击杀敌军后冷却减 1，含扩散，每次施放最多触发一次。

## 7. 动画清单

- Werewolf_GunnerSergeant · Werewolf_GunnerSergeant_Idle（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Move（CrownAnimationMoving）、Werewolf_GunnerSergeant_Hit_Light（CrownAnimationLightHit）、Werewolf_GunnerSergeant_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_GunnerSergeant_Primary（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Melee（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Fatigue（CrownAnimationNotMoving）。
- Werewolf_GunnerSergeant_Wolf · Werewolf_GunnerSergeant_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Wolf_Move（CrownAnimationMoving）、Werewolf_GunnerSergeant_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_GunnerSergeant_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_GunnerSergeant_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Wolf_Fatigue（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Wolf_Shotgun（CrownAnimationNotMoving）。
- Werewolf_GunnerSergeant_Forged · Werewolf_GunnerSergeant_Forged_Idle（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Forged_Move（CrownAnimationMoving）、Werewolf_GunnerSergeant_Forged_Hit_Light（CrownAnimationLightHit）、Werewolf_GunnerSergeant_Forged_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_GunnerSergeant_Forged_Primary（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Forged_Fatigue（CrownAnimationNotMoving）、Werewolf_GunnerSergeant_Forged_Shotgun（CrownAnimationNotMoving）。

## 8. 动画剧本

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

常态人形远程普攻时，枪口闪光和枪声同时出现，目标立即受击，枪口灰烟随后散去。射击不显示飞行弹丸。

换装外观另有两张疲劳姿态。近战普攻在前压和挥拳之间选择，霰弹射击单独使用平举姿态。狼形和换装人形的技能预览都标出目标及身后三格。开火时响起一声霰弹枪声，7～11 条连续烟线从枪口呈扇形散开，瞬间连到后排范围内的随机落点。烟线可聚集或留空，扩散伤害仍按技能范围结算。烟线从灰白渐变为金黄和橙红，随后在原处淡去。受击位移、虚影和受击音效沿用原动作组规则，动作结束后回到当前形态的待机。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_GUNNERSERGEANT_NAME 与 CROWN_WEREWOLF_GUNNERSERGEANT_DESC。征募头像键为 Crown_Avatar_Werewolf_GunnerSergeant_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

换装模型 Werewolf_GunnerSergeant_Forged 使用 [完整动作帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_GunnerSergeant_Forged/) 和 [待机预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_GunnerSergeant_Forged.png)。动作配置位于 Assets/Resources/Crown/Data/Animations/，名称前缀为 CrownAnimation_Werewolf_GunnerSergeant_Forged。 [动画剧本](#8-动画剧本)
