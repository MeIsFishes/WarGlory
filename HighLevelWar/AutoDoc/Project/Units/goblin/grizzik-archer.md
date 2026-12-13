# 哥布林弓箭手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_Archer`；所属哥布林军阀召唤部队，由格里兹克同槽的弓组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

召唤槽 2 的弓箭手采用橄榄绿色皮肤、蓝围巾与腰布、黄褐皮革和深棕毛边。整套十四张动作以分组笔触处理皮肤、毛边、包革与弓木。出场时弓在手中，箭全在背后箭袋。刺击时手握箭杆，拉弓时箭尾贴住拉开的弦。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

无。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_Archer_Fatigue`；组 `Goblin_GrizzikFusion_Archer_Fatigue`。
- `Goblin_GrizzikFusion_Archer_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_Archer_HitReaction`。
- `Goblin_GrizzikFusion_Archer_HitReaction_Light`；组 `Goblin_GrizzikFusion_Archer_HitReaction`。
- `Goblin_GrizzikFusion_Archer_Idle`；组 `Goblin_GrizzikFusion_Archer_Idle`。
- `Goblin_GrizzikFusion_Archer_MeleeAttack`；组 `Goblin_GrizzikFusion_Archer_MeleeAttack`。
- `Goblin_GrizzikFusion_Archer_Movement`；组 `Goblin_GrizzikFusion_Archer_Movement`。
- `Goblin_GrizzikFusion_Archer_PrimaryAttack`；组 `Goblin_GrizzikFusion_Archer_PrimaryAttack`。
- `Goblin_GrizzikFusion_Archer_Spawn`，持弓举拳的召唤出场帧。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程抬弓向斜上方出箭，箭沿抛物线飞行，伤害表现等待箭抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `Archer`，技能 `grizzik-summon-archer`，召唤定义 `Archer`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_Archer`；模型 `Goblin_GrizzikFusion_Archer`。动画资源位于 Assets/Resources/Crown/Data/Animations/。

[固定镜头红青双向动作采样](../../../media/art/unit-redraw-20261211/grizzik-archer-native.png) · [逐帧原稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_Archer/generation-index.json)
