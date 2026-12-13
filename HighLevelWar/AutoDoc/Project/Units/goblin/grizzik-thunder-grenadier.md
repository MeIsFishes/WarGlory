# 战场奇兵

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererThunderRider` 属于铁冠王的「游荡者＋弓箭手＋野猪」召唤配方。

> 喂食哨一响，野猪便驮着弓手直奔食槽。<br>
> 他骑野猪射箭，近身由坐骑冲顶，首次远射和首次近战各获得一次优势。移动快，但射程短。

## 2. 单位定位

可远程攻击，也能在近距离交战。

## 3. 外观与武装

蒙面哥布林骑着棕毛野猪，手持木制反曲弓，箭袋背在身后。动画按坐骑躯干尺度和承重蹄底配准。

地图模型有 13 张独立姿态。移动时野猪前后蹄交替伸展、收拢，骑手随鞍起伏，保留坐骑躯干的体量。[红蓝双向动作](../../../media/art/unit-redraw-20261213/thunder-grenadier.png) · [逐帧制作记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261213/generation-index.json)

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战由野猪低头冲顶或抬头挑撞。远程以骑射箭平射，出手时播放弓弦声。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- `grizzik-skirmisher` 散兵，首次近战与首次远程分别取得优势。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererThunderRider_Idle`
- `Goblin_GrizzikFusion_WandererThunderRider_Movement`
- `Goblin_GrizzikFusion_WandererThunderRider_Fatigue`
- `Goblin_GrizzikFusion_WandererThunderRider_MeleeAttack`
- `Goblin_GrizzikFusion_WandererThunderRider_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererThunderRider_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererThunderRider_PrimaryAttack`

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

普通待机和疲劳各交替两幅姿态。移动以四个步相表现野猪两侧蹄的承重交换，每帧0.3秒。近战在两张野猪顶撞姿势中选用一张，骑手一手持弓、一手握缰。远程从独立满弓搭箭帧发射，离弓点对齐箭杆搭弓处。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererThunderRider`。攻击 `Goblin_GrizzikFusion_WandererThunderRider_Ranged`、`Goblin_GrizzikFusion_WandererThunderRider_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererThunderRider_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererThunderRider`。
