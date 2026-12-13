# 安塞医馆布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

安塞列岛 `bonus-east-north`、`bonus-east-south` · 空间 `anse-hospital-4` · 玩法 `anse-hospital` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_hospital.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Neutral_03.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Empire_Frame_01.png)

## 前院接路

两处朝向一致，占地为实心 2×2，左上格为锚点。占领后的整图边长约 2.06～2.54 格，包含透明边和屋顶。各级以围栏和墙脚对齐地块，绘制尺寸和偏移见布局 JSON 的 `Models`。中立破败图单独配置。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 医屋 | 主屋屋面 | 晾架或侧翼 |
| 中 | 门阶 | 诊疗区 | 药架 |
| 下（南） | 前栏 | ↓ 门前通道 | 药圃或院栏 |

`gate → inner-gate → yard → clinic`。路宽 0.14～0.18 格。从前栏缺口向左后方诊室转入，避开花盆和右侧药圃。北境末级接门阶右角，沙漠游牧民末级从两盆植物之间接入。

[路点与占地对照](../../media/art/settlement-construction/anse-bonus-footprints.png)中，外接点固定。中立图使用布局级节点，各阵营和等级单独配置三个内节点。

## 建筑与建设区

| 对象 | 位置、朝向与落点 | 帝国图可见部分约占画布宽×高 |
| --- | --- | --- |
| 医屋 | 左后方的门面朝右下，门阶接院路，绿十字朝向前院。高层沿原诊室上方加建 | 基础约 55%×45% |
| 药圃与诊疗翼 | 药圃贴右前栏。沿主屋右侧设诊疗间，檐柱落在桌前、药圃后方 | 基础药圃约 30%×20% |

| 外观顺序 | 已占领状态 | 主体与作业区 |
| --- | --- | --- |
| 第 1 级 · 基础 | `empty` | 单层小诊屋挂小绿十字，旁边摆药草或晾药架。 |
| 第 2 级 · 建设 I | `anse-hospital-1` | 主屋抬高，右侧展开有顶的诊疗间，桌上摆药瓶和药草。 |
| 第 3 级 · 建设 II | `anse-hospital-2` | 双层主楼上部亮出大绿十字，右侧长廊里能看到诊床和药台。 |

## 阵营与等级对照

共和国有连续拱廊，哥布林用金色茅顶，北境的诊疗长廊覆雪。沙漠游牧民以夯土平顶和木遮檐分出上下层。狼人日间与月圆共用各级绘制尺寸与偏移，分别标注院路。下表为透明运行图，按原图画布展示。

| 阵营 | 基础 | 建设 I | 建设 II |
| --- | --- | --- | --- |
| 帝国 | ![帝国医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Empire_Frame_01.png) | ![帝国医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Empire_Frame_05.png) | ![帝国医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Empire_Frame_09.png) |
| 共和国 | ![共和国医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Republic_Frame_01.png) | ![共和国医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Republic_Frame_05.png) | ![共和国医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Republic_Frame_09.png) |
| 哥布林 | ![哥布林医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Goblin_Frame_01.png) | ![哥布林医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Goblin_Frame_05.png) | ![哥布林医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Goblin_Frame_09.png) |
| 北境之民 | ![北境之民医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Northern_Frame_01.png) | ![北境之民医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Northern_Frame_05.png) | ![北境之民医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Hospital_Northern_Frame_09.png) |
| 沙漠游牧民 | ![沙漠游牧民医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Hospital_DesertNomads_Empty.png) | ![沙漠游牧民医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Hospital_DesertNomads_Stage1.png) | ![沙漠游牧民医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Hospital_DesertNomads_Stage2.png) |
| 狼人 | ![狼人医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Infirmary_0.png) | ![狼人医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Infirmary_1.png) | ![狼人医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Infirmary_2.png) |
| 狼人月圆 | ![狼人月圆医馆1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Infirmary_0_FullMoon.png) | ![狼人月圆医馆2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Infirmary_1_FullMoon.png) | ![狼人月圆医馆3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Infirmary_2_FullMoon.png) |
