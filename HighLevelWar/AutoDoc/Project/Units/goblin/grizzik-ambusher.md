# 伏击者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererAmbusher` 属于铁冠王的「游荡者＋弓箭手」召唤配方。

> 蒙面伏击者常替伙夫赶走偷肉的鸟。<br>
> 他用木弓远射，对飞行单位伤害较高，首次射击和首次近战各获得一次优势。

## 2. 单位定位

可远程攻击，也能在近距离交战。

## 3. 外观与武装

用木弓射击的蒙面哥布林。由铁冠王召唤。地面步兵以身体和支撑脚为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ambusher.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererAmbusher/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战使用独立动作候选。远程模式使用独立出手帧，弹体或即时表现沿攻击配置。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- `grizzik-skirmisher` 散兵，首次近战与首次远程分别取得优势。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererAmbusher_Idle`
- `Goblin_GrizzikFusion_WandererAmbusher_Movement`
- `Goblin_GrizzikFusion_WandererAmbusher_Fatigue`
- `Goblin_GrizzikFusion_WandererAmbusher_MeleeAttack`
- `Goblin_GrizzikFusion_WandererAmbusher_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererAmbusher_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererAmbusher_PrimaryAttack`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。远程模式从独立出手帧发射。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererAmbusher`。攻击 `Goblin_GrizzikFusion_WandererAmbusher_Ranged`、`Goblin_GrizzikFusion_WandererAmbusher_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererAmbusher_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererAmbusher`。
