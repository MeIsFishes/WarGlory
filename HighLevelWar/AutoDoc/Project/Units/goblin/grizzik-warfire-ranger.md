# 战火游侠

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_WarfireRanger`；所属哥布林军阀召唤部队，由格里兹克同槽的战+弓+爆组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

有袖补缀皮布猎装和局部粗铁护具带烟熏痕，一手持长单手直剑、一手持投石绳，腰带用挂环系着两枚圆炸弹，各有一簇橙黄引信火苗。近战使用长剑，远程转为三分之四侧背，一手举过头顶甩动投石绳，另一手在腰间握住剑柄，剑尖斜向前上。该角度下身体遮住腰挂炸弹、绑带与剑鞘，背甲直接压住裙摆。下劈用灰白剑风提示挥动。投石绳为两绳连一承弹皮兜的软绳武器，握点到皮兜连接连续，不画成Y形弹弓；投掷姿态的绳路、装弹/释放和手臂发力合理。长剑刀刃长度逐帧保持，剑刃、刀根与剑柄共一直线、护手垂直于剑轴；保留自然握点与手腕，完整武器可合理超框，不缩短剑或缩小人物迁就画布。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

远程背身姿态的皮甲背片、裤腿和短裙使用与其他动作一致的明暗分层。 [当前动作图](../../../media/art/grizzik-style-redraw-20261123/WarfireRanger.png)

## 4. 攻击与特殊行为

近战与远程命中飞行目标时均有额外伤害。

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- **爆破（远程）**（`grizzik-ranged-splash`）。远程命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。
- 散兵 `grizzik-skirmisher`：实例一生首次近战、首次远程分别具有优势，两个机会独立。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_WarfireRanger_Fatigue`；组 `Goblin_GrizzikFusion_WarfireRanger_Fatigue`。
- `Goblin_GrizzikFusion_WarfireRanger_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_WarfireRanger_HitReaction`。
- `Goblin_GrizzikFusion_WarfireRanger_HitReaction_Light`；组 `Goblin_GrizzikFusion_WarfireRanger_HitReaction`。
- `Goblin_GrizzikFusion_WarfireRanger_Idle`；组 `Goblin_GrizzikFusion_WarfireRanger_Idle`。
- `Goblin_GrizzikFusion_WarfireRanger_MeleeAttack`；组 `Goblin_GrizzikFusion_WarfireRanger_MeleeAttack`。
- `Goblin_GrizzikFusion_WarfireRanger_Movement`；组 `Goblin_GrizzikFusion_WarfireRanger_Movement`。
- `Goblin_GrizzikFusion_WarfireRanger_PrimaryAttack`；组 `Goblin_GrizzikFusion_WarfireRanger_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

炸弹从皮兜脱手时播放一声短促挥动。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程出手切入甩绳释放帧，活动绳端脱手，皮兜翻开，独立弹体从兜口出发，命中反馈随弹体抵达播放。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `WarfireRanger`，技能 `grizzik-summon-warfireranger`，召唤定义 `WarfireRanger`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_WarfireRanger`；模型 `Goblin_GrizzikFusion_WarfireRanger`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
