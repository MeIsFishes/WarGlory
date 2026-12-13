# 爆裂拳手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_BlastFist`；所属哥布林军阀召唤部队，由格里兹克同槽的战+爆+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

黑铁短炮筒套在食人魔前手的手腕上，肘到腕的绿皮小臂完整露出，手指藏在筒内。炮筒前端为单个宽圆炮口，另一只手裸露。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

短炮筒用磨损的黑铁和钝钢箍分色，两张攻击分别表现从单孔直向喷出与向地面喷出再散开的橙焰。

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_BlastFist_Fatigue`；组 `Goblin_GrizzikFusion_BlastFist_Fatigue`。
- `Goblin_GrizzikFusion_BlastFist_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_BlastFist_HitReaction`。
- `Goblin_GrizzikFusion_BlastFist_HitReaction_Light`；组 `Goblin_GrizzikFusion_BlastFist_HitReaction`。
- `Goblin_GrizzikFusion_BlastFist_Idle`；组 `Goblin_GrizzikFusion_BlastFist_Idle`。
- `Goblin_GrizzikFusion_BlastFist_Movement`；组 `Goblin_GrizzikFusion_BlastFist_Movement`。
- `Goblin_GrizzikFusion_BlastFist_PrimaryAttack`；组 `Goblin_GrizzikFusion_BlastFist_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、两张近战候选与轻重受击，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。两个近战候选为水平前喷和屈身朝地喷射。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `BlastFist`，技能 `grizzik-summon-blastfist`，召唤定义 `BlastFist`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_BlastFist`；模型 `Goblin_GrizzikFusion_BlastFist`。动画资源位于 Assets/Resources/Crown/Data/Animations/。

[当前全动作与红青双色对照](../../../media/art/unit-redraw-20261211/goblin-fusion-blast-fist.png)由团结编辑模式下的正式动画控制器逐帧采样。每张正式画稿的生成记录见[逐帧原画和提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_BlastFist/generation-index.json)。
