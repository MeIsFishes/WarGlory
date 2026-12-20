# 修女

## 1. 基本信息与一句话描述

ID 为 Werewolf_Nun。狼人阵营兵种。

> 修女记得每个伤兵的名字。<br>
> 人形时她能为自己和附近友军疗伤，近战能力弱。化狼后无法治疗，改用法杖引雷，造成远程魔法伤害。

## 2. 单位定位

常态远近支援，狼形转为攻击手。

## 3. 外观与武装

人形穿罩袍并合掌，狼形带法杖。

## 4. 攻击与特殊行为

常态治疗和近战分开。修女可以治疗自己。研究草药学（werewolf-herbalism）后，她治疗其他友军时会按对方已损失的生命额外恢复生命。狼形用法杖引雷，靠近时用爪攻击。

## 5. 天生技能

无。

## 6. 可获得技能

暗夜祝福（werewolf-ward）解锁时补足 20 SP，回合恢复 5 SP。人形花 20 SP 为友军增加 5 护甲，至施法方下回合开始。重复施放刷新，不耗行动。

## 7. 动画清单

Werewolf_Nun_Ward 复用举手姿态，友军身前闪光。

- Werewolf_Nun · Werewolf_Nun_Idle（CrownAnimationNotMoving）、Werewolf_Nun_Move（CrownAnimationMoving）、Werewolf_Nun_Hit_Light（CrownAnimationLightHit）、Werewolf_Nun_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Nun_Primary（CrownAnimationNotMoving）、Werewolf_Nun_Heal（CrownAnimationNotMoving）、Werewolf_Nun_Fatigue（CrownAnimationNotMoving）。
- Werewolf_Nun_Wolf · Werewolf_Nun_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Nun_Wolf_Move（CrownAnimationMoving）、Werewolf_Nun_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Nun_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Nun_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Nun_Wolf_Melee（CrownAnimationNotMoving）、Werewolf_Nun_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Nun_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Nun_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形出拳时后脚蹬地，侧身送肩，短风痕收在拳侧。踢腿时弧线扬至鞋尖。狼形近身下抓时将法杖向后收，爪风随另一只手的爪尖落下。施法与治疗沿用各自的动作。

待机的两张姿态按配置间隔交替。人形疲劳时双手扶膝，双脚着地，低头闭眼时头巾随肩部下沉。移动使用四张姿态，每帧 0.3 秒。狼形近战从俯身前探和抬爪上抓两张姿态中选取一张。两张姿态都沿用待机时的持杖手，靠近镜头的手臂从胸前伸出，腰包留在同侧。轻伤与重伤使用各自姿态，致死沿用重受击姿态。近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

狼形被投石机抛出后，双脚重踏，俯身以杖和空爪支撑。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_NUN_NAME 与 CROWN_WEREWOLF_NUN_DESC。征募头像键为 Crown_Avatar_Werewolf_Nun_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Nun/nun-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
