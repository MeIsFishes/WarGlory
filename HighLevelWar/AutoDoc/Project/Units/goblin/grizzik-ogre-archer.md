# 巨弓射手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_OgreArcher`；所属哥布林军阀召唤部队，由格里兹克同槽的弓+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

食人魔用粗臂拉开宽大的硬弓，弓臂以铁箍加固，箭杆如木桩；形象重点是蛮力拉弓。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

地图模型的 14 张正式动作帧采用独立透明原图。巨弓保留木弓、铁箍和粗箭。平射时箭沿原搭箭处出手，近战分别用粗箭直刺和低踢。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ogre-archer.png)和[逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_OgreArcher/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 食人魔远攻 `grizzik-ogre-ranged`：按比例提高远程伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_OgreArcher_Fatigue`；组 `Goblin_GrizzikFusion_OgreArcher_Fatigue`。
- `Goblin_GrizzikFusion_OgreArcher_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_OgreArcher_HitReaction`。
- `Goblin_GrizzikFusion_OgreArcher_HitReaction_Light`；组 `Goblin_GrizzikFusion_OgreArcher_HitReaction`。
- `Goblin_GrizzikFusion_OgreArcher_Idle`；组 `Goblin_GrizzikFusion_OgreArcher_Idle`。
- `Goblin_GrizzikFusion_OgreArcher_MeleeAttack`；组 `Goblin_GrizzikFusion_OgreArcher_MeleeAttack`。
- `Goblin_GrizzikFusion_OgreArcher_Movement`；组 `Goblin_GrizzikFusion_OgreArcher_Movement`。
- `Goblin_GrizzikFusion_OgreArcher_PrimaryAttack`；组 `Goblin_GrizzikFusion_OgreArcher_PrimaryAttack`。
- `Goblin_GrizzikFusion_OgreArcher_GroundImpact`；远程命中时播放的插地弹体。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

[`Goblin_GrizzikFusion_OgreArcher_Movement`](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Goblin_GrizzikFusion_OgreArcher_Movement.asset) 由 `CrownAnimationMoving` 选用，四帧各 0.3 秒，跨格连续循环。巨弓射手保持箭袋和肩部高度，手握硬弓与粗木箭，裹脚交替承重，过步时低抬脚。同一镜头下的待机与移动见[朝右](../../../media/art/movement-ground-1219/units-2-right.png)和[朝左](../../../media/art/movement-ground-1219/units-2-left.png)对照。

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B。近战接触姿态与实际挥动方向一致；远程平伸弓手、拉弦手贴面，画面中的箭尾扣在弓弦上。放箭时即命中，箭矢沿射击方向偏入命中格并斜插入地，尖端被部分遮住。命中帧同步播放 Lydmakeren 短脱手声，跳过目标原击中声。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

[平射姿态](../../../media/art/grizzik-ogre-nocked-shot-20261123/ogre-archer.png)

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `OgreArcher`，技能 `grizzik-summon-ogrearcher`，召唤定义 `OgreArcher`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_OgreArcher`；模型 `Goblin_GrizzikFusion_OgreArcher`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
