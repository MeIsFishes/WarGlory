# 哥布林爆破手

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_Bomber`；所属哥布林军阀召唤部队，由格里兹克同槽的爆组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

兼顾近身自卫和远程支援。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

召唤槽2 - 哥布林爆破手

普通像素头像由当前待机模型绘制，单位头像与对应召唤技能共用；地图和详情仍使用正常模型预览。

## 4. 攻击与特殊行为

近战与远程分开配置；近身使用近战武装，远程使用当前发射姿态及正式弹体。属性来自基础模板与组件增量之和，不从武装名称额外追加效果。

## 5. 天生技能

- **爆破（远程）**（`grizzik-ranged-splash`）。远程命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_Bomber_Fatigue`；组 `Goblin_GrizzikFusion_Bomber_Fatigue`。
- `Goblin_GrizzikFusion_Bomber_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_Bomber_HitReaction`。
- `Goblin_GrizzikFusion_Bomber_HitReaction_Light`；组 `Goblin_GrizzikFusion_Bomber_HitReaction`。
- `Goblin_GrizzikFusion_Bomber_Idle`；组 `Goblin_GrizzikFusion_Bomber_Idle`。
- `Goblin_GrizzikFusion_Bomber_MeleeAttack`；组 `Goblin_GrizzikFusion_Bomber_MeleeAttack`。
- `Goblin_GrizzikFusion_Bomber_Movement`；组 `Goblin_GrizzikFusion_Bomber_Movement`。
- `Goblin_GrizzikFusion_Bomber_PrimaryAttack`；组 `Goblin_GrizzikFusion_Bomber_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、近战候选与轻重受击；有远程攻击时使用独立发射姿态，死亡复用重受击。

前伸拳和低踢都保留另一手托举的圆形道具。远程释放帧用空手随动。 [正式控制器双向采样](../../../media/art/unit-redraw-20261211/goblin-grizzik-summon-bomber.png)

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

炸弹脱手时播放一声短促挥动。

普通和疲劳待机分别按双姿态循环。移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。近战接触姿态与实际挥动方向一致。远程投掷时前腿屈膝承重，空手向前挥出，独立炸弹从前手略上方离开并沿弧线飞向目标，伤害在弹体抵达时表现。受击、致死渐隐和撤离沿用共用战斗表现。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `Bomber`，技能 `grizzik-summon-bomber`，召唤定义 `Bomber`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_Bomber`；模型 `Goblin_GrizzikFusion_Bomber`。动画资源位于 Assets/Resources/Crown/Data/Animations/。
