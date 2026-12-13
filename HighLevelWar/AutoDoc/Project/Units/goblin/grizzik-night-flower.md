# 黑夜之花

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererNightFlower` 属于铁冠王的「游荡者＋弓箭手＋爆破手」召唤配方。

> 蒙面弓手夜里试弓，箭落处开了朵火花。<br>
> 他用木弓抛射，首次射击获得优势。远程命中会引发爆炸，能打击密集敌军，也会误伤友军。

## 2. 单位定位

可远程攻击，也能在近距离交战。

## 3. 外观与武装

哥布林用黑布遮住口鼻，背箭袋，手持木弓。待机时备箭，远程出手时将弓抬向斜上方。模型以身体和支撑脚为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-night-flower.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererNightFlower/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战使用独立动作候选。远程模式使用独立出手帧，弹体或即时表现沿攻击配置。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- `grizzik-skirmisher` 散兵，首次近战与首次远程分别取得优势。
- **爆破（远程）**（`grizzik-ranged-splash`）。箭矢命中后起爆，波及十字范围内的其他友军和敌军。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererNightFlower_Idle`
- `Goblin_GrizzikFusion_WandererNightFlower_Movement`
- `Goblin_GrizzikFusion_WandererNightFlower_Fatigue`
- `Goblin_GrizzikFusion_WandererNightFlower_MeleeAttack`
- `Goblin_GrizzikFusion_WandererNightFlower_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererNightFlower_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererNightFlower_PrimaryAttack`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。远程帧表现松弦后的伸臂和回手，身体以支撑脚配准，出手点随弓身和朝向一起配准。箭矢沿弧线飞行，命中点触发远程爆破。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererNightFlower`。攻击 `Goblin_GrizzikFusion_WandererNightFlower_Ranged`、`Goblin_GrizzikFusion_WandererNightFlower_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererNightFlower_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererNightFlower`。
