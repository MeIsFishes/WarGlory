# 食人魔突击兵

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererOgreAssault` 属于铁冠王的「游荡者＋战士＋食人魔」召唤配方。

> 食人魔突击兵开饭排头一个，出征也排头一个。<br>
> 他身披铠甲，以大木棒重击近处的敌人。生命值较高，适合带头突击，反击伤害减半。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

手持芭蕉叶和大木棒的食人魔。由铁冠王召唤。大型地面单位，以完整占地和双足为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ogre-assault.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererOgreAssault/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- `goblin-poor-defense` 防御薄弱，沿哥布林大型单位通用被动生效。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererOgreAssault_Idle`
- `Goblin_GrizzikFusion_WandererOgreAssault_Movement`
- `Goblin_GrizzikFusion_WandererOgreAssault_Fatigue`
- `Goblin_GrizzikFusion_WandererOgreAssault_MeleeAttack`
- `Goblin_GrizzikFusion_WandererOgreAssault_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererOgreAssault_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战在横挥与前下方劈击之间选择。下劈时木棒遮住叶片下缘，较宽的叶面挡在胸前，风痕沿棒头下落。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererOgreAssault`。攻击 `Goblin_GrizzikFusion_WandererOgreAssault_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererOgreAssault_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreAssault`。
