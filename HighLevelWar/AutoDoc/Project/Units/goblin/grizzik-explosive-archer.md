# 爆破弓手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_ExplosiveArcher`；所属哥布林军阀召唤部队，由格里兹克同槽的弓+爆组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

箭头后方具有明显、完整可辨的火药装置：小型装药筒的筒身、端盖、固定箍与短引信清楚可见，不能只画引信或普通箭头套环；引信端有醒目的暖色火星，尾羽略带焦痕。射手用包缠护手拉弓，爆破特征全部集中在箭上，不另挂炸弹；保持普通弓箭比例，不画成发射长矛或巨型火箭。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

地图模型的 14 张正式动作帧采用独立透明原图。两根红纸炸药棒系在腰带上。近战直刺的短白痕紧贴箭尖，抬弓发射时火星局限在箭尖，举手出场帧保留空手姿势。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-explosive-archer.png)和[逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_ExplosiveArcher/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- **爆破（远程）**（`grizzik-ranged-splash`）。远程命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_ExplosiveArcher_Fatigue`；组 `Goblin_GrizzikFusion_ExplosiveArcher_Fatigue`。
- `Goblin_GrizzikFusion_ExplosiveArcher_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_ExplosiveArcher_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveArcher_HitReaction_Light`；组 `Goblin_GrizzikFusion_ExplosiveArcher_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveArcher_Idle`；组 `Goblin_GrizzikFusion_ExplosiveArcher_Idle`。
- `Goblin_GrizzikFusion_ExplosiveArcher_MeleeAttack`；组 `Goblin_GrizzikFusion_ExplosiveArcher_MeleeAttack`。
- `Goblin_GrizzikFusion_ExplosiveArcher_Movement`；组 `Goblin_GrizzikFusion_ExplosiveArcher_Movement`。
- `Goblin_GrizzikFusion_ExplosiveArcher_PrimaryAttack`；组 `Goblin_GrizzikFusion_ExplosiveArcher_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程抬弓向斜上方出箭，箭沿抛物线飞行，伤害表现等待箭抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `ExplosiveArcher`，技能 `grizzik-summon-explosivearcher`，召唤定义 `ExplosiveArcher`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_ExplosiveArcher`；模型 `Goblin_GrizzikFusion_ExplosiveArcher`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
