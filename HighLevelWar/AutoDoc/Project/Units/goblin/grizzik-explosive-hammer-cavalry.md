# 爆炸锤骑兵

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_ExplosiveHammerCavalry`；所属哥布林军阀召唤部队，由格里兹克同槽的战+爆+猪组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

衣甲更完整的骑手骑野猪，双手持内部填装火药的爆炸锤。锤击面采用参考图所示蜂窝般排列的多个孔口，火药装在锤头内部，不是侧面敞开装药窗里露出成束炸药包；攻击敌人时，火焰从朝向敌人的锤面孔口喷出，喷射方向与锤面的打击/接触方向一致。常态不持续喷火。保留完整长直柄、双手自然前后握持和锤头固定结构，不持可投炸弹、不带鞍侧投弹袋，无远程攻击。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- 溅射 `mammoth-splash`：沿正式伤害流程对邻近敌人结算附带伤害。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Fatigue`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Fatigue`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction_Light`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_HitReaction`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Idle`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Idle`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Movement`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_Movement`。
- `Goblin_GrizzikFusion_ExplosiveHammerCavalry_PrimaryAttack`；组 `Goblin_GrizzikFusion_ExplosiveHammerCavalry_PrimaryAttack`。

包含双普通待机、双疲劳待机、真实换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

普通/疲劳待机分别按既有双姿态循环；移动按原双步时钟与布局播放。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `ExplosiveHammerCavalry`，技能 `grizzik-summon-explosivehammercavalry`，召唤定义 `ExplosiveHammerCavalry`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_ExplosiveHammerCavalry`；模型 `Goblin_GrizzikFusion_ExplosiveHammerCavalry`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
