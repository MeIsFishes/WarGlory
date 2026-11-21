# 武士弓手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_SamuraiArcher`；所属哥布林军阀召唤部队，由格里兹克同槽的战+矛+弓组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

延续现有哥布林武士的衣甲与腰甲，常态双手持野太刀，刀尖明确朝斜上方；可调整画布宽高容纳完整长刀，不缩小人物主体或压短刀刃。弓斜背在身后，背负角度参考当前北境之民猎人的背弓，以清楚的背带固定，并保留独立普通箭袋，不采用近乎竖直的背弓。野太刀直接参考当前已有哥布林武士的长刃长度、自然弯度与已缩短的双手刀柄比例，保持刀柄、护手和刀根轴线连续，不再追加缩放；武器允许合理超框。近战使用手持野太刀；远程以普通箭向斜上方开弓抛射，箭杆、弓身、弓弦、双臂及视线共同体现抬弓射角，不采用水平平射姿态。射箭时把野太刀刀尖朝下插在身侧地上，取消背刀与刀鞘。插地点与人物脚底处于同一地面，完整长刀可高出头顶，不缩短武器迁就画布；刀、弓弦、手臂及箭袋不互相穿插。射弓帧以当前静止A帧为颜色与绘画质感基准，保持同一橄榄绿肤色、低饱和蓝/皮布色、粗铁明暗块与描边，逐张复核，不沿用偏色或质感跑偏稿。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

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

包含双普通待机、双疲劳待机、真实换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

## 8. 动画剧本

普通/疲劳待机分别按既有双姿态循环；移动按原双步时钟与布局播放。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `SamuraiArcher`，技能 `grizzik-summon-samuraiarcher`，召唤定义 `SamuraiArcher`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_SamuraiArcher`；模型 `Goblin_GrizzikFusion_SamuraiArcher`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
