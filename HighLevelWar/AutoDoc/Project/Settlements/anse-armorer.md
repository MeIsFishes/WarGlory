# 安塞铸甲匠布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

安塞列岛 `bonus-south-west`、`bonus-south-east` · 空间 `anse-armorer-4` · 玩法 `anse-armorer` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_armorer.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Neutral_04.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Empire_Frame_01.png)

## 前院接路

两处朝向一致，占地为实心 2×2，左上格为锚点。占领后的整图边长约 2.01～2.34 格，包含透明边和屋顶。各级以围栏和墙脚对齐地块，绘制尺寸和偏移见布局 JSON 的 `Models`。中立破败图单独配置。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 挂架 | 后墙 | 工坊 |
| 中 | 盾架与轮组 | 作业面 | 工坊门 |
| 下（南） | 铆工桌 | ↓ 内门 | 侧栏 |

`gate → inner-gate → yard → workshop`。路宽 0.14～0.20 格。由前侧缺口进院，绕过铆工桌和凳脚，止于工坊门廊或工作案前。狼人建设 I 从旗柱左侧经过，沙漠游牧民末级在矮墙前向左转。

[路点与占地对照](../../media/art/settlement-construction/anse-bonus-footprints.png)中，外接点固定。中立图使用布局级节点，各阵营和等级单独配置三个内节点。

## 建筑与建设区

| 对象 | 位置、朝向与落点 | 帝国图可见部分约占画布宽×高 |
| --- | --- | --- |
| 工坊 | 右后侧棚口朝左下，门柱落在院心右缘。扩建后高厅正面朝前院，盾徽挂在入口上方 | 基础约 50%×50% |
| 挂架与铆工桌 | 左侧挂架面朝院心，桌脚在左前栏内。末级轮组位于高厅左侧 | 基础架约 30%×25%，桌约 25%×20% |

| 外观顺序 | 已占领状态 | 主体与作业区 |
| --- | --- | --- |
| 第 1 级 · 基础 | `empty` | 矮棚一侧敞开，空挂钩和独立木桌围出作业区。 |
| 第 2 级 · 建设 I | `anse-armorer-1` | 工坊加高并向前伸檐，挂架上摆圆盾，桌旁添置工具。 |
| 第 3 级 · 建设 II | `anse-armorer-2` | 高厅正面挂大盾徽，左侧有机械轮和盾架。陈列只用器物，不挂人体模型。 |

## 阵营与等级对照

帝国和北境使用高山墙，沙漠游牧民用分层夯土墙和木遮檐。狼人大厅正中是狼首盾徽，月圆时蓝瓦和暖窗分色。狼人日间与月圆共用各级绘制尺寸与偏移，分别标注院路。下表为透明运行图，按原图画布展示。

| 阵营 | 基础 | 建设 I | 建设 II |
| --- | --- | --- | --- |
| 帝国 | ![帝国铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Empire_Frame_01.png) | ![帝国铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Empire_Frame_05.png) | ![帝国铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Empire_Frame_09.png) |
| 共和国 | ![共和国铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Republic_Frame_01.png) | ![共和国铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Republic_Frame_05.png) | ![共和国铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Republic_Frame_09.png) |
| 哥布林 | ![哥布林铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Goblin_Frame_01.png) | ![哥布林铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Goblin_Frame_05.png) | ![哥布林铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Goblin_Frame_09.png) |
| 北境之民 | ![北境之民铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Northern_Frame_01.png) | ![北境之民铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Northern_Frame_05.png) | ![北境之民铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Armorer_Northern_Frame_09.png) |
| 沙漠游牧民 | ![沙漠游牧民铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Armorer_DesertNomads_Empty.png) | ![沙漠游牧民铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Armorer_DesertNomads_Stage1.png) | ![沙漠游牧民铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Armorer_DesertNomads_Stage2.png) |
| 狼人 | ![狼人铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Armorer_0.png) | ![狼人铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Armorer_1.png) | ![狼人铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Armorer_2.png) |
| 狼人月圆 | ![狼人月圆铸甲匠1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Armorer_0_FullMoon.png) | ![狼人月圆铸甲匠2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Armorer_1_FullMoon.png) | ![狼人月圆铸甲匠3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Armorer_2_FullMoon.png) |
