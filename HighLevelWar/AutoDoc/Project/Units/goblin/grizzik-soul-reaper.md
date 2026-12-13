# 索魂人

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererSoulReaper` 属于铁冠王的「游荡者＋长矛手＋野猪」召唤配方。

> 索魂人回营，常顺路割些草铺床。<br>
> 他骑野猪挥动长柄镰刀，移动快，对骑兵和飞行单位的近战伤害较高，适合拦截侧翼来敌。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

骑野猪挥动长柄镰刀。由铁冠王召唤。野猪骑兵以坐骑躯干和蹄底为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-soul-reaper.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererSoulReaper/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

无。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererSoulReaper_Idle`
- `Goblin_GrizzikFusion_WandererSoulReaper_Movement`
- `Goblin_GrizzikFusion_WandererSoulReaper_Fatigue`
- `Goblin_GrizzikFusion_WandererSoulReaper_MeleeAttack`
- `Goblin_GrizzikFusion_WandererSoulReaper_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererSoulReaper_HitReaction_Heavy`

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererSoulReaper`。攻击 `Goblin_GrizzikFusion_WandererSoulReaper_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererSoulReaper_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererSoulReaper`。
