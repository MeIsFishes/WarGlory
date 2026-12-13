# 出生土堡布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

林岭 `V1`、`V2` 和安塞列岛 `spawn-1`、`spawn-2`、`spawn-3`、`spawn-4` · 空间与玩法均为 `village-spawn-4` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_unoccupied_fort.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_Fort.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Unoccupied_Fort_Empire.png)

## 正面单门

实心 2×2，左上格为锚点。整图边长 2.25 格，狼人 1.98 格。共用 `n0` 至 `n1` 的短路，外接点 `n1` 在正面，与[总部](headquarters.md)使用同一门轴。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 后墙 | 坡顶屋 | 屋后附属物 |
| 中 | 左墙 | 内侧屋面 | 侧仓 |
| 下（南） | 收坡墙脚 | ↓ 正门 | 收坡墙脚 |

| 未占领 | 帝国占领 | 狼人月圆 |
| --- | --- | --- |
| ![未占领](../../../Assets/Resources/Crown/Art/Buildings/Unoccupied/Crown_Settlement_Unoccupied_Fort.png) | ![帝国占领](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Crown_Settlement_Unoccupied_Fort_Empire.png) | ![狼人月圆](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_SpawnFort_0_FullMoon.png) |

## 固定轮廓与状态

以帝国图估算，屋顶约占画布宽 55%、高 30%，屋脊沿左右方向，前立面朝下，屋身收在墙内。正面门洞约宽 15%、高 20%，门槛与前墙脚齐平。右侧仓棚约宽 20%、高 15%，贴右墙向右下出檐。外墙底部接近整幅图宽，左右收坡，门前没有独立院落。

无功能建设路线，也没有建设预留区。中立和六阵营沿用门洞、墙脚与侧仓位置。[沙漠游牧民](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Settlement_Unoccupied_Fort_DesertNomads.png)在后侧增加方形小塔，[狼人白天](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_SpawnFort_0.png)与月圆版保持相同门轴。未启用的出生位可保留土堡，启用出生位开局换为对应阵营一级总部，这一替换不属于土堡升级。
