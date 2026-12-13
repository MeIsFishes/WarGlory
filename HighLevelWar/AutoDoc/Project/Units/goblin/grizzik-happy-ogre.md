# 快乐的食人魔

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_HappyOgre`；所属哥布林军阀召唤部队，由格里兹克同槽的猪+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

神情平和自然，单手握一根仍带着完整大块肉的大肉棒；骨柄采用适合单手握持的自然短骨头，骨柄与肉块完全同轴、没有夹角，骨头沿肉块中心贯通，结合牢固，避免肉块歪折或像要掉落；另一只手随姿态自然配合。普通待机单手正握短骨柄，屈肘将肉棒自然握在胸前，手腕与前臂自然衔接，不反手、拧腕或刻意横持；疲劳、移动与受击结合承重及身体动作自然调整角度，不统一竖直向上。肉没有被吃掉，攻击时单手举起肉棒向目标砸击，风痕按已有单位的白蓝宽带风格表现。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

肉棒表现棕橙色外皮、暗红切面、浅色脂肪边和中央截骨。上挥与下砸沿各自浅色弧线收至肉棒。

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_HappyOgre_Fatigue`；组 `Goblin_GrizzikFusion_HappyOgre_Fatigue`。
- `Goblin_GrizzikFusion_HappyOgre_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_HappyOgre_HitReaction`。
- `Goblin_GrizzikFusion_HappyOgre_HitReaction_Light`；组 `Goblin_GrizzikFusion_HappyOgre_HitReaction`。
- `Goblin_GrizzikFusion_HappyOgre_Idle`；组 `Goblin_GrizzikFusion_HappyOgre_Idle`。
- `Goblin_GrizzikFusion_HappyOgre_Movement`；组 `Goblin_GrizzikFusion_HappyOgre_Movement`。
- `Goblin_GrizzikFusion_HappyOgre_PrimaryAttack`；组 `Goblin_GrizzikFusion_HappyOgre_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `HappyOgre`，技能 `grizzik-summon-happyogre`，召唤定义 `HappyOgre`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_HappyOgre`；模型 `Goblin_GrizzikFusion_HappyOgre`。动画资源位于 Assets/Resources/Crown/Data/Animations/。

[当前全动作与红青双色对照](../../../media/art/unit-redraw-20261211/goblin-fusion-happy-ogre.png)由团结编辑模式下的正式动画控制器逐帧采样。每张正式画稿的生成记录见[逐帧原画和提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_HappyOgre/generation-index.json)。
