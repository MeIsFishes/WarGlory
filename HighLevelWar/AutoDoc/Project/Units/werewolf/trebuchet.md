# 牵引式投石机

## 1. 基本信息与一句话描述

ID 为 Werewolf_Trebuchet。狼人阵营兵种。

> 吊兜还没挂好，狼人就排起了队。<br>
> 组装后，投石机可抛射落点不定的石弹，或将狼人投向指定空地。狼人落地时，落点上下左右四格内的敌我单位都会受到真实伤害。

## 2. 单位定位

远程攻城与运送友军。

## 3. 外观与武装

组装态展开长臂、牵绳与吊兜，拆卸态将梁架收在底车。发射时直木梁绕铁轴转到竖直位置，短臂落在两根斜撑之间，牵绳连向绞盘。

## 4. 攻击与特殊行为

组装与拆卸按己方回合完成。组装后可抛射石弹或投射狼形友军。

## 5. 天生技能

- 组装（werewolf-assemble）。消耗 1 回合组装投石机。
- 拆卸（werewolf-disassemble）。消耗 1 回合拆卸投石机。
- 抛射石弹（werewolf-stone）。射程 3～6，在选定地点 2 格内随机命中一格。
- 狼人投射（werewolf-throw）。将相邻的友方狼人抛到距投石机 3～6 格的空地。落点上下左右四格内的敌我单位各受到 7 点真实伤害。

## 6. 可获得技能

无。

## 7. 动画清单

- Werewolf_Trebuchet · Werewolf_Trebuchet_Idle（CrownAnimationNotMoving）、Werewolf_Trebuchet_Move（CrownAnimationMoving）、Werewolf_Trebuchet_Hit_Light（CrownAnimationLightHit）、Werewolf_Trebuchet_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Trebuchet_Assemble（CrownAnimationNotMoving）。
- Werewolf_Trebuchet_Assembled · Werewolf_Trebuchet_Assembled_Idle（CrownAnimationNotMoving）、Werewolf_Trebuchet_Assembled_Move（CrownAnimationMoving）、Werewolf_Trebuchet_Assembled_Hit_Light（CrownAnimationLightHit）、Werewolf_Trebuchet_Assembled_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_Trebuchet_Assembled_Stone（CrownAnimationNotMoving）、Werewolf_Trebuchet_Assembled_Throw（CrownAnimationNotMoving）、Werewolf_Trebuchet_Assembled_Disassemble（CrownAnimationNotMoving）。

## 8. 动画剧本

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。轻伤与重伤使用各自姿态，致死沿用重受击姿态。组装和拆卸各有独立姿态。

组装后的两种抛射各用一张 0.48 秒的发射姿态。车轮保持接地，木梁立起的同时响起一声重木撞击。石弹和狼人由各自的飞行表现绘制，吊兜里不再画一份载荷。

- 抛射石弹（Stone）在第 0 帧播放短促的弹弦声，绷紧的吊索向前伸直，绳头向上甩开。石弹从小皮兜开口处立即飞出，抵达后显示命中或落空。
- 狼人投射（Throw）在第 0 帧播放破空声。大皮兜向斜上方张开，松开的绳尾向下回卷。狼人从原来站立的格子起飞，蜷成与自身毛色一致的毛球，在 0.9 秒的弧线飞行中旋转 4 圈半。向左投时逆时针旋转，向右投时顺时针旋转。落地时毛球展开，狼人屈膝重踏，脚下扬起两股向外散开的烟尘，同时响起沉闷的撞地声和短促的摩擦声。0.32 秒后烟尘消散，狼人恢复待机。相邻四格内受伤的单位同时显示伤害。

## 9. 配置与资源索引

狼人投射动作引用 `Projectile_Werewolf_FurBall`，所有可投射的狼人共用[灰度毛球](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Trebuchet/Crown_Werewolf_FurBall.png)。模型表的 `TossTint` 决定毛色，市场摊主的狼形和摆摊形态使用相同颜色。12 种可投射外观各有一张 `TossLanding` 姿态，按被投单位的模型选择。

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_TREBUCHET_NAME 与 CROWN_WEREWOLF_TREBUCHET_DESC。征募头像键为 Crown_Avatar_Werewolf_Trebuchet_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

[石弹姿态](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Trebuchet/traction-trebuchet-assembled-stone.png)与[狼人投射姿态](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_Trebuchet/traction-trebuchet-assembled-throw.png)分别由 `Werewolf_Trebuchet_Assembled_Stone` 和 `Werewolf_Trebuchet_Assembled_Throw` 引用。两者通过 `CrownAnimationSound` 从 `impactWood_heavy_000` 至 `impactWood_heavy_004` 中选一个木击声，分别叠加 `Crown_Sfx_BowRelease` 和 `Crown_Sfx_Arrow`。
