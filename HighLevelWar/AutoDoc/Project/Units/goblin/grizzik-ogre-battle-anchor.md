# 食人魔战锚手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_OgreBattleAnchor`；所属哥布林军阀召唤部队，由格里兹克同槽的战+弓+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

食人魔穿粗铆铁甲与皮布衣，挥舞沉重战锚近战。远程攻击时锚头斜插在命中格，锁链连接持链手和锚尾环。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

地图模型的 14 张正式动作帧采用独立透明原图。两张近战的风痕随巨锚前扫、下砸。弯垂锁链保持在握链手与锚柄之间，投掷动作使用原空手离手姿势。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-ogre-battle-anchor.png)和[逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_OgreBattleAnchor/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置。远程出手即命中，由命中动画摆放战锚并播放「重铁砸泥地」，替代这次攻击的普通受击声。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 食人魔远攻 `grizzik-ogre-ranged`：按比例提高远程伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。
- 散兵 `grizzik-skirmisher`：实例一生首次近战、首次远程分别具有优势，两个机会独立。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_OgreBattleAnchor_Fatigue`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_Fatigue`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_HitReaction_Heavy`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_HitReaction_Light`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_HitReaction_Light`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_Idle`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_Idle`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_MeleeAttack`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_MeleeAttack`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_Movement`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_Movement`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_PrimaryAttack`；组 `Goblin_GrizzikFusion_OgreBattleAnchor_PrimaryAttack`。
- `Goblin_GrizzikFusion_OgreBattleAnchor_GroundImpact`；远程命中时摆放战锚与锁链，首帧播放 `Crown_Sfx_AnchorImpact`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。静止时正手持锚，锚头向上略向前。近战以横扫和下砸表现。远程出手时迈出前腿承重，肩胯向前，投掷手压低收势，另一手只握一枚圆铁环。锚在出手时斜插入命中格，动态链节从手中铁环直连锚环。动作结束时地上的锚和锁链一同收起。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `OgreBattleAnchor`，技能 `grizzik-summon-ogrebattleanchor`，召唤定义 `OgreBattleAnchor`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_OgreBattleAnchor`；模型 `Goblin_GrizzikFusion_OgreBattleAnchor`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
