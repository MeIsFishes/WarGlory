# 火箭食人魔

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_RocketOgre`；所属哥布林军阀召唤部队，由格里兹克同槽的弓+爆+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

食人魔使用类似大口径枪管的完整封闭粗铁筒发射器，厚管口、深色管膛及自然前后握持明确，背后的备用火箭由肩腰带固定。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

筒身用大块深灰色面和少量亮边表现哑光铁壳。发射时收肩、微屈膝，发射筒延续待机的长度和前后握点，炮口放平，开火时从炮口中心喷出灰褐色烟。[当前远程帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_RocketOgre/Crown_GOB_GrizzikFusion_RocketOgre_Ranged_01.png)

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程开火即命中并在目标模型中心播放爆炸。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 食人魔远攻 `grizzik-ogre-ranged`：按比例提高远程伤害。
- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- **爆破（远程）**（`grizzik-ranged-splash`）。远程命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_RocketOgre_Fatigue`；组 `Goblin_GrizzikFusion_RocketOgre_Fatigue`。
- `Goblin_GrizzikFusion_RocketOgre_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_RocketOgre_HitReaction`。
- `Goblin_GrizzikFusion_RocketOgre_HitReaction_Light`；组 `Goblin_GrizzikFusion_RocketOgre_HitReaction`。
- `Goblin_GrizzikFusion_RocketOgre_Idle`；组 `Goblin_GrizzikFusion_RocketOgre_Idle`。
- `Goblin_GrizzikFusion_RocketOgre_MeleeAttack`；组 `Goblin_GrizzikFusion_RocketOgre_MeleeAttack`。
- `Goblin_GrizzikFusion_RocketOgre_Movement`；组 `Goblin_GrizzikFusion_RocketOgre_Movement`。
- `Goblin_GrizzikFusion_RocketOgre_PrimaryAttack`；组 `Goblin_GrizzikFusion_RocketOgre_PrimaryAttack`。
- `Goblin_GrizzikFusion_RocketOgre_MuzzleSmoke`，炮口烟叠加动画。
- `Goblin_GrizzikFusion_RocketOgre_CannonImpact`，目标中心爆炸动画。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

- `Goblin_GrizzikFusion_RocketOgre_Spawn`，独立的召唤出场举拳姿态。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程首帧同时播放炮声、炮口烟与命中爆炸。炮口烟跟随身体向后滑动，0.94 秒滑行 0.32 格。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `RocketOgre`，技能 `grizzik-summon-rocketogre`，召唤定义 `RocketOgre`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_RocketOgre`；模型 `Goblin_GrizzikFusion_RocketOgre`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
