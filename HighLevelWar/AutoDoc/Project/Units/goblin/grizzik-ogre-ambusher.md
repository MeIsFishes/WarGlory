# 食人魔伏击者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererOgreArcher` 属于铁冠王的「游荡者＋弓箭手＋食人魔」召唤配方。

> 捉迷藏时，食人魔披了一身树叶，偏忘了藏起巨弓。<br>
> 他用巨弓远射，对飞行单位伤害较高。首次射击获得优势，但反击伤害减半。

## 2. 单位定位

可远程攻击，也能在近距离交战。

## 3. 外观与武装

以树叶伪装，使用巨弓射击。由铁冠王召唤。大型地面单位，以完整占地和双足为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ogre-ambusher.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererOgreArcher/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战使用独立动作候选。巨弓接触时直接命中，重箭斜插目标格并播放脱手声，沿用巨弓射手的命中表现。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 食人魔远攻 `grizzik-ogre-ranged`：按比例提高远程伤害。
- `goblin-poor-defense` 防御薄弱，沿哥布林大型单位通用被动生效。
- `grizzik-skirmisher` 散兵，首次近战与首次远程分别取得优势。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererOgreArcher_Idle`
- `Goblin_GrizzikFusion_WandererOgreArcher_Movement`
- `Goblin_GrizzikFusion_WandererOgreArcher_Fatigue`
- `Goblin_GrizzikFusion_WandererOgreArcher_MeleeAttack`
- `Goblin_GrizzikFusion_WandererOgreArcher_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererOgreArcher_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererOgreArcher_PrimaryAttack`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选择单帧命中姿势。远程帧双脚压地，前手平举巨弓，后手在脸侧拉满弓弦，单箭平搭。接触时在目标格播放重箭插地与脱手声。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererOgreArcher`。攻击 `Goblin_GrizzikFusion_WandererOgreArcher_Ranged`、`Goblin_GrizzikFusion_WandererOgreArcher_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererOgreArcher_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreArcher`。
