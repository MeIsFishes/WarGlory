# 林岭长形村庄布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

南北两种模板共用同一套村庄画面。**北向、南向指占地相对锚点的延伸方向**。两者的围栏缺口、门面和菜地在图中的位置相同。六阵营均有空置、粮仓和市场，狼人另有月圆图。

## 北向

林岭 `V3` · 空间 `village-rectangle-north-6` · 玩法 `forest-village-north` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_forest_village_north.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_Village.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_Village_Empire.png)

占地 3×2 共 6 格，锚点在**下排中央**，另一排在其上方。整图边长约 3.33 格，狼人约 2.98 格。示意按画面方位分区，表格不代表占地格。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 建设区 | 主屋西端 | 主屋与侧棚 |
| 中 | 院内支路 | 院心 | 井 |
| 下（南） | 附屋 | ↓ 围栏缺口 | 菜圃 |

道路以 `n2` 为分岔，向左接 `n4`、向下接 `n5`、向右经 `n6` 接 `n7`。主屋前和附屋前各留内侧支路。

## 南向

林岭 `V4` · 空间 `village-rectangle-south-6` · 玩法 `forest-village-south` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_forest_village_south.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_Village.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_Village_Empire.png)

占地仍为 3×2 共 6 格，锚点在**上排中央**，另一排在其下方。整图尺寸同北向。相对锚点，模型中心和整组道路节点向下移一格，图像没有翻转。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 建设区 | 主屋西端 | 主屋与侧棚 |
| 中 | 院内支路 | 院心 | 井 |
| 下（南） | 附屋 | ↓ 围栏缺口 | 菜圃 |

同样由 `n4`、`n5`、`n7` 外接。核对两处地图摆放时，比较院门的落点，不能直接套用另一处的锚点偏移。

## 两向共用的建筑与建设区

下图为帝国。宽×高是可见轮廓占整张方形画布的目测比例，含屋顶，仅用于构图。

| 空置 | 粮仓 | 市场 |
| --- | --- | --- |
| ![空置](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_Village_Empire.png) | ![粮仓](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_VillageGranary_Empire.png) | ![市场](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_VillageMarket_Empire.png) |

| 对象 | 位置、朝向与脚点 | 约宽×高 |
| --- | --- | --- |
| 主屋 | 右后方，长立面向下，门阶落在院心上沿，侧棚贴右墙 | 55%×45% |
| 附屋 | 左前方，长立面向下，右山墙靠院路，墙脚在左下围栏内 | 40%×25% |
| 井与菜圃 | 井在主屋前、井口朝上。菜圃沿右下围栏，井与附屋之间通往院门 | 井 15%×20%，菜圃 20%×25% |
| 粮仓或市场 | 左上角沿围栏内侧，开口朝右下院路，底边止于附屋屋脊上方 | 35%×20% |

左上储料处只容纳一条路线，空置后可选粮仓 `granary` 或市场 `market`。两者均保留右侧生活区和下方院门。北境以雪顶、耐寒菜畦呈现，沙漠游牧民使用平顶院屋，[沙漠市场](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Settlement_Whole_VillageMarket_DesertNomads.png)仍朝同一院心开摊。
