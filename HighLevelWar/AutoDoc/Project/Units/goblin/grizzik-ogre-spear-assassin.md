# 食人魔长枪刺客

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererOgreSpearman` 属于铁冠王的「游荡者＋长矛手＋食人魔」召唤配方。以削尖长木杆刺击的食人魔。由铁冠王召唤。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

食人魔挺身用芭蕉叶挡住半张脸，另一手握笔直、粗壮的削尖木杆。战场身体高度与食人魔突击兵对齐，脚底对准大型地面单位的支撑基线。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- `goblin-poor-defense` 防御薄弱，沿哥布林大型单位通用被动生效。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererOgreSpearman_Idle`
- `Goblin_GrizzikFusion_WandererOgreSpearman_Movement`
- `Goblin_GrizzikFusion_WandererOgreSpearman_Fatigue`
- `Goblin_GrizzikFusion_WandererOgreSpearman_MeleeAttack`
- `Goblin_GrizzikFusion_WandererOgreSpearman_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererOgreSpearman_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动使用交替支撑的两帧。近战在平刺与上挑之间选择。平刺的风痕与木杆平行，上挑的斜弧从矛尖下方升到接触点。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererOgreSpearman`。攻击 `Goblin_GrizzikFusion_WandererOgreSpearman_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererOgreSpearman_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreSpearman`。
