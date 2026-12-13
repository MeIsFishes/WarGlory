# 安塞铸剑所布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

安塞列岛 `bonus-west-north`、`bonus-west-south` · 空间 `anse-blade-4` · 玩法 `anse-blade` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_blade.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Neutral_02.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Empire_Frame_01.png)

## 前院接路

两处朝向一致，占地为实心 2×2，左上格为锚点。占领后的整图边长约 2.01～2.38 格，包含透明边和屋顶。各级以围栏和墙脚对齐地块，绘制尺寸和偏移见布局 JSON 的 `Models`。中立破败图单独配置。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 侧棚位置 | 炉房屋面 | 烟囱 |
| 中 | 工具区 | 工位 | 炉口 |
| 下（南） | 砧座 | ↓ 门前通道 | 侧栏 |

`gate → inner-gate → yard → forge`。路宽 0.13～0.20 格。由前栏缺口进院，绕过左侧砧座，接工坊门槛或炉前石台。共和国沿桶和前栏之间的窄道向右接门，北境末级绕开雪柱。

[路点与占地对照](../../media/art/settlement-construction/anse-bonus-footprints.png)中，外接点固定。中立图使用布局级节点，各阵营和等级单独配置三个内节点。

## 建筑与建设区

| 对象 | 位置、朝向与落点 | 帝国图可见部分约占画布宽×高 |
| --- | --- | --- |
| 炉房 | 后侧偏右，炉口和门面朝向前院，右侧墙脚在侧栏以内。烟囱竖直穿出屋面 | 基础约 60%×45% |
| 前院工位 | 砧座落在左栏内侧，侧棚从后屋向左展开，棚柱止于通道以外 | 基础砧座约 15%×15% |

| 外观顺序 | 已占领状态 | 主体与作业区 |
| --- | --- | --- |
| 第 1 级 · 基础 | `empty` | 低炉房配短烟道，炉门暗，前院可见砧台。 |
| 第 2 级 · 建设 I | `anse-blade-1` | 单根高烟囱越过屋脊，炉火点亮，工作区延伸至侧棚。 |
| 第 3 级 · 建设 II | `anse-blade-2` | 双烟囱和并列的亮炉膛形成连续炉房，侧棚保留操作空间。工坊内没有人形陈列。 |

## 阵营与等级对照

共和国使用陶瓦和拱券，哥布林用扎束茅顶，北境保留覆雪的直脊和原木山墙。沙漠游牧民将两座烟囱砌在平台上。狼人日间与月圆共用各级绘制尺寸与偏移，分别标注院路。下表为透明运行图，按原图画布展示。

| 阵营 | 基础 | 建设 I | 建设 II |
| --- | --- | --- | --- |
| 帝国 | ![帝国铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Empire_Frame_01.png) | ![帝国铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Empire_Frame_05.png) | ![帝国铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Empire_Frame_09.png) |
| 共和国 | ![共和国铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Republic_Frame_01.png) | ![共和国铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Republic_Frame_05.png) | ![共和国铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Republic_Frame_09.png) |
| 哥布林 | ![哥布林铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Goblin_Frame_01.png) | ![哥布林铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Goblin_Frame_05.png) | ![哥布林铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Goblin_Frame_09.png) |
| 北境之民 | ![北境之民铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Northern_Frame_01.png) | ![北境之民铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Northern_Frame_05.png) | ![北境之民铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Blade_Northern_Frame_09.png) |
| 沙漠游牧民 | ![沙漠游牧民铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Blade_DesertNomads_Empty.png) | ![沙漠游牧民铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Blade_DesertNomads_Stage1.png) | ![沙漠游牧民铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Blade_DesertNomads_Stage2.png) |
| 狼人 | ![狼人铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Forge_0.png) | ![狼人铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Forge_1.png) | ![狼人铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Forge_2.png) |
| 狼人月圆 | ![狼人月圆铸剑所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Forge_0_FullMoon.png) | ![狼人月圆铸剑所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Forge_1_FullMoon.png) | ![狼人月圆铸剑所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Forge_2_FullMoon.png) |
