# 爆裂袭击者

## 1. 基本信息与一句话描述

单位 `Goblin_GrizzikFusion_WandererBlastRaider` 属于铁冠王的「游荡者＋战士＋爆破手」召唤配方。

> 搭帐篷时，大伙儿只借过一回他的爆裂锤。<br>
> 他挥锤近战，命中后引发爆炸，对密集敌军效果显著，也会伤及目标周围的友军。

## 2. 单位定位

承担近战，适合在相邻格攻击。

## 3. 外观与武装

戴蓝色缝线兜帽与深色面罩，双手握长木柄爆裂锤。战锤采用厚圆鼓钢锤头和七孔打击面。

地图模型的普通待机、疲劳、轻重受击和移动八张主体帧使用独立透明画稿。攻击沿用原有动作设计。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-blast-raider.png)和[游荡者系动作重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_WandererBlastRaider/generation-index.json)。

## 4. 攻击与特殊行为

近战有上挥和下砸两种姿势，锤头在两个姿势中均会喷火。召唤物受玩家指挥，到期撤离。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。铁冠王的升级决定召唤的单位组合。

## 7. 动画清单

- `Goblin_GrizzikFusion_WandererBlastRaider_Idle`
- `Goblin_GrizzikFusion_WandererBlastRaider_Movement`
- `Goblin_GrizzikFusion_WandererBlastRaider_Fatigue`
- `Goblin_GrizzikFusion_WandererBlastRaider_MeleeAttack`
- `Goblin_GrizzikFusion_WandererBlastRaider_HitReaction_Light`
- `Goblin_GrizzikFusion_WandererBlastRaider_HitReaction_Heavy`

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通待机和疲劳各交替两幅姿态。移动用四张完整姿态交替表现承重与经过，每帧 0.3 秒。近战选取上挥或下砸的命中姿势。上挥时打击面的孔向前喷焰。下砸时七孔打击面贴近地面，火焰从锤面朝下喷出，落地后沿攻击方向向前扩散。白色风痕沿挥锤轨迹收在锤头。轻重受击按反应条件分流，致死复用重受击。

## 9. 配置与资源索引

召唤配方 `WandererBlastRaider`。攻击 `Goblin_GrizzikFusion_WandererBlastRaider_Melee`。透明头像 `Crown_Avatar_Goblin_GrizzikFusion_WandererBlastRaider_Transparent`。动画位于 `Assets/Resources/Crown/Data/Animations/`，正式帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_WandererBlastRaider`。
