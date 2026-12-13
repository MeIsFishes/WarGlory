# 食人魔刺客

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererOgreAssassin` 属于铁冠王的「游荡者＋食人魔」召唤配方。

> 铁冠王招刺客，食人魔摘片芭蕉叶遮住脸便来应征。<br>
> 他体格强壮，以重拳近战，反击伤害只有主动攻击的一半。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

以芭蕉叶作掩护，用重拳近战。由铁冠王召唤。大型地面单位，以完整占地和双足为配准基准。

## 4. 攻击与特殊行为

近战使用独立动作候选。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- `goblin-poor-defense` 防御薄弱，沿哥布林大型单位通用被动生效。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererOgreAssassin_Idle`
- `Goblin_GrizzikFusion_WandererOgreAssassin_Movement`
- `Goblin_GrizzikFusion_WandererOgreAssassin_Fatigue`
- `Goblin_GrizzikFusion_WandererOgreAssassin_MeleeAttack`
- `Goblin_GrizzikFusion_WandererOgreAssassin_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererOgreAssassin_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战在直拳和上勾拳两张命中帧之间选择，使用通用近战音效。双脚压地，一手掩护，拳风沿出拳路线收向拳面。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererOgreAssassin`。攻击 `Goblin_GrizzikFusion_WandererOgreAssassin_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererOgreAssassin_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreAssassin`。
