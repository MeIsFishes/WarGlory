# 杀手

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererKiller` 属于铁冠王的「游荡者＋战士」召唤配方。

> 蒙面杀手接活时，总要问清目标穿什么颜色的衣裳。<br>
> 他身披轻甲，持弯刀近战，首次攻击获得优势，适合突袭关键目标。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

持弯刀的蒙面近战兵。由铁冠王召唤。地面步兵以身体和支撑脚为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-killer.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererKiller/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- `grizzik-skirmisher` 散兵，首次近战与首次远程分别取得优势。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererKiller_Idle`
- `Goblin_GrizzikFusion_WandererKiller_Movement`
- `Goblin_GrizzikFusion_WandererKiller_Fatigue`
- `Goblin_GrizzikFusion_WandererKiller_MeleeAttack`
- `Goblin_GrizzikFusion_WandererKiller_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererKiller_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererKiller`。攻击 `Goblin_GrizzikFusion_WandererKiller_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererKiller_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererKiller`。
