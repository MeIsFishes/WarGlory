# 林岭十字农庄布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

林岭 `V5`、`V6` · 空间 `village-cross-farm-5` · 玩法 `forest-farm` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_forest_farm.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_Farm.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_FarmEmpty_Empire.png)

## 十字院落与四侧接路

两处使用同一个空间模型。占地 5 格，中心为锚点，上下左右各伸一格，3×3 范围的四角留空。整图边长约 3.22 格，狼人为 3 格。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | — | 浅院 · 建设区 | — |
| 中 | ← 谷仓前 | 水井与院路 | 田地边 → |
| 下（南） | — | 推车 ↓ 菜圃 | — |

院路从上侧 `n0` 经 `n1` 到 `n2`，向左接 `n3`，向右经 `n4` 接 `n5`，向下经 `n6` 接 `n7`。院心和谷仓门前另有 `farm-courtyard`、`barn-door` 两条矢量路径。箭头表示可外接的支路，地块并未因此增加。

## 固定物与预留区

帝国三态共用西侧谷仓、井、田地与南侧推车。以下宽×高按帝国整图可见外轮廓估算。

| 空置 | 磨坊 | 驿站 |
| --- | --- | --- |
| ![空置](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_FarmEmpty_Empire.png) | ![磨坊](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_FarmMill_Empire.png) | ![驿站](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Whole_FarmPost_Empire.png) |

| 区域 | 门面与落点 | 约宽×高 |
| --- | --- | --- |
| 西侧谷仓 | 山墙门朝下，门槛落在左臂下沿，右墙靠井边路 | 45%×35% |
| 院心井 | 井口朝上，落在谷仓与田地间，下侧留分岔 | 15%×15% |
| 东田与南圃 | 东侧田垄面向院心，南侧推车在左、菜圃在右，通道从中间穿过 | 东田 35%×30%，南侧合计 40%×25% |
| 北侧浅院 | 围栏内的门面向下对井，磨坊叶片向上伸，驿站入口沿用院前空隙 | 磨坊含叶片 30%×30%，驿站 35%×20% |

磨坊 `mill` 与驿站 `post` 互斥，均占北侧浅院。六阵营及狼人月圆版共用这一分区。[北境驿站](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Northern/Crown_Settlement_Whole_FarmPost_Northern.png)与[沙漠磨坊](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Settlement_Whole_FarmMill_DesertNomads.png)的屋顶轮廓不同，建筑基部仍落在井的上方。
