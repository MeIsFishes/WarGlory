# 爆炸锤兵

## 1. 基本信息与一句话描述

ID：`Goblin_GrizzikFusion_BurstBlade`；所属哥布林军阀召唤部队，由格里兹克同槽的战+爆组合生成。不能直接征募，不占补给，到期撤离。

## 2. 单位定位

用于近身接战。召唤后由所属玩家指挥，已生成实例不会随英雄后续升级改变组合。

## 3. 外观与武装

戴铜护目镜，穿铆钉分片胸肩甲，蓝围巾和腰布随队色改变。武器是长木柄爆炸锤，封闭圆鼓形钢锤头有加深的侧壁和七孔打击面。

单位头像与召唤图标使用持锤像素全身像。地图和详情使用正常待机预览。

上挥保留锤头下方的短浅弧，下砸用沿外侧下落的细长弧收至锤头。两张画稿保留原有的窄橙色火苗。

## 4. 攻击与特殊行为

近战可用上挥或下砸的锤击姿态，近战命中触发融合溅射。

## 5. 天生技能

- **爆破（近战）**（`grizzik-chain-blast`）。近战命中后起爆，十字邻格的其他友军和敌军均会受到爆破伤害。

## 6. 可获得技能

无。组合在生成时确定，英雄后续选择不追溯修改已有召唤单位。

## 7. 动画清单

- `Goblin_GrizzikFusion_BurstBlade_Fatigue`；组 `Goblin_GrizzikFusion_BurstBlade_Fatigue`。
- `Goblin_GrizzikFusion_BurstBlade_HitReaction_Heavy`；组 `Goblin_GrizzikFusion_BurstBlade_HitReaction`。
- `Goblin_GrizzikFusion_BurstBlade_HitReaction_Light`；组 `Goblin_GrizzikFusion_BurstBlade_HitReaction`。
- `Goblin_GrizzikFusion_BurstBlade_Idle`；组 `Goblin_GrizzikFusion_BurstBlade_Idle`。
- `Goblin_GrizzikFusion_BurstBlade_Movement`；组 `Goblin_GrizzikFusion_BurstBlade_Movement`。
- `Goblin_GrizzikFusion_BurstBlade_PrimaryAttack`；组 `Goblin_GrizzikFusion_BurstBlade_PrimaryAttack`。

包含双普通待机、双疲劳待机、四帧换步移动、上挥与下砸两个近战候选及轻重受击。死亡复用重受击。

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

普通/疲劳待机分别按既有双姿态循环；移动依次播放接触 A、过步 A、接触 B、过步 B，连续跨格时保持循环相位。上挥时，短焰从锤面孔口沿锤头轴线水平喷向前方，短风痕表现由低向高的挥动。下砸时锤面斜向地面，锤头后盖向后上方喷出短焰。受击、致死渐隐和撤离沿原战斗表现记录。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位/攻击/模型见对应 Crown CSV；组合为 CrownSummonRecipeCsvData 的 `BurstBlade`，技能 `grizzik-summon-burstblade`，召唤定义 `BurstBlade`。头像键 `Crown_Avatar_Goblin_GrizzikFusion_BurstBlade_Transparent`；模型 `Goblin_GrizzikFusion_BurstBlade`。动画资源位于 Assets/Resources/Crown/Data/Animations/。

[当前全动作与红青双色对照](../../../media/art/unit-redraw-20261211/goblin-fusion-burst-blade.png)由团结编辑模式下的正式动画控制器逐帧采样。每张正式画稿的生成记录见[逐帧原画和提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GrizzikFusion_BurstBlade/generation-index.json)。
