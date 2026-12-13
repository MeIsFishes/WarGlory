# 食人魔长棒手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_OgreLongClub`；所属哥布林军阀召唤部队，由格里兹克同槽的矛+猪+魔组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。大型主体需要完整多格空间。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

食人魔系有锤打纹理的铁护胸，肩上一块厚切猪肉保留肉纤维与脂肪边。粗木棒包铁箍和铁钉。双手直刺用短风痕，下砸用沿棒头的白色长弧。肩肉保持原色，围巾与腰布随队伍换色。[红蓝双向动作](../../../media/art/unit-redraw-20261213/ogre-long-club.png) · [逐帧制作记录](../../../../ArtSources/Animations/FrameBakeSources/UnitFrameRedraw20261213/generation-index.json)

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

只有近战攻击；不因爆破装药的外观增加远程攻击。基础模板与组件固定增量累加后，再结算食人魔倍率，不从武装名称额外追加效果。

## 5. 天生技能

- 食人魔体魄 `grizzik-ogre-vitality`：按比例提高生命上限。
- 食人魔蛮力 `grizzik-ogre-melee`：按比例提高近战伤害。
- 防守不周 `goblin-poor-defense`：自身反击时伤害降低。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_OgreLongClub_Fatigue`；组 `Goblin_GrizzikFusion_OgreLongClub_Fatigue`。
- `Goblin_GrizzikFusion_OgreLongClub_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_OgreLongClub_HitReaction`。
- `Goblin_GrizzikFusion_OgreLongClub_HitReaction_Light`；组 `Goblin_GrizzikFusion_OgreLongClub_HitReaction`。
- `Goblin_GrizzikFusion_OgreLongClub_Idle`；组 `Goblin_GrizzikFusion_OgreLongClub_Idle`。
- `Goblin_GrizzikFusion_OgreLongClub_Movement`；组 `Goblin_GrizzikFusion_OgreLongClub_Movement`。
- `Goblin_GrizzikFusion_OgreLongClub_PrimaryAttack`；组 `Goblin_GrizzikFusion_OgreLongClub_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、两种近战候选与轻重受击，死亡复用重受击。

## 8. 动画剧本

移动时，蹄声随坐骑的落脚节奏交替响起。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。直刺时前手握柄中段，后手握柄后段，棒头沿棒轴平直前送，短白风贴着棒头水平后掠。下砸时双手持棒屈膝前压，白色弧风沿棒头轨迹收向低位。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次食人魔叫声，资源键为`Crown_Death_Ogre`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `OgreLongClub`，技能 `grizzik-summon-ogrelongclub`，召唤定义 `OgreLongClub`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_OgreLongClub`；模型 `Goblin_GrizzikFusion_OgreLongClub`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
