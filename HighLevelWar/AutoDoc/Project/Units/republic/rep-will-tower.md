# 瞭望塔

## 1. 基本信息与一句话描述

配置 ID：`Republic_Will_Watchtower`。共和国英雄威尔建造的固定召唤结构；展示名与描述使用 `CROWN_WILL_TOWER_NAME`、`CROWN_WILL_TOWER_DESCRIPTION`。

一句话描述：威尔在战场上建造的临时远程防御塔，可随英雄升级扩建与改装武器。

## 2. 单位定位

瞭望塔用于控制附近区域并支援友军，依赖建造位置与英雄升级。它不能移动，施工期间尚不能发挥完成塔的攻击作用，完成后受召唤持续时间约束。

## 3. 外观与武装

蓝色瓦顶、暖木结构与灰石基座构成默认轮廓。加固后塔身、承重柱、梁、交叉支撑及阁楼结构均为石质，保留蓝瓦屋顶。蓝白旗布挂点固定，在待机与其他站立动作中飘扬。

射箭与火枪主阁楼为方形，希腊火主阁楼为圆形。瞭望台是独立的上层无武器阁楼，形状随主阁楼；射击孔扩大主阁楼。火枪与喷火的普通版本为单装置，射击孔版本为三个装置，枪管或喷口从主阁楼的暗孔内向墙外伸出。

三种互斥武器与瞭望台、射击孔、加固的叠加组合分别使用独立主体与表现 ID，共 24 种完成态。施工费用升级沿用对应外观。[全组合对照](../../../media/art/will-tower-upgrades/tower-combinations.png)来自正式资源的 Edit Mode 原生预览。

