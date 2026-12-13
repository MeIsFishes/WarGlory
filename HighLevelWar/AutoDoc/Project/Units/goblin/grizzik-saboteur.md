# 破坏者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererSaboteur` 属于铁冠王的「游荡者＋爆破手」召唤配方。

> 破坏者一来借火，伙夫便把他往灶外赶。<br>
> 他投掷点燃引信的炸弹，射程较短。爆炸能杀伤密集敌军，也会波及目标旁的友军。

## 2. 单位定位

可远程攻击，也能在近距离交战。

## 3. 外观与武装

投掷点燃引信的炸弹。由铁冠王召唤。地面步兵以身体和支撑脚为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-saboteur.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererSaboteur/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。远程模式使用独立出手帧，弹体或即时表现沿攻击配置。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- **爆破（远程）**（`grizzik-ranged-splash`）。远程投弹命中后起爆，波及十字范围内的其他友军和敌军。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererSaboteur_Idle`
- `Goblin_GrizzikFusion_WandererSaboteur_Movement`
- `Goblin_GrizzikFusion_WandererSaboteur_Fatigue`
- `Goblin_GrizzikFusion_WandererSaboteur_MeleeAttack`
- `Goblin_GrizzikFusion_WandererSaboteur_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererSaboteur_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererSaboteur_PrimaryAttack`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。远程模式从独立出手帧发射。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererSaboteur`。攻击 `Goblin_GrizzikFusion_WandererSaboteur_Ranged`、`Goblin_GrizzikFusion_WandererSaboteur_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererSaboteur_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererSaboteur`。
