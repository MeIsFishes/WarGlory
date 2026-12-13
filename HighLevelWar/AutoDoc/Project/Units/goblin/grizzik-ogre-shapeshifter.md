# 食人魔化形者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererOgreShapeshifter` 属于铁冠王的「游荡者＋野猪＋食人魔」召唤配方。

> 铁冠王办赛跑，这食人魔戴上野猪面具就去跟骑手比。<br>
> 他挥舞大骨棒近战，移动快，主动攻击威力强，但体型大，不便穿过狭道。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

戴野猪面具，以大骨棒敲击。由铁冠王召唤。大型地面单位，以完整占地和双足为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ogre-shapeshifter.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererOgreShapeshifter/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- `goblin-poor-defense` 防御薄弱，沿哥布林大型单位通用被动生效。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererOgreShapeshifter_Idle`
- `Goblin_GrizzikFusion_WandererOgreShapeshifter_Movement`
- `Goblin_GrizzikFusion_WandererOgreShapeshifter_Fatigue`
- `Goblin_GrizzikFusion_WandererOgreShapeshifter_MeleeAttack`
- `Goblin_GrizzikFusion_WandererOgreShapeshifter_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererOgreShapeshifter_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererOgreShapeshifter`。攻击 `Goblin_GrizzikFusion_WandererOgreShapeshifter_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererOgreShapeshifter_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreShapeshifter`。
