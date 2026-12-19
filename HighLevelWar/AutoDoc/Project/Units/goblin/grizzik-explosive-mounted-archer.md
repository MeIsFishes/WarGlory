# 爆破骑射手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_ExplosiveMountedArcher`；所属哥布林军阀召唤部队，由格里兹克同槽的弓+爆+猪组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

骑手在鞍上拉弓，箭头装着小型火药筒，箭袋按箭头形状加宽；爆破特征沿弓箭集中，坐骑保持轻鞍。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

地图模型的 14 张正式动作帧已在透明底上逐帧重绘。近战保留箭尖短风痕和原有的斜向短痕，橙焰贴于箭尖。出场帧保留举手姿势。见[正式动作采样](../../../media/art/unit-redraw-20261211/grizzik-explosive-mounted-archer.png)和[逐帧原稿索引](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_ExplosiveMountedArcher/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- **爆破（远程）**（`grizzik-ranged-splash`）。远程命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_ExplosiveMountedArcher_Fatigue`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_Fatigue`。
- `Goblin_GrizzikFusion_ExplosiveMountedArcher_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveMountedArcher_HitReaction_Light`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveMountedArcher_Idle`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_Idle`。
- `Goblin_GrizzikFusion_ExplosiveMountedArcher_MeleeAttack`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_MeleeAttack`。
- `Goblin_GrizzikFusion_ExplosiveMountedArcher_Movement`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_Movement`。
- `Goblin_GrizzikFusion_ExplosiveMountedArcher_PrimaryAttack`；组 `Goblin_GrizzikFusion_ExplosiveMountedArcher_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

[`Goblin_GrizzikFusion_ExplosiveMountedArcher_Movement`](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Goblin_GrizzikFusion_ExplosiveMountedArcher_Movement.asset) 由 `CrownAnimationMoving` 选用，四帧各 0.3 秒，跨格连续循环。爆破骑射手跨坐棕毛野猪，保持竖弓、背箭袋和带火的横箭，坐骑交替伸蹄与收腿。同一镜头下的待机与移动见[朝右](../../../media/art/movement-ground-1219/units-1-right.png)和[朝左](../../../media/art/movement-ground-1219/units-1-left.png)对照。

移动时，蹄声随坐骑的落脚节奏交替响起。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B。近战接触姿态与实际挥动方向一致；远程从鞍上持弓处出箭，箭沿直线飞行，伤害表现等待箭抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `ExplosiveMountedArcher`，技能 `grizzik-summon-explosivemountedarcher`，召唤定义 `ExplosiveMountedArcher`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_ExplosiveMountedArcher`；模型 `Goblin_GrizzikFusion_ExplosiveMountedArcher`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
