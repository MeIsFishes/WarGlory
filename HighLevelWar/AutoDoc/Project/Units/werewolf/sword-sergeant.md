# 持剑军士

## 1. 基本信息与一句话描述

ID 为 Werewolf_SwordSergeant。狼人阵营兵种。

> 村里的孩子常学军士练剑。<br>
> 他身披重甲，挥双手剑近战，对步兵伤害较高。化狼后改用阔剑横扫，可同时攻击前方横排三格的敌人。

## 2. 单位定位

负责压迫近战阵线并覆盖相邻单位。

## 3. 外观与武装

人形双手持剑，狼形单手握短柄阔剑。

人形换装后仍戴钢盔、穿蓝色罩衣，手中的窄剑变为带外扩护手的阔剑。

## 4. 攻击与特殊行为

普通人形、换装人形和狼形都对步兵增伤。换装人形与狼形使用 `Werewolf_SwordSergeant_Wolf_Primary`，与半猛犸共用 `CrownAttackMammothSweep` 构建图，横扫覆盖正对自身的一格和两端各一格。

## 5. 天生技能

- 横扫（mammoth-splash）。横扫面向一侧的 3 个单元格，主目标与两侧敌军同时受击。

## 6. 可获得技能

铁匠对本单位施放精良武器（werewolf-fine-weapons）后，人形也能使用横扫（mammoth-splash）。与狼形共用技能状态，月落后在剩余期限内保留换装。

常备军提高人形和换装形态的生命上限与护甲，生命上限加成可与皮糙肉厚叠加。

## 7. 动画清单

- Werewolf_SwordSergeant · Werewolf_SwordSergeant_Idle（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Move（CrownAnimationMoving）、Werewolf_SwordSergeant_Hit_Light（CrownAnimationLightHit）、Werewolf_SwordSergeant_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_SwordSergeant_Primary（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Fatigue（CrownAnimationNotMoving）。
- Werewolf_SwordSergeant_Wolf · Werewolf_SwordSergeant_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Wolf_Move（CrownAnimationMoving）、Werewolf_SwordSergeant_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_SwordSergeant_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_SwordSergeant_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Wolf_Fatigue（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Wolf_SweepUp（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Wolf_SweepDown（CrownAnimationNotMoving）。
- Werewolf_SwordSergeant_Forged · Werewolf_SwordSergeant_Forged_Idle（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Forged_Move（CrownAnimationMoving）、Werewolf_SwordSergeant_Forged_Hit_Light（CrownAnimationLightHit）、Werewolf_SwordSergeant_Forged_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_SwordSergeant_Forged_Primary（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Forged_Fatigue（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Forged_SweepUp（CrownAnimationNotMoving）、Werewolf_SwordSergeant_Forged_SweepDown（CrownAnimationNotMoving）。

- [Werewolf_SwordSergeant_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_SwordSergeant_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形前刺时弓步送肩，双手向前送剑，短风痕在剑尖两侧收拢。精良武器上挑时，双手带动阔剑向前上方斩出。狼形单手持剑，转背上挑时剑尖指向前上方，下劈时俯身压肩，剑尖落向前脚外侧。剑风沿刃尖轨迹收尾。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

换装外观另有两张疲劳姿态。换装人形与狼形横扫时，上方目标用 SweepUp，下方目标用 SweepDown，横向用 Primary，向左时临时镜像。三种姿态均按普通攻击播放，收招后恢复原朝向和当前形态的待机。受击位移、虚影和音效沿用原动作组规则。

狼形被投石机抛出后，双脚分开重踏，持剑俯身，空爪撑地。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_SWORDSERGEANT_NAME 与 CROWN_WEREWOLF_SWORDSERGEANT_DESC。征募头像键为 Crown_Avatar_Werewolf_SwordSergeant_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

换装模型 Werewolf_SwordSergeant_Forged 使用 [完整动作帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_SwordSergeant_Forged/) 和 [待机预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SwordSergeant_Forged.png)。动作配置位于 Assets/Resources/Crown/Data/Animations/，名称前缀为 CrownAnimation_Werewolf_SwordSergeant_Forged。 [动画剧本](#8-动画剧本)

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_SwordSergeant/sword-sergeant-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
