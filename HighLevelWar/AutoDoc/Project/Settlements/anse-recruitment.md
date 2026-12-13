# 安塞征募所布局

[据点总览](index.md) · [阵营风格](../Factions/faction-styles.md)

安塞列岛 `bonus-north-west`、`bonus-north-east` · 空间 `anse-recruitment-4` · 玩法 `anse-recruitment` · [布局 JSON](../../../Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_anse_recruitment.json) · [中立图](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Neutral_01.png) · [参照母版](../../../ArtSources/Animations/Originals/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Empire_Frame_01.png)

## 前侧偏右接路

两处朝向一致，占地为实心 2×2，左上格为锚点。占领后的整图边长约 1.98～2.60 格，包含透明边和屋顶。各级以围栏和墙脚对齐地块，绘制尺寸和偏移见布局 JSON 的 `Models`。中立破败图单独配置。

| 方位 | 左（西） | 中 | 右（东） |
| --- | --- | --- | --- |
| 上（北） | 长厅西端或瞭望楼 | 长厅 | 右侧厅墙 |
| 中 | 前廊 | 厅门和台阶 | 登记桌位 |
| 下（南） | 前栏 | 集合场 | 出口 ↘ |

`gate → inner-gate → yard → hall`。从前栏偏右的开口进入集合场，向左上接长厅。基础图止于登记窗前，建成后接台阶下沿。狼人入口避开短栏和花丛。路宽 0.17～0.20 格。

[路点与占地对照](../../media/art/settlement-construction/anse-bonus-footprints.png)中，外接点固定。中立图使用布局级节点，各阵营和等级单独配置三个内节点。

## 建筑与建设区

| 对象 | 位置、朝向与落点 | 帝国图可见部分约占画布宽×高 |
| --- | --- | --- |
| 长厅 | 后侧横向展开，主檐由左下向右上延伸，登记窗口和厅门朝向前院。厅柱沿集合场后沿落地 | 基础约 65%×45% |
| 瞭望楼 | 末级在长厅左端升起，楼脚接长厅侧墙，顶旗高出主体 | 末级约 25%×65% |

| 外观顺序 | 已占领状态 | 主体与作业区 |
| --- | --- | --- |
| 第 1 级 · 基础 | `empty` | 低矮的敞口登记棚只有一列长檐，前方留出集合场。 |
| 第 2 级 · 建设 I | `anse-recruitment-1` | 登记棚封成带正门的大厅，台阶朝前，入口两侧悬旗。 |
| 第 3 级 · 建设 II | `anse-recruitment-2` | 长厅加高，左端竖起带旗的瞭望楼，右侧仍留登记位置。 |

## 阵营与等级对照

共和国的陶瓦长廊和沙漠游牧民的平顶厅都在左端设塔。狼人版本在暗木门廊上保留尖拱，月圆时透出暖光。狼人日间与月圆共用各级绘制尺寸与偏移，分别标注院路。下表为透明运行图，按原图画布展示。

| 阵营 | 基础 | 建设 I | 建设 II |
| --- | --- | --- | --- |
| 帝国 | ![帝国征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Empire_Frame_01.png) | ![帝国征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Empire_Frame_05.png) | ![帝国征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Empire_Frame_09.png) |
| 共和国 | ![共和国征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Republic_Frame_01.png) | ![共和国征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Republic_Frame_05.png) | ![共和国征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Republic_Frame_09.png) |
| 哥布林 | ![哥布林征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Goblin_Frame_01.png) | ![哥布林征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Goblin_Frame_05.png) | ![哥布林征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Goblin_Frame_09.png) |
| 北境之民 | ![北境之民征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Northern_Frame_01.png) | ![北境之民征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Northern_Frame_05.png) | ![北境之民征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Anse/Crown_Anse_Recruitment_Northern_Frame_09.png) |
| 沙漠游牧民 | ![沙漠游牧民征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Recruitment_DesertNomads_Empty.png) | ![沙漠游牧民征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Recruitment_DesertNomads_Stage1.png) | ![沙漠游牧民征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/DesertNomads/Crown_Anse_Recruitment_DesertNomads_Stage2.png) |
| 狼人 | ![狼人征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Recruitment_0.png) | ![狼人征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Recruitment_1.png) | ![狼人征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Recruitment_2.png) |
| 狼人月圆 | ![狼人月圆征募所1](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Recruitment_0_FullMoon.png) | ![狼人月圆征募所2](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Recruitment_1_FullMoon.png) | ![狼人月圆征募所3](../../../Assets/Resources/Crown/Art/Buildings/SettlementFactions/Werewolf/Crown_Werewolf_Recruitment_2_FullMoon.png) |
