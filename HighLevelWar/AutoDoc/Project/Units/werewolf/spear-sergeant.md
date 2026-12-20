# 持矛军士

## 1. 基本信息与一句话描述

ID 为 Werewolf_SpearSergeant。狼人阵营兵种。

> 车队过山口，总是持矛军士殿后。<br>
> 他用长矛近身刺击，克制骑兵和巨人。化狼后长矛能贯穿目标，伤及正后方一格的敌人。

## 2. 单位定位

护卫和反骑兵步兵，可打击纵深紧密的队列。

## 3. 外观与武装

普通人形手持深色木杆细矛。铁匠换装后，军士保留钢盔、蓝披肩和原有身材，换用狼形的长矛。

换装人形与狼形都使用加长的浅木杆，矛头为带中脊的菱形银刃，末端包银。人形待机时斜持，矛尖高过头盔。狼形屈膝持矛，前手与矛头之间露出较长一段木杆。

## 4. 攻击与特殊行为

长矛刺击克制骑兵和大型单位，换装人形和狼形都能贯穿目标身后的敌军。

## 5. 天生技能

- 贯穿（werewolf-pierce）。对目标身后 1 格的单位造成 50% 伤害。

## 6. 可获得技能

铁匠对本单位施放精良武器（werewolf-fine-weapons）后，人形也能使用贯穿（werewolf-pierce）。与狼形共用技能状态，月落后在剩余期限内保留换装。

常备军提高人形和换装形态的生命上限与护甲，生命上限加成可与皮糙肉厚叠加。

## 7. 动画清单

- Werewolf_SpearSergeant · Werewolf_SpearSergeant_Idle（CrownAnimationNotMoving）、Werewolf_SpearSergeant_Move（CrownAnimationMoving）、Werewolf_SpearSergeant_Hit_Light（CrownAnimationLightHit）、Werewolf_SpearSergeant_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_SpearSergeant_Primary（CrownAnimationNotMoving）、Werewolf_SpearSergeant_Fatigue（CrownAnimationNotMoving）。
- Werewolf_SpearSergeant_Wolf · Werewolf_SpearSergeant_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_SpearSergeant_Wolf_Move（CrownAnimationMoving）、Werewolf_SpearSergeant_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_SpearSergeant_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_SpearSergeant_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_SpearSergeant_Wolf_Fatigue（CrownAnimationNotMoving）。
- Werewolf_SpearSergeant_Forged · Werewolf_SpearSergeant_Forged_Idle（CrownAnimationNotMoving）、Werewolf_SpearSergeant_Forged_Move（CrownAnimationMoving）、Werewolf_SpearSergeant_Forged_Hit_Light（CrownAnimationLightHit）、Werewolf_SpearSergeant_Forged_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_SpearSergeant_Forged_Primary（CrownAnimationNotMoving）、Werewolf_SpearSergeant_Forged_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_SpearSergeant_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_SpearSergeant_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

持矛前刺时压低身体，双手分握矛杆后半段，短风痕集中在矛尖附近。精良武器和狼形的浅色矛杆末端都有金属箍。上挑时浅色弧线从下方收向矛尖。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

普通人形和换装人形的疲劳待机在两种姿势间交替。一张双手斜握长矛，另一张俯身扶膝，伸出一臂在身体外侧竖直拄矛。狼形疲劳时双手握杆，俯身压低矛尖。攻击有低身平刺和向上探刺两种姿态，命中时同时检查主目标身后的敌军。受击位移、虚影和音效沿用原动作组规则，动作结束后回到当前形态的待机。

狼形被投石机抛出后，双脚重踏，屈膝双手横握长矛。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_SPEARSERGEANT_NAME 与 CROWN_WEREWOLF_SPEARSERGEANT_DESC。征募头像键为 Crown_Avatar_Werewolf_SpearSergeant_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[普通待机](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SpearSergeant.png)与[狼形待机](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SpearSergeant_Wolf.png)可对照长矛轮廓。换装模型 Werewolf_SpearSergeant_Forged 使用 [完整动作帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_SpearSergeant_Forged/) 和 [待机预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_SpearSergeant_Forged.png)。动作配置位于 Assets/Resources/Crown/Data/Animations/，名称前缀为 CrownAnimation_Werewolf_SpearSergeant_Forged。 [动画剧本](#8-动画剧本)

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_SpearSergeant/spear-sergeant-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
