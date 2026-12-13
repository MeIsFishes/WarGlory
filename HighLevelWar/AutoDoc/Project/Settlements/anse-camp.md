# 安塞中央城镇布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

安塞列岛 `mercenary-camp` · 空间 `anse-mercenary-cross-20` · 玩法 `anse-mercenary` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_camp.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Camp_Neutral.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Camp_Empire_Weathered.png)

## 四门共用的十字城

四门同时接路，只有一个空间模型。占地 20 格，包围范围 6×6，四角各缺 2×2。整图边长 6.6 格，狼人 5.98 格。下图每个符号代表一格，◎ 为锚点，■ 为其余占地，· 为空角。

```text
      北
  · · ◎ ■ · ·
  · · ■ ■ · ·
西 ■ ■ ■ ■ ■ ■ 东
  ■ ■ ■ ■ ■ ■
  · · ■ ■ · ·
  · · ■ ■ · ·
      南
```

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 空角 | ↑ 北门与公共厅 | 空角 |
| 中 | ← 西门与作坊 | 雕像环路 | 商街与东门 → |
| 下（南） | 空角 | 南街与南门 ↓ | 空角 |

北、南两门经门内窄道直达广场两端，西、东两门沿作坊前的弯道进入广场两侧。广场分左右两条弧线绕过雕像，四条街没有穿过雕像底座。对应节点为 `north`、`south`、`west`、`east` 及同侧的 `-throat`、`-plaza` 系列。

## 建筑与升级范围

以狼人白天的三张整图为例。尺寸按可见轮廓相对单幅画布估算，街区为成组范围。

| 基础 | 城镇升级 I | 城镇升级 II |
| --- | --- | --- |
| ![基础](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_CentralTown_0.png) | ![城镇升级 I](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_CentralTown_1.png) | ![城镇升级 II](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_CentralTown_2.png) |

| 对象 | 朝向、位置与落点 | 约宽×高 |
| --- | --- | --- |
| 北侧公共建筑 | 北臂尽端正面向下，中央门轴对准广场，翼屋分列两边 | 基础主厅 25%×20%，末级门楼群 55%×35% |
| 东西作坊和商铺 | 两翼夹街布置，开间朝向各自街道，外沿止于侧门内 | 单栋约 15%×15%，末级沿街连片 |
| 中心雕像 | 基座落在画面中心稍下，前方朝南门，左右绕行 | 基础约 10%×15%，末级约 15%×25% |
| 南街和墙塔 | 两列房屋沿街朝内，南门在前墙正中，左右门塔分立门洞两侧 | 末级南门及两塔合宽约 40% |

`empty` → `anse-town-1` → `anse-town-2` 沿原街区加密建筑、加高门楼并补强外墙。建设范围覆盖整城，没有单独的田地或摊位预留区。四门、环路和中心基座是跨级对照位置。

帝国、共和国、哥布林、北境和沙漠游牧民通过 `ModelUv` 选择各自图集的左上、右上、左下三个状态，见[帝国图集](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Camp_Empire_Weathered.png)。狼人昼夜用独立整图，[月圆末级](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_CentralTown_2_FullMoon.png)仍沿用同一街道。
