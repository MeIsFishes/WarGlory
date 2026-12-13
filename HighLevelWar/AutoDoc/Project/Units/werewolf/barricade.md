# 拒马

## 1. 基本信息与一句话描述

ID 为 Werewolf_Barricade。狼人阵营召唤物。

> 修篱笆剩下的结实木料，木匠总会留下。<br>
> 拒马是木匠建造的临时障碍，能封住地面通路。近战攻击拒马会受到反伤，攻击者的护甲可减免这部分伤害。

## 2. 单位定位

临时静态构装体，用来阻挡地面通路。

## 3. 外观与武装

交叉架设的尖木桩构成低矮木制障碍。

## 4. 攻击与特殊行为

木匠技能在空地建造拒马。拒马承受近战时反伤，在限定回合后消失。

## 5. 天生技能

- 拒马反伤（werewolf-retaliation）。受到近战伤害时反伤 10 点，计算护甲。

## 6. 可获得技能

无。

## 7. 动画清单

- Werewolf_Barricade · Werewolf_Barricade_Idle（CrownAnimationNotMoving）、Werewolf_Barricade_Hit_Light（CrownAnimationLightHit）、Werewolf_Barricade_Hit_Heavy（CrownAnimationHeavyHit）。

## 8. 动画剧本

待机的两张姿态按配置间隔交替。待机以固定地点展示。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_BARRICADE_NAME 与 CROWN_WEREWOLF_BARRICADE_DESC。征募头像键为 Crown_Avatar_Werewolf_Barricade_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。
