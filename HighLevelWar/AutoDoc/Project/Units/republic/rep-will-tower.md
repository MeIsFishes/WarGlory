# 瞭望塔

## 1. 基本信息与一句话描述

配置 ID：`Republic_Will_Watchtower`。共和国英雄威尔建造的固定召唤结构；展示名与描述使用 `CROWN_WILL_TOWER_NAME`、`CROWN_WILL_TOWER_DESCRIPTION`。

> 瓦顶小塔是威尔随军赶工搭起的。<br>
> 瞭望塔完工后在己方回合开始时自动攻击射程内的敌人，无法占领据点。瞭望台可以延长驻守时间。

## 2. 单位定位

瞭望塔用于控制附近区域并支援友军，依赖建造位置与英雄升级。它不能移动，施工和完成状态均保持初始朝向，不随目标转向。施工期间尚不能发挥完成塔的攻击作用，完成后受召唤持续时间约束。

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
| `Republic_Will_Watchtower_MusketShot` | `Republic_Will_Watchtower_MusketShot` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_MusketShot](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_MusketShot.png) |
| `Republic_Will_Watchtower_Musket01` | `Republic_Will_Watchtower_Musket01` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-MUSKET;ExcludedUpgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_Musket01](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_Musket01.png) |
| `Republic_Will_Watchtower_Musket02` | `Republic_Will_Watchtower_Musket02` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_02](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_02.png) |
| `Republic_Will_Watchtower_Musket03` | `Republic_Will_Watchtower_Musket03` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-MUSKET;ExcludedUpgrade,string,WILL-REINFORCE / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_03](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_03.png) |
| `Republic_Will_Watchtower_Musket04` | `Republic_Will_Watchtower_Musket04` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-GREEK-FIRE；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_Musket04](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_Musket04.png) |
| `Republic_Will_Watchtower_Musket05` | `Republic_Will_Watchtower_Musket05` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-PORTS / WILL-GREEK-FIRE；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_Musket05](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_Musket05.png) |
| `Republic_Will_Watchtower_Musket06` | `Republic_Will_Watchtower_Musket06` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_06](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_06.png) |
| `Republic_Will_Watchtower_Musket07` | `Republic_Will_Watchtower_Musket07` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-MUSKET;ExcludedUpgrade,string,WILL-GREEK-FIRE；Priority=20 | [Crown_Will_Tower_Musket_07](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_Musket_07.png) |
| `Republic_Will_Watchtower_GreekFireShot` | `Republic_Will_Watchtower_GreekFireShot` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_GreekFireShot](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_GreekFireShot.png) |
| `Republic_Will_Watchtower_GreekFire01` | `Republic_Will_Watchtower_GreekFire01` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_GreekFire01](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_GreekFire01.png) |
| `Republic_Will_Watchtower_GreekFire02` | `Republic_Will_Watchtower_GreekFire02` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_02](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_02.png) |
| `Republic_Will_Watchtower_GreekFire03` | `Republic_Will_Watchtower_GreekFire03` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-REINFORCE / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_03](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_03.png) |
| `Republic_Will_Watchtower_GreekFire04` | `Republic_Will_Watchtower_GreekFire04` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-MUSKET；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_GreekFire04](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_GreekFire04.png) |
| `Republic_Will_Watchtower_GreekFire05` | `Republic_Will_Watchtower_GreekFire05` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-PORTS / WILL-MUSKET；Priority=20 | [Crown_IdlePreview_Republic_Will_Watchtower_GreekFire05](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IdlePreview_Republic_Will_Watchtower_GreekFire05.png) |
| `Republic_Will_Watchtower_GreekFire06` | `Republic_Will_Watchtower_GreekFire06` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-LOOKOUT / WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_06](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_06.png) |
| `Republic_Will_Watchtower_GreekFire07` | `Republic_Will_Watchtower_GreekFire07` | CrownModelMatch；MinimumLevel,double,0;MaximumLevel,double,5;State,string,Completed;Upgrade,string,WILL-LOOKOUT / WILL-PORTS / WILL-REINFORCE / WILL-GREEK-FIRE;ExcludedUpgrade,string,WILL-MUSKET；Priority=20 | [Crown_Will_Tower_GreekFire_07](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport/Crown_Will_Tower_GreekFire_07.png) |

