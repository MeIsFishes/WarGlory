# 野猪王骑兵

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_BoarKingCavalry`；所属哥布林军阀召唤部队，由格里兹克同槽的战+矛+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

具装食人魔骑在硕大无比的猪王背上，双手横握巨型狼牙棒，粗铁钉密布沉重棍头；骑手与坐骑均覆厚重甲片，整体仍为一个2×2单位。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

骑手和坐骑的甲片统一为宽的钢面与简洁的铆钉线，猪王外毛用大块鬃毛与清楚的棕色分面。 [红蓝双向动作](../../../media/art/unit-redraw-20261213/boar-king-cavalry.png)

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_BoarKingCavalry_Fatigue`；组 `Goblin_GrizzikFusion_BoarKingCavalry_Fatigue`。
- `Goblin_GrizzikFusion_BoarKingCavalry_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_BoarKingCavalry_HitReaction`。
- `Goblin_GrizzikFusion_BoarKingCavalry_HitReaction_Light`；组 `Goblin_GrizzikFusion_BoarKingCavalry_HitReaction`。
- `Goblin_GrizzikFusion_BoarKingCavalry_Idle`；组 `Goblin_GrizzikFusion_BoarKingCavalry_Idle`。
- `Goblin_GrizzikFusion_BoarKingCavalry_Movement`；组 `Goblin_GrizzikFusion_BoarKingCavalry_Movement`。
- `Goblin_GrizzikFusion_BoarKingCavalry_PrimaryAttack`；组 `Goblin_GrizzikFusion_BoarKingCavalry_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

- `Goblin_GrizzikFusion_BoarKingCavalry_Spawn`，独立的召唤出场举拳姿态。

## 8. 动画剧本

[`Goblin_GrizzikFusion_BoarKingCavalry_Movement`](../../../../Assets/Resources/Crown/Data/Animations/Goblin_GrizzikFusion_BoarKingCavalry_Movement.asset) 由 `CrownAnimationMoving` 选用，四帧各 0.3 秒，跨格连续循环。野猪王骑兵双手横持铁箍狼牙棒，甲片和蓝围巾随躯干轻起伏，猪王伸蹄、承重后收腿。同一镜头下的待机与移动见[朝右](../../../media/art/movement-ground-1219/units-2-right.png)和[朝左](../../../media/art/movement-ground-1219/units-2-left.png)对照。

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `BoarKingCavalry`，技能 `grizzik-summon-boarkingcavalry`，召唤定义 `BoarKingCavalry`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_BoarKingCavalry`；模型 `Goblin_GrizzikFusion_BoarKingCavalry`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
