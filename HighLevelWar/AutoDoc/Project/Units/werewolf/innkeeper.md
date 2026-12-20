# 酒馆老板

## 1. 基本信息与一句话描述

ID 为 Werewolf_Innkeeper。狼人阵营兵种。

> 老板记得每只酒杯该递给谁。<br>
> 他用桶中烈酒为自己和附近友军提供临时护盾。化狼后，若附近友军击杀敌人，老板和击杀者的下一击伤害都会提高。

## 2. 单位定位

唯一的近战与近距离友军支援单位。

## 3. 外观与武装

人形肩扛酒桶，狼形用桶盖和断桌腿。

## 4. 攻击与特殊行为

人形为附近友军提供临时护盾。狼形视为持盾，感知友军击杀并叠加下一击加成。

## 5. 天生技能

- 行当竞争（`werewolf-trade-competition`）。在场时提高铁匠、市场摊主、厨师和酒馆老板的招募金价。每名在场者各提供一份加价，离队时撤回自己的加价。
- 烈酒壮胆（werewolf-spirits）。消耗 SP，为自己和附近友军提供临时护盾。
- 庆功宴（werewolf-feast）。本人或范围 3 格内友军击杀敌军时，你与其下一击攻击力 +30%，持续最多 1 回合，可叠加。

## 6. 可获得技能

打起精神使烈酒壮胆同时解除受益者的疲劳。巨力碰杯让庆功宴每次向老板和击杀者各恢复 5 SP，自己击杀只回一次。厨师拒绝此来源，老板仍可恢复。

## 7. 动画清单

- Werewolf_Innkeeper · Werewolf_Innkeeper_Idle（CrownAnimationNotMoving）、Werewolf_Innkeeper_Move（CrownAnimationMoving）、Werewolf_Innkeeper_Hit_Light（CrownAnimationLightHit）、Werewolf_Innkeeper_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Innkeeper_Primary（CrownAnimationNotMoving）、Werewolf_Innkeeper_Fatigue（CrownAnimationNotMoving）、Werewolf_Innkeeper_Spirits（CrownAnimationNotMoving）。
- Werewolf_Innkeeper_Wolf · Werewolf_Innkeeper_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Innkeeper_Wolf_Move（CrownAnimationMoving）、Werewolf_Innkeeper_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Innkeeper_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Innkeeper_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Innkeeper_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Innkeeper_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Innkeeper_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形双手抓紧桶箍，弓步向前撞桶，或俯身把桶砸向前下方。短风痕贴着前推的桶沿，弧形风痕随下砸的桶沿落下。狼形用断桌腿前刺时，短风痕收向断口，上挑时弧线从下方扬起。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

狼形被投石机抛出后，双脚重踏，屈膝架盾，断木横在膝前。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_INNKEEPER_NAME 与 CROWN_WEREWOLF_INNKEEPER_DESC。征募头像键为 Crown_Avatar_Werewolf_Innkeeper_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Innkeeper/innkeeper-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
