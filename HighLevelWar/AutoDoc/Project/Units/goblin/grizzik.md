# 格里兹克·铁冠王

## 1. 基本信息与一句话描述

英雄ID：`GRIZZIK`；单位ID：`Goblin_Grizzik`；哥布林军阀，通过不同升级组合指挥两槽召唤部队。

## 2. 英雄定位

召唤与部队组合型英雄，依靠升级选择形成不同近远程、机动和大型部队；自身普通攻击用于近身自卫。SP限制连续召唤，宽占地组合需要提前寻找空地。

## 3. 外观与武装

### 每一级外形

- 1级：模型 `Goblin_Grizzik_L1`，普通预览 `Grizzik_L1_Idle_A_Preview`；铁冠与补丁布衣。
- 2级：模型 `Goblin_Grizzik_L2`，普通预览 `Grizzik_L2_Idle_A_Preview`；铁冠、皮甲与铁护肩。
- 3级：模型 `Goblin_Grizzik_L3`，普通预览 `Grizzik_L3_Idle_A_Preview`；铁冠、胸甲、护肩及胫甲。
- 4级：模型 `Goblin_Grizzik_L4`，普通预览 `Grizzik_L4_Idle_A_Preview`；铁冠、完整战袍和加强甲胄。
- 5级：模型 `Goblin_Grizzik_L5`，普通预览 `Grizzik_L5_Idle_A_Preview`；金冠、毛领披风及完整甲胄。

单位简版头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_Grizzik_Transparent`，以当前5级正常待机帧为参考，采用透明背景、三头身、无五官像素全身像。招募身份头像由英雄表 `PortraitKey` 配置：`Crown_Grizzik_Portrait`，透明手绘胸像以绿皮、长耳、铁冠和红围巾为识别特征。

## 4. 攻击与特殊行为

普通近战使用空手拳击或低踢候选。召唤技能按该槽当前组合生成单位；范围和效果分别复核完整占地，失败不扣费、不进入冷却。召唤部队入场时拥有完整移动力，可立即移动和攻击。存续时间含召唤当回合，共 3 个己方回合。已有召唤单位保留生成时组合。

召唤战士的两种斩击保留宽幅收尖剑风。长矛手前刺沿枪尖轴线呈楔形，上挑呈单道宽弧。野猪使用冲撞与低身扑咬姿态。[战士](../../../media/art/unit-redraw-20261211/goblin-grizzik-summon-warrior.png) · [长矛手](../../../media/art/unit-redraw-20261211/goblin-grizzik-summon-spearman.png) · [野猪](../../../media/art/unit-redraw-20261211/goblin-grizzik-summon-boar.png)

## 5. 天生技能

- 技巧娴熟 `morgan-proficiency` 提高初始 SP 上限，一级默认以 50 SP 出场。每次升级提高生命、攻击、护盾、SP 上限和 SP 恢复量。成长百分比在共用乘区相加。
- 英雄坚韧 `hero-tenacity`：本人回合开始恢复生命，达到技能等级门槛后提高恢复量。


无可施放召唤；空槽须先选择升级。

## 6. 可获得技能

召唤物基础生命 16，近战伤害 5～7，已有远程攻击的伤害从 5～8 起算。战士提供 3 点护甲，长矛手提供 1 点护甲，同槽时合计 4 点。食人魔的生命、近战、远程倍率分别为 2.5、3、2，在基础值和组件加成相加后结算。十四项召唤升级分别属于两个技能槽。每次召唤消耗一次主要行动，两个槽共用 SP，各自冷却 3 回合。每个配方基础消耗 20 SP，野猪、爆破手各加 5 SP，食人魔加 30 SP，其余组件不加价。首项解锁该槽召唤，继续选择则替换为融合召唤，保留该槽已有冷却。对应技能清单与组合身份见 [融合单位配置表](../../../../Assets/Resources/Crown/Data/CrownSummonRecipeCsvData.csv)。

## 7. 动画清单

各级模型具有 Idle、Fatigue、Movement、PrimaryAttack、Summon、HitReaction_Light、HitReaction_Heavy 正式动画；五级动作组分别使用对应等级前缀，死亡复用重受击。

一级轻受击的反光收在铁冠轮廓内。各级拳击、低踢及摊掌召唤可对照正式控制器的双向染色采样。[一级动作](../../../media/art/unit-redraw-20261211/goblin-grizzik-l1.png) · [二级动作](../../../media/art/unit-redraw-20261211/goblin-grizzik-l2.png) · [三级动作](../../../media/art/unit-redraw-20261211/goblin-grizzik-l3.png) · [四级动作](../../../media/art/unit-redraw-20261211/goblin-grizzik-l4.png) · [五级动作](../../../media/art/unit-redraw-20261211/goblin-grizzik-l5.png)

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

待机与移动保持背手，普通攻击按拳或低踢候选播放；召唤放开一臂摊掌，沿正式技能动画事件输出外扩虚影。受击、移动和消失使用原表现生命周期，不在技能Task内等待动画。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

七类召唤升级统一使用被动浅蓝底的手绘组件意象；格里兹克的实际召唤主动技能使用对应融合单位的像素头像主体加深蓝底。普通召唤与融合召唤均取对应单位头像，保留像素画风；召唤槽替换或组合后沿技能绑定显示对应单位，不改单位自身透明头像。升级项仍使用手绘插画，不套用召唤主动技能的像素头像。


CrownHeroCsvData、CrownHeroUpgradeCsvData、CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData、CrownSummonCsvData、CrownSummonRecipeCsvData；中英文Loc表。正式资源均由Resources索引加载。

## 10. 升级项

按 Row 配置分两行，同行按英雄UpgradeIds注册顺序。每组具有容量限制，同类跨组互斥；界面图标悬浮预览将锁定的项，购买后显示与科技一致的灰遮罩及锁。

- `GRIZZIK-S1-WARRIOR`：战士；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S1-SPEARMAN`：长矛手；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S1-ARCHER`：弓箭手；花费升级点，解锁并增强远攻，对飞行目标造成额外伤害，锁定另一组同类；无额外前置。
- `GRIZZIK-S1-BOMBER`：爆破手；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S1-BOAR`：野猪；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S1-OGRE`：食人魔；花费升级点，按比例提高生命、近战与已有远程伤害，锁定另一组同类；无额外前置。
- `GRIZZIK-S2-WARRIOR`：战士；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S2-SPEARMAN`：长矛手；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S2-ARCHER`：弓箭手；花费升级点，解锁并增强远攻，对飞行目标造成额外伤害，锁定另一组同类；无额外前置。
- `GRIZZIK-S2-BOMBER`：爆破手；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S2-BOAR`：野猪；花费升级点，同组叠加对应类型增量，锁定另一组同类；无额外前置。
- `GRIZZIK-S2-OGRE`：食人魔；花费升级点，按比例提高生命、近战与已有远程伤害，锁定另一组同类；无额外前置。

- `GRIZZIK-S1-WANDERER` 与 `GRIZZIK-S2-WANDERER` 对应召唤槽Ⅰ与Ⅱ的游荡者。两项互斥。同槽融合时，游荡者增加单位生命、近战与已有远程攻击的伤害，提高该槽施法距离，不增加 SP 消耗。