### 模型规则与施工态

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Republic_Will_Watchtower_Site` | `Republic_Will_Watchtower_Site` | 默认；Priority=0 | [Crown_Will_Support_01](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Support_01.png) |
| `Republic_Will_Watchtower_SiteStone` | `Republic_Will_Watchtower_SiteStone` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Constructing;Upgrade,string,WILL-REINFORCE；Priority=1 | [Crown_Will_Support_03](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Support_03.png) |
| `Republic_Will_Watchtower_UpgradeCombination00` | `Republic_Will_Watchtower_UpgradeCombination00` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T00](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T00.png) |
| `Republic_Will_Watchtower_UpgradeCombination01` | `Republic_Will_Watchtower_UpgradeCombination01` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT;ExcludedUpgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T01](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T01.png) |
| `Republic_Will_Watchtower_UpgradeCombination02` | `Republic_Will_Watchtower_UpgradeCombination02` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T02](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T02.png) |
| `Republic_Will_Watchtower_UpgradeCombination05` | `Republic_Will_Watchtower_UpgradeCombination05` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS;ExcludedUpgrade,string,WILL-REINFORCE / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T05](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T05.png) |
| `Republic_Will_Watchtower_UpgradeCombination04` | `Republic_Will_Watchtower_UpgradeCombination04` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-REINFORCE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T04](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T04.png) |
| `Republic_Will_Watchtower_UpgradeCombination07` | `Republic_Will_Watchtower_UpgradeCombination07` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-REINFORCE;ExcludedUpgrade,string,WILL-PORTS / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T07](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T07.png) |
| `Republic_Will_Watchtower_UpgradeCombination09` | `Republic_Will_Watchtower_UpgradeCombination09` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-REINFORCE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T09](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T09.png) |
| `Republic_Will_Watchtower_UpgradeCombination12` | `Republic_Will_Watchtower_UpgradeCombination12` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE;ExcludedUpgrade,string,WILL-MUSKET / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_T12](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_T12.png) |
| `Republic_Will_Watchtower_MusketShot` | `Republic_Will_Watchtower_MusketShot` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket.png) |
| `Republic_Will_Watchtower_Musket01` | `Republic_Will_Watchtower_Musket01` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-MUSKET;ExcludedUpgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_01](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_01.png) |
| `Republic_Will_Watchtower_Musket02` | `Republic_Will_Watchtower_Musket02` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_02](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_02.png) |
| `Republic_Will_Watchtower_Musket03` | `Republic_Will_Watchtower_Musket03` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-MUSKET;ExcludedUpgrade,string,WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_03](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_03.png) |
| `Republic_Will_Watchtower_Musket04` | `Republic_Will_Watchtower_Musket04` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_04](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_04.png) |
| `Republic_Will_Watchtower_Musket05` | `Republic_Will_Watchtower_Musket05` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-PORTS / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_05](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_05.png) |
| `Republic_Will_Watchtower_Musket06` | `Republic_Will_Watchtower_Musket06` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_06](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_06.png) |
| `Republic_Will_Watchtower_Musket07` | `Republic_Will_Watchtower_Musket07` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_07](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_07.png) |
| `Republic_Will_Watchtower_GreekFireShot` | `Republic_Will_Watchtower_GreekFireShot` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire.png) |
| `Republic_Will_Watchtower_GreekFire01` | `Republic_Will_Watchtower_GreekFire01` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_01](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_01.png) |
| `Republic_Will_Watchtower_GreekFire02` | `Republic_Will_Watchtower_GreekFire02` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_02](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_02.png) |
| `Republic_Will_Watchtower_GreekFire03` | `Republic_Will_Watchtower_GreekFire03` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_03](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_03.png) |
| `Republic_Will_Watchtower_GreekFire04` | `Republic_Will_Watchtower_GreekFire04` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_04](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_04.png) |
| `Republic_Will_Watchtower_GreekFire05` | `Republic_Will_Watchtower_GreekFire05` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-PORTS / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_05](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_05.png) |
| `Republic_Will_Watchtower_GreekFire06` | `Republic_Will_Watchtower_GreekFire06` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_06](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_06.png) |
| `Republic_Will_Watchtower_GreekFire07` | `Republic_Will_Watchtower_GreekFire07` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_07](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_07.png) |

默认模型是木施工架`Republic_Will_Watchtower_Site`；加固升级的施工分支使用石施工架`Republic_Will_Watchtower_SiteStone`。完成态由建造者升级组合选择，不可把默认施工架当作可射击的完成塔。

## 4. 攻击与特殊行为

默认使用箭矢；火枪与希腊火改装分别替换其当前攻击。箭矢、火枪弹和火焰使用各自弹道与命中表现，武器始终位于主阁楼，上层瞭望台不参与武器展示。当前每种武器使用一个 TowerShot 动作，不另分轻重攻击动作。

新建塔和已有塔都继承英雄的相关升级；完成时从施工架切换为对应完成模型。轻、重受击按现有条件选取不同长度的反应序列；致死时进入同材质的烟尘坍塌与废墟序列。当前各外观只有一套致死动作。

## 5. 天生技能

无。自动攻击由召唤物行为`CrownSummonWatchtower`驱动，不是独立技能CSV条目，也不能手动选中施放。

## 6. 可获得技能

无独立技能ID授予。瞭望台、射击孔、火枪/希腊火、加固等效果来自建造者威尔的升级，改变召唤物参数、武器或模型，详见[威尔升级项](rep-will.md#10-升级项)。

## 7. 动画清单

第3章每个完成态VisualId对应同前缀的`_Idle`、`_Movement`、`_TowerShot`、`_Spawn`、`_Departure`与`_HitReaction`等正式组；实际候选与条件以模型表和动画资产为准。完成态的MoveGroup已指向各自`{VisualId}_Movement`，条件为`CrownAnimationMoving`，复用两张真正不同的旗布姿态并按表现时间循环。木、石施工态的MoveGroup也分别指向`Republic_Will_Watchtower_Site_Movement`与`Republic_Will_Watchtower_SiteStone_Movement`，各含真正不同的两张完整构架图，条件为`CrownAnimationMoving`，原Idle保持。该路由不赋予瞭望塔玩法移动能力。

## 8. 动画剧本

完成态的旗布在固定挂点下弯折交替，塔身、地基、屋顶与武器保持刚性。站立时使用原待机节奏，射击、出场、离场和受击仍由各自正式组驱动；施工态梁柱、交叉撑和石脚保持固定，专用移动双帧只在最近柱面的局部材质受光上有微小变化。瞭望塔不能移动；不因配置有移动动画组产生移动指令。

## 9. 配置与资源索引

| 内容 | 当前来源 |
| --- | --- |
| 单位、名称和描述 | [单位表](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)、[中文本地化](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)、[英文本地化](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 攻击 | [攻击表](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)中的 `Republic_Will_Watchtower_ArrowShot`、`Republic_Will_Watchtower_MusketShot`、`Republic_Will_Watchtower_GreekFireShot` |
| 召唤与升级 | [召唤表](../../../../Assets/Resources/Crown/Data/CrownSummonCsvData.csv)、[英雄升级表](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv) |
| 精确模型与动作组 | [模型表](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)中的完成态 `Republic_Will_Watchtower_*` 行 |
| 箭塔 VisualId | 前缀 `Republic_Will_Watchtower_UpgradeCombination` 加 `00、01、02、05、04、07、09、12` |
| 火枪 VisualId | `Republic_Will_Watchtower_MusketShot` 及同类前缀的后缀 `01` 至 `07` |
| 喷火 VisualId | `Republic_Will_Watchtower_GreekFireShot` 及同类前缀的后缀 `01` 至 `07` |
| 正式动画与布局 | [动画资产目录](../../../../Assets/Resources/Crown/Data/Animations)、[表现布局](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 完整主体和预览 | [塔主体](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport)、[正式预览](../../../../Assets/Resources/Crown/Art/Units/Previews) |

后三类外观的排列均按“瞭望台、射击孔、加固”三位组合递增；箭塔编号沿用历史稳定 ID，不按数字大小重新编号。资源由现有完整帧烘焙与 Unity 导入导出生成。
