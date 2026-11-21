# 食人魔战锚手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_OgreBattleAnchor`；所属哥布林军阀召唤部队，由格里兹克同槽的战+弓+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

食人魔穿粗铆铁甲与皮布衣，挥舞一根沉重战锚近战；远程攻击把战锚抛向目标，手上握着与战锚连接的锁链，锁链随锚飞出连续展开，始终能追踪握点到锚的连接。战锚与链是一套武装，不再持硬弓或腰佩短刀。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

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

包含双普通待机、双疲劳待机、真实换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

普通/疲劳待机分别按既有双姿态循环；移动按原双步时钟与布局播放。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `OgreBattleAnchor`，技能 `grizzik-summon-ogrebattleanchor`，召唤定义 `OgreBattleAnchor`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_OgreBattleAnchor`；模型 `Goblin_GrizzikFusion_OgreBattleAnchor`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
