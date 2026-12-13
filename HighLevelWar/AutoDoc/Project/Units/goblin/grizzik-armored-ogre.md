# 屠夫

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_ArmoredOgre`；所属哥布林军阀召唤部队，由格里兹克同槽的战+猪+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

食人魔穿屠夫的粗布衬衣、工作围裙与工作腰带，不披甲；身侧以宽肩带、双挂带/环悬挂一大片完整未食用的肉，神情平常。近手使用明显加长加宽、厚重矩形刀身的屠宰大菜刀，短木柄、正确握点和刃向保持；后腿蹬地、转腰压肩向前下方重劈，与宽步屈膝、转腰前送的正手横剁相区别，刀身从拇指/食指侧伸出、柄尾从小指侧露出，白风沿各自挥动路径收当前刀刃。

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

围裙和衬衣用大块布褶，挂肉用少量粗白纹，菜刀以宽灰色面表现哑光钢铁。 [红蓝双向动作](../../../media/art/unit-redraw-20261213/armored-ogre.png)

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_ArmoredOgre_Fatigue`；组 `Goblin_GrizzikFusion_ArmoredOgre_Fatigue`。
- `Goblin_GrizzikFusion_ArmoredOgre_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_ArmoredOgre_HitReaction`。
- `Goblin_GrizzikFusion_ArmoredOgre_HitReaction_Light`；组 `Goblin_GrizzikFusion_ArmoredOgre_HitReaction`。
- `Goblin_GrizzikFusion_ArmoredOgre_Idle`；组 `Goblin_GrizzikFusion_ArmoredOgre_Idle`。
- `Goblin_GrizzikFusion_ArmoredOgre_Movement`；组 `Goblin_GrizzikFusion_ArmoredOgre_Movement`。
- `Goblin_GrizzikFusion_ArmoredOgre_PrimaryAttack`；组 `Goblin_GrizzikFusion_ArmoredOgre_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

- `Goblin_GrizzikFusion_ArmoredOgre_Spawn`，独立的召唤出场举拳姿态。

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致；远程伤害表现等待正式弹体抵达。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `ArmoredOgre`，技能 `grizzik-summon-armoredogre`，召唤定义 `ArmoredOgre`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_ArmoredOgre`；模型 `Goblin_GrizzikFusion_ArmoredOgre`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
