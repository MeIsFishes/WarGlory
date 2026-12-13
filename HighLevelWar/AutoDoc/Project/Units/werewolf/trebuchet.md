# 牵引式投石机

## 1. 基本信息与一句话描述

ID 为 Werewolf_Trebuchet。狼人阵营兵种。

> 吊兜还没挂好，狼人就排起了队。<br>
> 组装后，投石机可抛射落点不定的石弹，或将狼人投向指定空地。落地时狼人和周围敌我单位都会受伤。

## 2. 单位定位

远程攻城与运送友军。

## 3. 外观与武装

组装态展开长臂、牵绳与吊兜，拆卸态将梁架收在底车。

## 4. 攻击与特殊行为

组装与拆卸按己方回合完成。组装后可抛射石弹或投射狼形友军。

## 5. 天生技能

- 组装（werewolf-assemble）。消耗 1 回合组装投石机。
- 拆卸（werewolf-disassemble）。消耗 1 回合拆卸投石机。
- 抛射石弹（werewolf-stone）。射程 3～6，在选定地点 2 格内随机命中一格。
- 狼人投射（werewolf-throw）。将邻近狼人抛到 3～6 格外，落点周围 1 格同时受到 5 点伤害。

## 6. 可获得技能

无。

## 7. 动画清单

- Werewolf_Trebuchet · Werewolf_Trebuchet_Idle（CrownAnimationNotMoving）、Werewolf_Trebuchet_Move（CrownAnimationMoving）、Werewolf_Trebuchet_Hit_Light（CrownAnimationLightHit）、Werewolf_Trebuchet_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Trebuchet_Assemble（CrownAnimationNotMoving）。
- Werewolf_Trebuchet_Assembled · Werewolf_Trebuchet_Assembled_Idle（CrownAnimationNotMoving）、Werewolf_Trebuchet_Assembled_Move（CrownAnimationMoving）、Werewolf_Trebuchet_Assembled_Hit_Light（CrownAnimationLightHit）、Werewolf_Trebuchet_Assembled_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Trebuchet_Assembled_Stone（CrownAnimationNotMoving）、Werewolf_Trebuchet_Assembled_Throw（CrownAnimationNotMoving）、Werewolf_Trebuchet_Assembled_Disassemble（CrownAnimationNotMoving）。

## 8. 动画剧本

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_TREBUCHET_NAME 与 CROWN_WEREWOLF_TREBUCHET_DESC。征募头像键为 Crown_Avatar_Werewolf_Trebuchet_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。