默认模型是木施工架`Republic_Will_Watchtower_Site`；加固升级的施工分支使用石施工架`Republic_Will_Watchtower_SiteStone`。完成态由建造者升级组合选择，不可把默认施工架当作可射击的完成塔。

木施工架使用两张独立站立图及六张独立坍塌图。四个石脚、木梁和交叉支撑按原站姿配准。坍塌先断梁，第四段在构件后方及两侧扬起灰褐色碎尘，最终落为低矮瓦砾。[正式红青双向采样](../../../media/art/unit-redraw-20261211/will-tower-wood-site.png) · [逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Republic_Will_Watchtower_Site/generation-index.json)

同时带瞭望台和射击孔的木制希腊火塔保留圆形主阁楼、双层蓝瓦和三处黄铜喷口。两张待机、四张出场、四张撤离和六张坍塌各使用独立画稿，发射沿用待机首帧。坍塌尘土沿瓦砾由密转疏。[正式红青双向采样](../../../media/art/unit-redraw-20261211/will-tower-greek-fire-lookout-ports.png) · [逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Republic_Will_Watchtower_GreekFire03/generation-index.json)

带射击孔的木制火枪塔保留方形主阁楼、双坡蓝瓦、两根正侧枪管和一根向右侧伸出的枪管。十六张独立画稿覆盖待机、出场、撤离和坍塌。炮口闪光与火药烟在原枪口位置配合待机塔身显示。[正式红青双向采样](../../../media/art/unit-redraw-20261211/will-tower-musket-ports.png) · [逐帧绘制原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Republic_Will_Watchtower_Musket02/generation-index.json)

木施工架和二十一套完成态的重绘对照覆盖蓝灰瓦、木梁、加固石柱、石质交叉撑和原开孔。各塔分开保持瞭望台、武器和石脚位置，站立帧使用透明底。坍塌后瓦砾与蓝旗留在原地，灰尘逐段消散。[塔型前后对照](../../../media/art/unit-redraw-20261211/will-watchtower-redraw-compare.jpg)

## 4. 攻击与特殊行为

三种武器共用相同的基础伤害区间。瞭望台增加射程和持续时间，加固建筑增加生命上限和护甲。射击孔使塔对同一目标三连发，每发伤害降低。火枪额外提高伤害及射程。希腊火保持基础伤害，无视护甲，对树林目标有优势。锥头箭只强化箭矢和火枪。24种完成态外观共享箭矢、火枪、希腊火三类投射物表配置；不为每种组合复制攻击数值。默认使用箭矢；火枪与希腊火改装分别替换其当前攻击。箭矢、火枪弹和火焰使用各自弹道与命中表现，武器始终位于主阁楼，上层瞭望台不参与武器展示。每个完成态在发射时沿用本模型的普通待机塔身。火枪的炮口闪光和火药烟、希腊火的炮口火焰与飞行火束由瞭望塔着色器绘制，炮口位置与朝向分别依据各外观校准。希腊火命中使用火焰轻受击。射击孔仍按三连击、间隔0.2秒结算，末次发射沿用1.2秒动作时长。

新建塔和已有塔都继承英雄的相关升级；完成时从施工架切换为对应完成模型。承受攻击时塔本体保持原位，复制待机虚影后退并渐隐；致死时移除原模型画面，播放对应木、石材质及武器外观的六帧烟尘坍塌与废墟序列，每帧0.2秒，共1.2秒。

## 5. 天生技能

**构装体**（`construct`，被动）：不会疲劳；由单位表的 `SkillIds` 天生授予，图标为扳手与齿轮。

自动攻击由召唤物行为`CrownSummonWatchtower`驱动，不是独立技能CSV条目，也不能手动选中施放。

## 6. 可获得技能

