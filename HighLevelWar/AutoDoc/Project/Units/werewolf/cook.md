# 厨师

## 1. 基本信息与一句话描述

ID 为 Werewolf_Cook。狼人阵营兵种。

> 厨师的锅里总有热菜，前线从不缺食材。<br>
> 他用佳肴治疗友军，附近有单位死亡时恢复 SP。化狼后改用大屠刀近战，伤害大幅提高。

## 2. 单位定位

唯一治疗支援单位，可通过附近战斗继续获得技能点。

## 3. 外观与武装

人形持铁锅，狼形使用宽刃屠刀。

## 4. 攻击与特殊行为

人形佳肴恢复友军，狼形近战伤害更高。附近死亡与狼形击杀补充技能点。

## 5. 天生技能

- 行当竞争（`werewolf-trade-competition`）。在场时提高铁匠、市场摊主、厨师和酒馆老板的招募金价。每名在场者各提供一份加价，离队时撤回自己的加价。
- 新鲜的食材（werewolf-fresh-food）。周围 3 格内每有一个单位死亡，恢复 1 SP。
- 上等佳肴（werewolf-meal）。仅限人形。消耗 5 SP，为 3 格内一名友军恢复 18～28 点生命。
- 开膛破肚（werewolf-butcher）。亲手击杀单位时恢复 5 SP。

## 6. 可获得技能

宫廷技艺使上等佳肴恢复 24～38 HP。巨力拆解使狼形攻击提高到 32～47。厨师只接受自然回复、新鲜的食材和开膛破肚的 SP 回复。

## 7. 动画清单

- Werewolf_Cook · Werewolf_Cook_Idle（CrownAnimationNotMoving）、Werewolf_Cook_Move（CrownAnimationMoving）、Werewolf_Cook_Hit_Light（CrownAnimationLightHit）、Werewolf_Cook_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Cook_Primary（CrownAnimationNotMoving）、Werewolf_Cook_Fatigue（CrownAnimationNotMoving）、Werewolf_Cook_Meal（CrownAnimationNotMoving）。
- 上等佳肴的人形颠锅动作共八帧，两轮各一秒。颠锅结束后，另用 `cook-human-meal` 收锅至身前并停稳 0.5 秒，再切换至 `cook-human-meal-toss` 抬手抛出。每轮依次使用 `cook-human-meal`、`cook-human-meal-dip`、`cook-human-meal-lift`、`cook-human-meal-toss`。目标播放共用的 `Shared_Effects_HealingImpact` 治疗动画。
- Werewolf_Cook_Wolf · Werewolf_Cook_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_Cook_Wolf_Move（CrownAnimationMoving）、Werewolf_Cook_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_Cook_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Cook_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_Cook_Wolf_Fatigue（CrownAnimationNotMoving）。

- [Werewolf_Cook_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_Cook_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

## 8. 动画剧本

人形横击时立起锅面，上挑时翻腕让锅底朝上，风痕收在锅沿。狼形一招向下劈砍，另一招把菜刀放平，刃口朝里，转身横劈。横劈时左臂屈肘抬到胸前，左爪半张，右手持刀，刀风随刀刃横向扫出。

人形疲劳时，厨师弯腰扶膝，另一只手用拇指压住锅柄，四指从下方扣住。锅柄斜向外下方，铁锅垂在小腿旁。两帧间双脚站稳，握锅的手保持原位。厨师从张口喘气转为闭眼低头，肩膀和领巾随之下沉。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

上等佳肴。厨师原地颠锅两次。第一轮低头收锅，屈膝压腕，向前上挑，扬锅接住落下的肉。第二轮再次颠起烤肉，接住时把锅收回身前，滋啦声停止。厨师端稳 0.5 秒，随后重新抬手扬锅，将肉抛向友军。出手时响起与市场摊主相同的抛掷声，随后厨师回到待机。烤肉在友军身前分成三片，金色油光和热气淡去后，治疗声与绿色治疗雨同时出现，生命条和回复数字同步更新。

狼形被投石机抛出后，双脚重踏，握住菜刀，以另一爪撑地。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_COOK_NAME 与 CROWN_WEREWOLF_COOK_DESC。征募头像键为 Crown_Avatar_Werewolf_Cook_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

`Werewolf_Cook_Normal_Meal` 仅供技能使用。人形动作见 `CrownAnimation_Werewolf_Cook_Meal.asset`，首次颠锅回落见 `CrownAnimation_Werewolf_Cook_MealFlip.asset`，投射物见 `CrownProjectileCsvData.csv` 的 `Projectile_CookRoast`。材质与烤肉贴图位于 `Assets/Resources/Crown/Art/Effects/`，煎肉拟音位于 `Assets/Resources/Sound/CrownBattleFoley/Crown_CookSizzle.wav`。抛掷和治疗分别复用 `Crown_Sfx_BombRelease` 与 `Crown_Sfx_Heal`。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Cook/cook-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。
