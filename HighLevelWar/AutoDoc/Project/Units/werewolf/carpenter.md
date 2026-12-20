# 木匠

## 1. 基本信息与一句话描述

ID 为 Werewolf_Carpenter。狼人阵营兵种。

> 村里添新屋，木匠的槌声便响个不停。<br>
> 他用木槌近战，也能建造拒马暂时封路。化狼后改用大铁锤，能破甲，对构装体伤害较高。

## 2. 单位定位

基础近战与临时防线支援。

## 3. 外观与武装

人形握木槌，狼形使用大铁锤。

## 4. 攻击与特殊行为

常态建造拒马。狼形近战使用破甲载荷，对构装体额外增伤。

## 5. 天生技能

- 建造拒马（werewolf-barricade）。消耗 10 SP 在 1 格内建造拒马，存在 2 回合。

## 6. 可获得技能

巩固防线解锁建造前哨站（werewolf-outpost）。人形花 20 SP 在相邻合法空地直接建成岗楼，占攻击行动。

## 7. 动画清单

建造前哨站沿用 BuildBarricade，落锤后在烟尘中显出完整木楼。

- Werewolf_Carpenter · Werewolf_Carpenter_Idle（CrownAnimationNotMoving）、Werewolf_Carpenter_Move（CrownAnimationMoving）、Werewolf_Carpenter_Hit_Light（CrownAnimationLightHit）、Werewolf_Carpenter_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Carpenter_Primary（CrownAnimationNotMoving）、Werewolf_Carpenter_Fatigue（CrownAnimationNotMoving）、Werewolf_Carpenter_BuildBarricade（CrownAnimationNotMoving）。
- Werewolf_Carpenter_Wolf · Werewolf_Carpenter_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Carpenter_Wolf_Move（CrownAnimationMoving）、Werewolf_Carpenter_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Carpenter_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Carpenter_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Carpenter_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Carpenter_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Carpenter_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形用短柄木槌挥击，上挑时另一只手收拳护住胸前。狼形双手握长柄重锤，下砸时屈膝俯身，上挑时蹬地挺身。弧形风痕沿锤头的轨迹收尾。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

狼形被投石机抛出后，双脚重踏，屈膝将双头锤压至膝前。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_CARPENTER_NAME 与 CROWN_WEREWOLF_CARPENTER_DESC。征募头像键为 Crown_Avatar_Werewolf_Carpenter_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Carpenter/carpenter-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
