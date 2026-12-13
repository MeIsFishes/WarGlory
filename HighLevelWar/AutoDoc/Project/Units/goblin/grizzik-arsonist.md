# 纵火犯

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererArsonist` 属于铁冠王的「游荡者＋长矛手＋爆破手」召唤配方。

> 自从腰间的火药袋漏过一回，纵火犯就只能在最外圈烤火。<br>
> 他持梨花枪近身刺击，克制骑兵和飞行单位，命中后爆炸会波及敌我双方。

## 2. 单位定位

以梨花枪近战，命中后引发爆破。

## 3. 外观与武装

手持梨花枪，腰间系着火药。由铁冠王召唤。地面步兵以身体和支撑脚为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-arsonist.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererArsonist/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererArsonist_Idle`
- `Goblin_GrizzikFusion_WandererArsonist_Movement`
- `Goblin_GrizzikFusion_WandererArsonist_Fatigue`
- `Goblin_GrizzikFusion_WandererArsonist_MeleeAttack`
- `Goblin_GrizzikFusion_WandererArsonist_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererArsonist_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererArsonist_PrimaryAttack`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererArsonist`。攻击 `Goblin_GrizzikFusion_WandererArsonist_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererArsonist_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererArsonist`。
