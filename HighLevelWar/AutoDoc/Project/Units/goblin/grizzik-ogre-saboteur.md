# 食人魔破坏者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererOgreBomber` 属于铁冠王的「游荡者＋爆破手＋食人魔」召唤配方。

> 食人魔拿芭蕉叶蒙眼，靠往碗里投石子赢过好几顿饭。<br>
> 他投掷炸弹只伤单个目标，近战命中才会引发爆炸，波及附近的敌我双方。

## 2. 单位定位

可远程攻击，也能在近距离交战。

## 3. 外观与武装

用芭蕉叶遮脸并投掷炸弹。由铁冠王召唤。大型地面单位，以完整占地和双足为配准基准。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ogre-saboteur.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererOgreBomber/generation-index.json)。

## 4. 攻击与特殊行为

近战使用独立动作候选。远程模式使用独立出手帧，弹体或即时表现沿攻击配置。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 食人魔远攻 `grizzik-ogre-ranged`：按比例提高远程伤害。
- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- `goblin-poor-defense` 防御薄弱，沿哥布林大型单位通用被动生效。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererOgreBomber_Idle`
- `Goblin_GrizzikFusion_WandererOgreBomber_Movement`
- `Goblin_GrizzikFusion_WandererOgreBomber_Fatigue`
- `Goblin_GrizzikFusion_WandererOgreBomber_MeleeAttack`
- `Goblin_GrizzikFusion_WandererOgreBomber_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererOgreBomber_HitReaction_Heavy`
- `Goblin_GrizzikFusion_WandererOgreBomber_PrimaryAttack`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战在低位前踹和前下方砸拳之间选择。前踹时一脚支撑重心，另一脚朝目标蹬出，风痕沿脚的出击方向收束。下砸时双腿支撑重心，空手握拳，另一手握住向下弯垂的芭蕉叶，风痕随拳面落下。远程模式从独立出手帧发射。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererOgreBomber`。攻击 `Goblin_GrizzikFusion_WandererOgreBomber_Ranged`、`Goblin_GrizzikFusion_WandererOgreBomber_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererOgreBomber_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererOgreBomber`。
