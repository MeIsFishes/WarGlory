# 刀骑兵

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_BoarSwordsman`；所属哥布林军阀召唤部队，由格里兹克同槽的战+猪组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

铁甲骑手压低身子骑在野猪上，手持弧刃军刀；肩甲与坐骑獠牙形成一对向前的尖角。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

无。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_BoarSwordsman_Fatigue`；组 `Goblin_GrizzikFusion_BoarSwordsman_Fatigue`。
- `Goblin_GrizzikFusion_BoarSwordsman_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_BoarSwordsman_HitReaction`。
- `Goblin_GrizzikFusion_BoarSwordsman_HitReaction_Light`；组 `Goblin_GrizzikFusion_BoarSwordsman_HitReaction`。
- `Goblin_GrizzikFusion_BoarSwordsman_Idle`；组 `Goblin_GrizzikFusion_BoarSwordsman_Idle`。
- `Goblin_GrizzikFusion_BoarSwordsman_Movement`；组 `Goblin_GrizzikFusion_BoarSwordsman_Movement`。
- `Goblin_GrizzikFusion_BoarSwordsman_PrimaryAttack`；组 `Goblin_GrizzikFusion_BoarSwordsman_PrimaryAttack`。
- `Goblin_GrizzikFusion_BoarSwordsman_Spawn`，召唤出场。

十三张独立姿态覆盖双普通待机、双疲劳待机、四帧换步、上挑和下劈、轻重受击及召唤出场。死亡复用重受击。

## 8. 动画剧本

[`Goblin_GrizzikFusion_BoarSwordsman_Movement`](../../../../Assets/Resources/Crown/Data/Animations/Goblin_GrizzikFusion_BoarSwordsman_Movement.asset) 由 `CrownAnimationMoving` 选用，四帧各 0.3 秒，跨格连续循环。刀骑兵一手扬弧刀，一手持皮缰，肩甲和蓝围巾随骑手移动，野猪伸蹄后屈腿收步。同一镜头下的待机与移动见[朝右](../../../media/art/movement-ground-1219/units-2-right.png)和[朝左](../../../media/art/movement-ground-1219/units-2-left.png)对照。

移动时，蹄声随坐骑的落脚节奏交替响起。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `BoarSwordsman`，技能 `grizzik-summon-boarswordsman`，召唤定义 `BoarSwordsman`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_BoarSwordsman`；模型 `Goblin_GrizzikFusion_BoarSwordsman`。动画资源位于 Assets/Resources/Crown/Data/Animations/。

[完整透明姿态原图](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GrizzikFusion_BoarSwordsman/)与运行帧使用同一套帧键。骑手头部标记按各重绘姿态配准，并以正式控制器的左右朝向逐帧核对。