无独立技能ID授予。瞭望台、射击孔、火枪/希腊火、加固等效果来自建造者威尔的升级，改变召唤物参数、武器或模型，详见[威尔升级项](rep-will.md#10-升级项)。

## 7. 动画清单

第3章每个完成态VisualId对应同前缀的`_Idle`、`_TowerShot`、`_Spawn`、`_Departure`与`_Death`等正式组；实际候选与条件以模型表和动画资产为准。24个完成态及木、石施工态均不配置MoveGroup或移动动画。26个外观的模型布局关闭CanTurn，保留原画初始朝向。

箭塔发射时使用 `CrownAnimationSound` 播放 `Crown_Sfx_BowRelease`。
 瞭望塔各外观具有构装体被动，不会疲劳，沿普通待机播放，不配置疲劳帧。

## 8. 动画剧本

完成态的旗布在固定挂点下弯折交替，塔身、地基、屋顶与武器保持刚性。站立时使用原待机节奏。发射组提供投射物与炮口，出场、离场和死亡由各自序列驱动；26行模型表HitGroup为空，受击使用待机虚影；施工态梁柱、交叉撑和石脚保持固定。所有姿态及预览保持初始方向，瞭望塔没有移动动画。

带射击孔的希腊火塔与带瞭望台的火枪塔均以站立塔身承载炮口着色器。木塔和石施工架坍塌后以碎片、散落残骸与逐步消散的灰尘收尾。[希腊火塔](../../../media/art/unit-redraw-20261211/will-tower-greek-fire-ports.png) · [火枪塔](../../../media/art/unit-redraw-20261211/will-tower-musket-lookout.png) · [石施工架](../../../media/art/unit-redraw-20261211/will-tower-stone-scaffold.png)

死亡声音：木塔及木施工架使用`Crown_Death_WoodBuilding`，石塔及石施工态使用`Crown_Death_StoneBuilding`，由模型表`DeathSoundKeys`按当前外观配置；在同一次坍塌开始后的共用时点播放一次，保留完整的落木或碎石尾音。

## 9. 配置与资源索引


征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Republic_Will_Transparent_Watchtower`，以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像；运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Republic_Will_Transparent_Watchtower.png`。

| 内容 | 当前来源 |
| --- | --- |
| 单位、名称和描述 | [单位表](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)、[中文本地化](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)、[英文本地化](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 攻击 | [攻击表](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)中的`Republic_Will_Watchtower_ArrowShot`、`Republic_Will_Watchtower_MusketShot`及`Republic_Will_Watchtower_GreekFireShot`基础武器行；加成取英雄升级表，弹道取[CrownProjectileCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownProjectileCsvData.csv)，动作以ProjectileId引用 |
| 召唤与升级 | [召唤表](../../../../Assets/Resources/Crown/Data/CrownSummonCsvData.csv)、[英雄升级表](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv) |
| 精确模型与动作组 | [模型表](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)中的完成态 `Republic_Will_Watchtower_*` 行 |
| 箭塔 VisualId | 前缀 `Republic_Will_Watchtower_UpgradeCombination` 加 `00、01、02、05、04、07、09、12` |
| 火枪 VisualId | `Republic_Will_Watchtower_MusketShot` 及同类前缀的后缀 `01` 至 `07` |
| 喷火 VisualId | `Republic_Will_Watchtower_GreekFireShot` 及同类前缀的后缀 `01` 至 `07` |
| 正式动画与布局 | [动画资产目录](../../../../Assets/Resources/Crown/Data/Animations)、[表现布局](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 完整主体和预览 | [塔主体](../../../../Assets/Resources/Crown/Art/Units/Additional/WillSupport)、[正式预览](../../../../Assets/Resources/Crown/Art/Units/Previews) |
| 炮口与火束 | [着色器](../../../../Assets/Resources/Crown/Art/Effects/Crown_WatchtowerWeapon.shader)、[团结着色器采样](../../../media/art/unit-redraw-20261211/will-tower-weapon-shaders.png) |
| 希腊火 01 外观 | 待机、出场、撤离与六帧坍塌共十六张。[逐帧重绘原稿](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Republic_Will_Watchtower_GreekFire01/generation-index.json) |

后三类外观的排列均按“瞭望台、射击孔、加固”三位组合递增；箭塔编号沿用历史稳定 ID，不按数字大小重新编号。资源由现有完整帧烘焙与 Unity 导入导出生成。
