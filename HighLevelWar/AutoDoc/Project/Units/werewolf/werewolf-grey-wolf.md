# 灰狼

## 1. 基本信息与一句话描述

狼人阵营野兽召唤物，单位 ID `Werewolf_GreyWolf`。由[布莱克](werewolf-blake.md)在满月中放出，能独立行动并认出主人的猎物。

## 2. 单位定位

地面近战单位，适合封路与追击。不占人口或英雄席位。登场时按主人的等级计算自身成长，满生命入场，在场期间等级固定，不能独立获取升级点。

## 3. 外观与武装

[Werewolf_GreyWolf](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Werewolf_GreyWolf.png) 使用灰褐长毛、蓝色颈饰和天然爪牙，姿势与随行时共用原画，单独配准。

## 4. 攻击与特殊行为

近身以 `Blake_Fang` 撕咬，自己结算受伤与击杀。主人已飞扑时，登场回合仍可反击和受疗。主人阵亡或月落时立即撤离，撤离不转移伤势、不产生击杀奖励。

## 5. 天生技能

英雄之路 `hero-road` 和英雄坚韧 `hero-tenacity`。首次撕咬主人的哨箭目标时可消耗其加成。

## 6. 可获得技能

没有独立可学技能。山野奔袭、厚毛、猛扑由主人购买，按出场时的升级生效。寻回猎犬可在灰狼咬杀敌人时同时治疗狼和主人。

## 7. 动画清单

每个模型单独选组。同组近战候选随机择一。下表中第一个链接指向动作资产，括号内为姿态帧。模型 ID 也是各动画 ID 的前缀。

| 模型 | 动画与帧 |
|---|---|
| Werewolf_GreyWolf | [Idle](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Idle.asset)（idleA idleB） · [Move](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Move.asset)（walk1 walk2 walk3 walk4） · [Fatigue](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Fatigue.asset)（tiredA tiredB） · [Hit_Light](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Hit_Light.asset)（hurt） · [Hit_Heavy](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Hit_Heavy.asset)（heavy） · [Bite_A](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Bite_A.asset)（biteA） · [Bite_B](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_GreyWolf_Bite_B.asset)（biteB） |

## 8. 动画剧本

- 放狼时从主人的位置起跳，0.4 秒后在相邻格落地。月白残影沿跃起路径消散，着地后切回待机并扬起一小团尘土。咬杀触发寻回猎犬时，绿色粒子只出现在实际恢复生命的单位身上。

- Idle 在停止时交替播放两张呼吸图，默认帧时长 2.4 秒，待机间隔在 2～3 秒间变化。Fatigue 用两张低头喘息姿势，解除后恢复待机。
- Move 在移动期间按每帧 0.3 秒循环。前进时四足交替着地，停止后回待机。镜像时脚底与朝向一同变化。
- Hit_Light 和 Hit_Heavy 按受击强度选择，单姿 0.3 秒，接触时播放对应轻重受击声，回声层在 0.6 秒内缩回至原比例并显现。随后恢复状态或进入退场流程。
- Bite 两种姿势为腾起和低扑，单次只播放一张，接触发生在开头，姿势 0.48 秒。攻击回声层放大至 1.2 倍并在 0.6 秒内淡出，动作结束后回到原位。

## 9. 配置与资源索引

- [猎手特效](../../../../Assets/Resources/Crown/Art/Effects/Blake/)与[哨箭声音](../../../../Assets/Resources/Crown/Audio/Crown_Blake_WhistleFlight.wav)。

- [单位](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)、[模型](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)、[攻击](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)、[技能](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)、[召唤](../../../../Assets/Resources/Crown/Data/CrownSummonCsvData.csv)。
- [独立原画](../../../../ArtSources/Animations/FrameBakeSources/blake/Layers/)与[逐帧校对](../../../../ArtSources/Animations/FrameBakeSources/blake/Index.html)。[运行图](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/)按模型 ID 分目录。
