# 安塞小村庄四向布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

四向共用玩法 `anse-village`。每座均为实心 2×2，锚点在左上格。**看围栏缺口辨方向**，院门朝向与主屋门面可以不同。图中上北下南，箭头表示唯一外接方向。各节尺寸为帝国参照图中可见宽×高占画布的估算比例。

固定物包括主屋、附屋、井和院栏。空置时堆料的位置可换为农田 `anse-farm` 或商站 `anse-trade`，二者互斥。六阵营及狼人月圆版沿用各向分区，中立图独立于占领后的空置图。

## 南向

空间 `anse-village-l-3` · 安塞列岛 `village-1`、`village-3` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_village.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_AnseVillage.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_South_Empire_Frame_01.png)

整图边长 2.6 格，狼人 2.08 格。`anse-village-l-3` 沿用历史名称，四格均占用。道路由院心 `yard` 向下接 `south-entry`。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 建设区 | 主屋门阶 | 主屋东端 |
| 中 | 院内支路 | 院心 | 井 |
| 下（南） | 附屋 | ↓ 南门 | 菜圃 |

主屋约 50%×40%，长立面朝左下，门阶在上侧院沿。附屋约 30%×25%，落在左下围栏内，门面向下。井约 18%×22%，井座在菜圃上方。左上建设区约 30%×20%，摊面朝右下，摊脚与主屋门阶错开。

| 帝国空置 | 农田 | 商站 |
| --- | --- | --- |
| ![帝国空置](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_South_Empire_Frame_01.png) | ![农田](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_South_Empire_Frame_05.png) | ![商站](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_South_Empire_Frame_09.png) |

## 北向

空间 `anse-village-north-4` · 安塞列岛 `village-5`、`village-7` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_village_north.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_AnseVillageNorth.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_North_Empire_Frame_01.png)

整图边长 2.6 格，狼人 2 格。道路由 `yard` 向上接 `north-entry`，从建设区与井之间穿出。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 建设区 | ↑ 北门 | 井与菜圃 |
| 中 | 储料边 | 院心 | 院路 |
| 下（南） | 附屋 | 前栏 | 主屋 |

主屋约 45%×35%，落在右下，门面向下靠前栏。附屋约 25%×25%，在左下朝右下开门。井约 18%×20%，贴右上围栏。建设区约 30%×20%，位于左上，商站开口朝院内，位置与南向一样在左上，不能把南向整图旋转半圈。

| 帝国空置 | 农田 | 商站 |
| --- | --- | --- |
| ![帝国空置](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_North_Empire_Frame_01.png) | ![农田](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_North_Empire_Frame_05.png) | ![商站](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_North_Empire_Frame_09.png) |

## 西向

空间 `anse-village-west-4` · 安塞列岛 `village-2`、`village-6` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_village_west.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_AnseVillageWest.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_West_Empire_Frame_01.png)

整图边长 2.6 格，狼人 2.36 格。道路由 `yard` 向左接 `side-entry`。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 主屋 | 主屋东端 | 附屋 |
| 中 | ← 西门 | 院心 | 内栏 |
| 下（南） | 井 | 前栏 | 建设区 |

主屋约 50%×40%，门阶在院心左上，长立面朝下。附屋约 25%×22%，沿右上围栏、门面朝左下。井约 22%×25%，落在西门下侧。右下建设区约 30%×25%，商站沿右栏朝左侧院路开摊。

| 帝国空置 | 农田 | 商站 |
| --- | --- | --- |
| ![帝国空置](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_West_Empire_Frame_01.png) | ![农田](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_West_Empire_Frame_05.png) | ![商站](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_West_Empire_Frame_09.png) |

## 东向

空间 `anse-village-east-4` · 安塞列岛 `village-4`、`village-8` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_village_east.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_AnseVillageWest.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/VillageVariants/Crown_Anse_Village_West_Empire_Frame_01.png)

整图边长 2.6 格，狼人 2.36 格。道路由 `yard` 向右接 `side-entry`。中立图和各占领状态均设置 `MirrorX=true`，上节三张图是所用的西向源图。下表按镜像后的实际方向阅读。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 附屋 | 主屋西端 | 主屋 |
| 中 | 内栏 | 院心 | 东门 → |
| 下（南） | 建设区 | 前栏 | 井 |

主屋移至右上，门面仍朝下，附屋在左上朝右下。井在东门下侧，建设区在左下，商站朝右侧院路开摊。四者尺寸与西向相同。[狼人商站母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_West_2.png)也共用西向图，东西两向的绘制偏移和接路点分别由各自布局给出。
