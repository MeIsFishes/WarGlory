# 铁匠

## 1. 基本信息与一句话描述

ID 为 Werewolf_Blacksmith。狼人阵营兵种。

> 铁铺里，补锅的乡亲常让军士先来。<br>
> 铁匠能为人形军士换上狼形武器。化狼后，他用铁锤击杀敌人时会击飞尸体，伤及沿途单位。

## 2. 单位定位

唯一重击步兵，兼顾军士武装与击杀后的沿途伤害。

## 3. 外观与武装

人形用铁锤，狼形铁锤带方形锤面与下弯尖喙。

## 4. 攻击与特殊行为

两态使用破甲攻击。人形更换友军攻击组，狼形击杀后沿受击方向结算路径伤害。

## 5. 天生技能

- 行当竞争（`werewolf-trade-competition`）。在场时提高铁匠、市场摊主、厨师和酒馆老板的招募金价。每名在场者各提供一份加价，离队时撤回自己的加价。
- 精良武器（werewolf-fine-weapons）。为范围内一名友方军士换装，持续 2 回合。持剑军士获得横扫，持矛军士获得贯穿，火枪军士改用近战普攻并获得霰弹射击与霰弹扩散。换装保留人形的生命和移动力。
- 击飞（werewolf-throw-corpse）。击杀敌人后尸体沿受击方向飞出 3 格，对路径上的单位造成 10 加上死者最大生命 20% 的伤害。

## 6. 可获得技能

矿石精炼把新施放的精良武器从 2 回合延长至 3 回合。巨力挥舞把击飞沿途伤害中死者最大生命的占比提高到 30%。

## 7. 动画清单

- Werewolf_Blacksmith · Werewolf_Blacksmith_Idle（CrownAnimationNotMoving）、Werewolf_Blacksmith_Move（CrownAnimationMoving）、Werewolf_Blacksmith_Hit_Light（CrownAnimationLightHit）、Werewolf_Blacksmith_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Blacksmith_Primary（CrownAnimationNotMoving）、Werewolf_Blacksmith_Fatigue（CrownAnimationNotMoving）、Werewolf_Blacksmith_FineWeapons（CrownAnimationNotMoving）。
- Werewolf_Blacksmith_Wolf · Werewolf_Blacksmith_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Blacksmith_Wolf_Move（CrownAnimationMoving）、Werewolf_Blacksmith_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Blacksmith_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Blacksmith_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Blacksmith_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Blacksmith_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Blacksmith_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形单手落锤时，宽平端朝上，窄尖端向下打。狼形收锤伸爪时，三道爪风随爪尖落下。狼形挥锤时转腕压柄，让弯尖朝下，弧线沿锤头的下落方向收尾。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

人形施放精良武器时低头看向身前的铁砧。第一帧举锤 0.40 秒，第二帧敲下并保持 0.64 秒。军士身前的金锤在第 0.10 秒出现，随铁匠落锤敲至军士胸甲下沿。砧面与金锤同时迸出火花，响起一声金属敲击。金锤短暂回弹，最后 0.30 秒渐隐。白色光柱从第 0.40 秒敲下时亮起，军士同步换装。光柱从展开帧开始，等比例放大两倍，在第 1.04 秒与动作一起结束。狼形直接击杀敌军时，死者随致死受击沿伤害方向抛飞，接近终点后淡出。

狼形被投石机抛出后，双脚重踏，压低铁锤，另一爪撑地。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_BLACKSMITH_NAME 与 CROWN_WEREWOLF_BLACKSMITH_DESC。征募头像键为 Crown_Avatar_Werewolf_Blacksmith_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[精良武器动作](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Blacksmith_FineWeapons.asset) 通过 [双对象叠层](../../../Task/TaskGraph/CrownAnimationPairedOverlayPresentation.md) 播放 [砧面火花](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Forge_AnvilSparks.asset) 、[锻造光柱](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Forge_WhiteColumn.asset) 和 [金锤](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Forge_HammerMark.asset)，第二帧触发 [敲砧声](../../../../Assets/Resources/Sound/CrownBattleFoley/Crown_ForgeAnvil.wav)。[动画剧本](#8-动画剧本)

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Blacksmith/blacksmith-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
