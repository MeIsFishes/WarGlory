# 好战分子

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_Outlaw`；所属哥布林军阀召唤部队，由格里兹克同槽的矛+弓+爆组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

戴破旧低冠宽檐帽和蓝面巾，穿敞襟皮衣，束粗绳腰带。常态双手持梨花枪，枪头有叶形钢尖和短药筒。反曲木弓与箭袋在肩背，人物遮住背弓的中段。射击时双手抬弓，梨花枪斜背，枪尖从帽侧上方露出。

单位头像和召唤图标以常态持枪、背弓的造型绘制。地图和详情使用正常待机预览。

地图模型的 14 张正式动作帧采用独立透明原图。斗笠、面巾、梨花枪与背弓随姿态保持。枪尖上挑使用原短弧，抬弓时小火芯贴在箭头上。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-outlaw.png)和[逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_Outlaw/generation-index.json)。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战用梨花枪水平前刺或斜上刺。远程抬弓抛射带短引线的细杆爆破箭，伤害表现随弹体抵达。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- **爆破（远程）**（`grizzik-ranged-splash`）。远程命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- 散兵 `grizzik-skirmisher`：实例一生首次近战、首次远程分别具有优势，两个机会独立。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_Outlaw_PrimaryAttack`；组 `Goblin_GrizzikFusion_Outlaw_PrimaryAttack`。
- `Goblin_GrizzikFusion_Outlaw_Fatigue`；组 `Goblin_GrizzikFusion_Outlaw_Fatigue`。
- `Goblin_GrizzikFusion_Outlaw_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_Outlaw_HitReaction`。
- `Goblin_GrizzikFusion_Outlaw_HitReaction_Light`；组 `Goblin_GrizzikFusion_Outlaw_HitReaction`。
- `Goblin_GrizzikFusion_Outlaw_Idle`；组 `Goblin_GrizzikFusion_Outlaw_Idle`。
- `Goblin_GrizzikFusion_Outlaw_MeleeAttack`；组 `Goblin_GrizzikFusion_Outlaw_MeleeAttack`。
- `Goblin_GrizzikFusion_Outlaw_Movement`；组 `Goblin_GrizzikFusion_Outlaw_Movement`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战两种枪刺姿态共用背弓。远程换成背枪并抬弓，爆破箭沿抛物线飞行，抵达后表现伤害。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `Outlaw`，技能 `grizzik-summon-outlaw`，召唤定义 `Outlaw`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_Outlaw_Transparent`；模型 `Goblin_GrizzikFusion_Outlaw`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
