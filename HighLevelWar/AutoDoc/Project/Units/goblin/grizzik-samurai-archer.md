# 旗本武士

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_SamuraiArcher`；所属哥布林军阀召唤部队，由格里兹克同槽的战+矛+弓组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

旗本武士裸头，穿铆钉层甲和蓝色围巾。背后双旗略向两侧分岔，前旗遮住部分后旗，旗面绘白色野猪徽记。常态双手持长太刀，刀尖斜上。背弓贴近身体，弓弦中段藏在背具后，独立箭袋露在肩后。近战分别上挑和下劈，灰白剑风沿挥动方向收在刀尖。射箭时太刀插在画面左侧，直柄与弧刃连续衔接，刀尖落在脚底基线上。

单位与召唤技能共用像素头像，地图和详情使用完整模型预览。

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- 散兵 `grizzik-skirmisher`：实例一生首次近战、首次远程分别具有优势，两个机会独立。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_SamuraiArcher_Fatigue`；组 `Goblin_GrizzikFusion_SamuraiArcher_Fatigue`。
- `Goblin_GrizzikFusion_SamuraiArcher_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_SamuraiArcher_HitReaction`。
- `Goblin_GrizzikFusion_SamuraiArcher_HitReaction_Light`；组 `Goblin_GrizzikFusion_SamuraiArcher_HitReaction`。
- `Goblin_GrizzikFusion_SamuraiArcher_Idle`；组 `Goblin_GrizzikFusion_SamuraiArcher_Idle`。
- `Goblin_GrizzikFusion_SamuraiArcher_MeleeAttack`；组 `Goblin_GrizzikFusion_SamuraiArcher_MeleeAttack`。
- `Goblin_GrizzikFusion_SamuraiArcher_Movement`；组 `Goblin_GrizzikFusion_SamuraiArcher_Movement`。
- `Goblin_GrizzikFusion_SamuraiArcher_PrimaryAttack`；组 `Goblin_GrizzikFusion_SamuraiArcher_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程抬弓向斜上方出箭，箭沿抛物线飞行，伤害表现等待箭抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `SamuraiArcher`，技能 `grizzik-summon-samuraiarcher`，召唤定义 `SamuraiArcher`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_SamuraiArcher`；模型 `Goblin_GrizzikFusion_SamuraiArcher`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
