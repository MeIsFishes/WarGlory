# 游荡者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_Wanderer` 属于铁冠王的「游荡者」召唤配方。

> 蒙面游荡者又来铁冠王营里蹭饭了。<br>
> 他用小匕首近战，首次攻击获得优势，更容易打出高伤害。生命值低，不宜持久作战。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

持小匕首近战的蒙面哥布林。由铁冠王召唤。地面步兵以身体和支撑脚为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-wanderer.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_Wanderer/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- `grizzik-skirmisher` 散兵，首次近战与首次远程分别取得优势。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_Wanderer_Idle`
- `Goblin_GrizzikFusion_Wanderer_Movement`
- `Goblin_GrizzikFusion_Wanderer_Fatigue`
- `Goblin_GrizzikFusion_Wanderer_MeleeAttack`
- `Goblin_GrizzikFusion_Wanderer_HitReaction_Light`
- `Goblin_GrizzikFusion_Wanderer_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `Wanderer`。攻击 `Goblin_GrizzikFusion_Wanderer_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_Wanderer_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_Wanderer`。
