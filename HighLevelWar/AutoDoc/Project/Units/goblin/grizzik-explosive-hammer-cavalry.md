# 爆炸锤骑兵

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_ExplosiveHammerCavalry`；所属哥布林军阀召唤部队，由格里兹克同槽的战+爆+猪组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

骑手穿三层肩甲与交叉系带胸甲，骑金棕野猪，双手持长直木柄。武器与爆炸锤兵共用加厚的圆鼓形锤头造型，打击面有七个孔，柄尾为金属尾帽。

单位头像和召唤图标以正常持锤姿态绘制。地图和详情使用正常待机预览。

地图模型的 13 张正式动作帧采用独立透明原图。圆鼓锤面保留原孔位。前击喷焰沿锤面轴线向前，斜砸喷焰随锤头向下。见[红青双向控制器采样](../../../media/art/unit-redraw-20261211/grizzik-explosive-hammer-cavalry.png)和[逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_ExplosiveHammerCavalry/generation-index.json)。

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Fatigue`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Fatigue`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction_Light`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Idle`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Idle`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Movement`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Movement`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_PrimaryAttack`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、横挥与下砸两个近战候选及轻重受击。死亡复用重受击。

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。横挥保持原有向前短喷焰的表现。下砸时锤面斜向地面，七个孔各自向下喷出一束短焰。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `ExplosiveHammerCavalry`，技能 `grizzik-summon-explosivehammercavalry`，召唤定义 `ExplosiveHammerCavalry`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_ExplosiveHammerCavalry_Transparent`；模型 `Goblin_GrizzikFusion_ExplosiveHammerCavalry`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
