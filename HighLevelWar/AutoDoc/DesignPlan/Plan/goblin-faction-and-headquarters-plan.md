# 哥布林阵营与大本营成长实施 Plan

2026-10-25本篇完成记录：7.1八项已按a～h完成；正式Review为`AutoDoc/DesignPlan/Review/goblin-faction-and-headquarters-review.md`。历史制作与退役生成器引用只作过程记录，当前配置/导入入口以7.4/7.5及正式Review为准。修正趟次2九图已沿CrownAnimationResolutionAssets完成全量计划与导出，九项导入failures0，round-4通过，主代理最终资产编排和正式Battle移动/轻投回归通过。沿用当前统一补给规则，旧20/30/40数值不覆盖现状配置。一本突袭不在本篇假定完成；当前任务不扩大至二三本和法术。

## 1. 需求明确

### 1.1 需求对齐

1. 输入为`2026.10.24/goblin-faction-and-headquarters.md`及2026-10-24用户两项明确答复：只交付阵营入口、三级大本营、一本4单位，二三本7单位不开放、不建占位；经济、占地、人口和生产节奏沿用现有阵营。本篇0节显式记录验收范围变化，非静默降标。
2. 新增枚举Goblin，稳定ID为GOB-BOY、GOB-SPR、GOB-JAV、GOB-BAT。真实可用目录是本篇核心依赖，因此本篇一并制作四单位基础数据、攻击/模型路由与完整动画；一本篇随后完成突袭被动及完整战斗边界验收，不把基础注册作为第二个平行实现。四者既有策划属性直接沿用；本次不增加英雄、专属科技、AI人格或资源种类。
3. 三阶段为聚落→村庄→大王寨，位置与2×2占地不变，费用300食物/100黄金、600/250，均1回合，人口20/30/40，初始100/50；生产一本沿用0回合和统一每回合订单限制。选中、满阶、升级反馈复用既有菜单。
4. 身体尺度按普通人类裸足至头顶2/3，排除装备；蝙蝠不缩成哥布林身体尺度。三种哥布林草绿皮肤、赤脚、破衣；木棒方盾/双手长矛无盾/过顶标枪圆盾分别对应，蝙蝠无骑手。
5. 验收方式为6.1“流程log验收”，美术检查实际资产编排，不要求游戏截图。程序与美术case分别判定，所有列出项均为主干；保留8/11单位及其他身体为明确范围外，绝不写其已实现。
6. 用户追加外观设定：GOB-BOY持破木条拼成的破烂方盾，GOB-JAV持破木条拼成的圆盾。两外观原画和全部9套动画统一更新；已经生成的旧盾候选不算已通过资产。先更新两张主参考原画，再改Idle基准与所有动作；保持方/圆差异、破木条拼缝与缺口、握持/前臂连接和同源物理尺寸，全部帧重新复核，不扩大程序范围或重复Plan审查。

### 1.2 美术资产验收覆盖

| 原编号 | case | 资产落点与检视 | 判定条件 |
| --- | --- | --- | --- |
| ART-01 | HQ-A1 | `Art/Buildings/Crown_HQ_Goblin_1/2/3.png`、对应总部CSV及MapCatalog模板；逐一对照当前heraldry原画，检查模型、UI缩略与前后遮挡组合 | 三阶段材质/组成/透明院落和门槛完整，模型/菜单无错配 |
| ART-02 | HQ-A2 | 三建筑与`Crown_Flag_Goblin`/`Crown_UI_HeaderFlag_Goblin`、PlayerColors与既有染色Shader；同阶段8玩家色、选中与普通组合 | 只染旗布/允许衣物，保留野猪徽记、草绿皮肤、木材和入口；旗杆不裁切 |
| ART-03 | HQ-A3 | 现有Production/Upgrade/Building View编排＋对应本地化 | 三阶段名称、图像、可升级/费用不足/满阶各状态完整；无新静态UI或裁字；关联HQ-F2～4 |
| ART-04 | HQ-A4 | Presentation四布局、三哥布林Idle首帧与IMP-MIL基准；统一坐标及地图缩放预览 | 按裸足/骨盆/肩/头顶地标测身体2/3，不按装备/透明画布；蝙蝠独立尺度 |

### 1.3 程序功能验收覆盖

| 原编号 | case | 功能落点、操作与证据 |
| --- | --- | --- |
| FUNC-01 | HQ-F1 | SetupController、SetupRules、FactionCsv；主菜单遭遇战选择Goblin，正式开局log证明阵营、聚落及四单位目录 |
| FUNC-02 | HQ-F2 | ProductionController与EconomyRules；聚落目录只有4真实一本单位；二三本ID不存在/不在名册且不能下单，无占位或错误他阵营名册 |
| FUNC-03 | HQ-F3 | EconomyRules.Upgrade和统一回合流程；先不足升级不扣费，再有足够资源按玩家操作两次升级；log保存费用、阶段、人口与目录4/4/4 |
| FUNC-04 | HQ-F4 | UpgradeController、HeadquartersCsv；大王寨无第四阶段，四单位仍可招募；验证重复升级无费用副作用 |
| FUNC-05 | HQ-F5 | 正式单位状态与升级流程；升级前记ID/数量/位置，升级后逐个比对不转职不重复生产 |

## 2. 数据部分

### 2.1 涉及到的数据概览

阵营/总部/单位/攻击/模型/本地化均沿用现有CSV与DataApi；运行状态仍是CrownBattleComponent，不建新Component或会话状态。四单位HP/甲/移动/攻击/费用/人口分别按一本表。小子/长矛手/蝙蝠物理近战射程1，掷矛兵物理远程射程2；不同目标条目累加，未列资源为0。小子Infantry+ShieldBearer，长矛手Infantry+Polearm，掷矛兵Infantry+Archer+ShieldBearer，蝙蝠Flying+Beast；基础视野沿用同类4/4/4/5，不增加特殊规则。

### 2.2 原有数据类与配置改动

| 原类/文件 | 改动 |
| --- | --- |
| CrownUnitCsvData.cs/CrownFaction枚举 | 在末尾追加Goblin，保持旧枚举值 |
| CrownUnitStats/ECrownUnitTag、CrownAttackCsvData.Validate、CrownAttributeRules.Tags | 追加复合目标选择器Ranged=Archer\|Crossbow\|Mage\|Firearm\|Siege，给掷矛兵“对远程+4”使用；任一真实类别标签匹配即加一次，不把弓手当作全部远程，不改既有单位标签/伤害；选择器双语显示“远程单位” |
| CrownFactionCsvData.csv | 新增Goblin名册4条ID与Goblin-1/2/3总部引用，旗帜资源键双语名称 |
| CrownFactionCsvData.cs / StartingUnitId列 | 明确地图阵营适配的初始步兵ID：Empire=IMP-SPR、Republic=REP-SMIL、Goblin=GOB-BOY；字段必须属于名册，三现有行同步迁移。避免“首个盾步兵”把共和国原剑民兵误改成长枪民兵；不影响StartupData显式Units |
| CrownHeadquartersCsvData.csv | 三级名字、模板hq-goblin-1/2/3、Sprite和两套正式Upgrade动画 |
| CrownUnitCsvData.csv、CrownAttackCsvData.csv、CrownUnitModelCsvData.csv | 新增四单位/4基础攻击与默认Priority=0模型，动画请求映射完整，复用共用AI Task；本篇不提前授予未完成突袭 |
| CrownMapCatalogData.asset、CrownPresentationData.asset | 仅由Unity现有公开Editor资产路径修改，追加3总部模板与4单位布局，不覆盖旧数据 |
| Loc_zh_CN.csv、Loc_en_US.csv | 阵营/阶段/四单位名字、描述、阶段提示和完整英文配对 |

## 3. 游戏逻辑部分

### 3.1 涉及到的游戏逻辑概览

数据驱动第三阵营选择→统一开局部署→既有生产与升级；本篇不新建System/StageListener或GameStage。

### 3.2 原有逻辑类改动

| 类 | 改动方向 |
| --- | --- |
| CrownSetupRules | 结构校验改Enum.IsDefined，保留两旧阵营兼容及AI角色锁定；开局基础步兵必须来自Goblin四名册，查实际初始化消费点后补齐 |
| CrownStages.InitializeBattle.Spawn | 将不支持当前阵营时的帝国/共和国二选一替换改为从当前阵营名册选择真实一本地面步兵；旧帝国仍IMP-SPR、共和国仍REP-SMIL，哥布林选GOB-BOY；只处理当前Spawn消费的地图Units/Guards，不改变InitializeConfiguredUnits对StartupData显式Units的语义，不能混入共和国兵种 |
| CrownPlayerColors与既有Crown_UnitDye/Crown_VillageForeground Shader | 追加哥布林旗布颜色profile，明确区分绿色皮肤与旗布/衣物；建筑所有权只用已审旗布区域，兼容旧profile |
| CrownHeadquartersAssets | 扩展现有公开Editor能力，允许只追加哥布林模板/贴图/升级动画，不调用会重写旧地图经济的全量Build，不新增平行导出器 |

必要框架能力缺口是染色profile及Editor增量导入，属于本案已授权改动；保持旧字段/旧资产向后兼容，Review记录影响和帝国/共和国回归。投矛发射后手为空，随后手伸向身体后侧遮挡区、握住携行的备用同形标枪并从后侧抽出，再回过顶姿态；按剧本分配后四帧，记录备用矛出现位置与手指遮挡，不用投射物回飞或忽然出现在举起的手中冒充重新取矛。

## 4. UI部分

### 4.1 涉及到的UI部分概览

复用现有Setup/Production/Upgrade/Building页面与UiList，不新增控件、View或静态结构，不修改Prefab/UiScene及导出配置源。现有标题/费用/详情绑定新增配置。Controller只改数据选项与具名阶段提示。

### 4.2 原有Ui/Hud改动

| Controller | 数据监听改动 |
| --- | --- |
| CrownSetupController | 遍历CrownFaction枚举并映射选项值，取消固定2项及二选一分支 |
| CrownProductionController、CrownUpgradeController、CrownUiText | 以Headquarters配置名表达阶段；复用已有监听和详情布局，范围只有四单位 |

实际验收时核实当前玩家主入口：Board.Headquarters按钮进入ShowVillageActions，CrownBoardController.Construction/ConstructionCardController绑定真实总部升级卡与详情；已授权旧UpgradeController仍存在但不是工具栏默认弹出的页。正式验收以当前主入口及生产页为准，旧UpgradeController仅作既有兼容展示检查；不为本案新增平行入口或恢复旧弹窗。原Plan对“点击工具栏直接出现旧升级页”的假设据此更正，功能范围及数据实现不变。

## 5. 美术部分

### 5.1 涉及到的美术表现概览

沿用UI-STYLE-001和当前heraldry原画，不使用历史scrap预览。完整PNG源文件先保存在正式Editor美术源目录，再用现有导入器导入运行资源。

### 5.2 美术资产完整性检查

| 资产组 | 候选路径 | 结论/依据 | 处理 |
| --- | --- | --- | --- |
| 三级建筑 | `AutoDoc/DesignPlan/media/2026.10.24/goblin-faction-and-headquarters/*heraldry*-sprite.png` | 已有源图，可复用，透明与阶段组成已初检；尚无运行导入/染色区 | 复制到Buildings，Unity导入，配置模板/区域/缩略 |
| 四主体及预览 | `.../goblin-tier-one-roster/*-sprite.png` | 已有角色原画；不能冒充动画，需以其为身份参考 | 生成完整动作，呼吸首帧成为实际预览；原画作恒定身形/装备参考 |
| 36单位动作＋2总部升级 | 无 | 缺失，需新增；每单位Idle/Move/轻重Attack/轻重Hit/DeathA/B/C | 内置image_gen透明PNG，逐帧审计，问题单帧重绘；现有manifest导入 |
| 旗帜与页头旗 | 现有Empire/Republic旗不符合野猪身份 | 无法直接复用 | 以野猪徽记原画为参考生成一致透明旗，再通过Unity导入/资源索引 |
| 标枪飞行资产 | 原掷矛兵原画中的粗制标枪；现有箭矢身份不符 | 无法直接复用现有箭矢，新增同形标枪 | 以原画为参考生成独立透明刚性标枪，源`ArtSources/Goblin/GOB-JAV/projectile.png`，manifest.projectiles按真实键导入 |
| 共用面板/纸面/资源与状态图标 | `Assets/Resources/Crown/Art/UI/` | 已有可直接复用，规格按UI总览 | 沿用，不生成重复图 |

### 5.3 新增美术资产

| 资产组 | 类型/规格 | 预期路径 |
| --- | --- | --- |
| 4×9完整动作 | 每套透明PNG，Idle/Move/两Attack/两Hit各8帧，三死亡各12帧（满足现有Death的12～20约束）；动作内共同画布、身体尺度和脚底登记；攻击/受击起止衔接Idle；飞行循环连续 | 源`Assets/Resources/Editor/Crown/ArtSources/Goblin/`，运行由导入器写`Assets/Resources/Crown/Art/Units/Additional/GOB-*/` |
| 2总部升级 | 每套8帧，1→2、2→3同位置同逻辑占地；起止对应静态建筑 | `Art/Buildings/Crown_HQ_Upgrade_Goblin_1_2/2_3.png`与正式Animations资产 |
| 旗帜两规格 | 竖幅和页头小旗，透明PNG，绿底骨白野猪头，适配既有UI比例 | `Art/UI/Crown_Flag_Goblin.png`、`Crown_UI_HeaderFlag_Goblin.png` |
| 标枪飞行单体 | 水平朝右透明PNG，与手持矛的木柄/金属尖比例一致，无手掌和人体 | `Assets/Resources/Crown/Art/Units/Additional/Effects/Crown_GOB_JAV_Projectile.png`；资源键`Crown_GOB_JAV_Projectile` |

动画制作前先在Temp写每单位独立分段剧本：轻/重攻击分动作，不仅幅度/改速；轻/重受击支撑与重心不同；死亡为前跪伏、后坐仰倒、侧失衡，蝙蝠按独立空中失速/翼伤侧旋/前栽坠落脚本处理。死亡明确武器去向，末帧不复活。真实ConditionTask为Idle的CrownAnimationNotMoving、Move的CrownAnimationMoving、Primary轻/重的CrownAnimationLightAttack/HeavyAttack、Hit轻/重的CrownAnimationLightHit/HeavyHit，三Death同用CrownAnimationFatal并由现有Select的均概率候选采样可达；总部Presentation用CrownAnimationAlways。条件写manifest并核验可达。所有动画每帧对照本外观Idle首帧，每对相邻帧检查体型、衣物细节、部位比例、握持、关节、脚底、重心与装备端点，循环尾首及跨动作全部覆盖。发现问题用image_gen单帧重绘并保留修复对照，禁止整图平移代替动作或逐帧按包围盒归一缩放。源图/导入统一尺度/完整播放证据分别保存；四单位共336帧及两建筑16帧全部检查。GOB-JAV投射物随帧4发射，攻击ActionSettings.ImpactFrame=4（零基），ProjectileKey指向同形标枪，使用现有投射流程；近战帧4命中。若生成动作事件偏移，先改剧本及ActionSettings，不改统一伤害时序。

## 6. GameStage部分

### 6.1 新增Editor入口（复用既有StageGroup）

现有UnitAnimationTest为战斗直达，不能验证菜单阵营选择。新增`Assets/Scripts/HighLevelWar/Editor/GameStage/CrownMenuStageEntryAsset.cs`，继承框架GameStageEntryAsset；ValidateEntry无额外输入，回调等待HighLevelWarGameEngine.StageGroupReady后记录菜单就绪并返回true。GameEngine.OnAwake已进入EnterInitialStageGroup，入口不再重复切换，不建空StartupData或第二调度器。编译后经MCP调用GameStageWindow.CreateEntryAsset(typeof(CrownMenuStageEntryAsset))创建`Assets/Resources/Editor/CrownMenuStageEntry.asset`，用GameStageEntryLauncher.Start启动；所有业务后续均由既有Menu/Setup Controller进入正式BattleStageGroup。

## 7. 实现顺序建议

### 7.1 实现顺序与Todo

1. [ ] 配置数据：追加枚举及CSV/本地化、四单位真实名册基础配置，不建未来7单位。
2. [ ] Utils及逻辑：SetupRules合法性/基础部署、PlayerColors和既有Shader profile增量；所有旧枚举值及旧数据保留。
3. [ ] UI Controller：数据驱动阵营选项和具名阶段提示，复用View/布局/UiScene。
4. [ ] 美术资产：先剧本，再38套源图和两旗；全帧/邻帧/切换审计与单帧修复；用MCP调用现有增量Editor入口、CrownAdditionalAnimationAssets.Import和资源索引；重载核对资产及Console；导入后统一尺度和播放复查。
5. [ ] GameStage入口：创建上述菜单Editor入口源码，经MCP通过框架工厂生成入口资产；既有CrownStages/Goblin开局映射在步骤2处理，不新增Stage或注册。
6. [ ] 文档与静态验证：更新直接相关Program/Design/Art事实，四单位草稿整理到正式Units目录；运行项目已有模型/配置验证及Unity编译，不新建测试框架。
7. [ ] 独立代码审查：按流程审实际改动，评估成立项及至多一次修正复审。
8. [ ] 主代理正式验收与Review：进入下列正式场景按趟次操作，分别核对ART/FUNC，必要失败回路按流程；完成后正式Review、状态路径核验和Git条件记录。

### 7.2 验收安排

a～d通过且无硬阻塞后才开始正式验收。预计两趟，证据存Temp并在正式Review摘录关键结果，不依赖仅临时文件。

- HQ-T1：通过`GameStageEntryLauncher.Start("Assets/Resources/Editor/CrownMenuStageEntry.asset")`进入既有菜单StageGroup，再由菜单和遭遇战设置操作进入forest-ridges。操作SetupController选Goblin、开局、打开聚落菜单/生产目录、已有部队登记、资源不足升级与拒绝、通过正常玩家回合累计资源后按正式命令/回合流程升级两次、检查满阶与目录。覆盖程序HQ-F1～5，按操作→本次log→预期→实际映射；参数和初始资源只能通过入口现有StartupData或实际玩家流程取得，不直接篡改运行Component。
- HQ-T2：Edit Mode检查实际建筑、旗帜、UI组合8玩家色及三阶段状态、单位与人类统一缩放布局；覆盖美术HQ-A1～4。以实际资产引用、材质profile、模板、序列Scale/Offset和播放检查记录为证据，不用文件存在代替编排。单位动画逐帧另附完整覆盖记录。

关键回归：帝国/共和国阵营选择、开局、目录和升级仍正常；原染色profile不变、绿色肤色不受所有权染色。正式验收不引入长期测试模块；最小一次性验收脚本和附属文件结束后删除，不手动处理meta。Git当前非仓库，不初始化或改远端；提交推送记不适用。此篇结束关闭其所有审查子代理，再进入一本篇。

### 7.3 Plan独立审查处理

开发期全帧检查后的导入配准修正：蝙蝠以躯干/颅面和翼骨对齐Idle，统一clip身体尺度，飞行根点提高至26地图像素；三死亡先跟踪躯干失速，再以真实接地点落到Y=3，保持单clip同一Scale，未逐帧缩放。小子Move八帧分别颜色重绘，F2/F5/F6另作皮肤局部重绘；仅引用各张输出的目标帧。侧倒F6脱手木棒原画完整但跨源格误归前帧，修正manifest源区域归属，不复制或补造武器。掷矛两动作F5放手，LaunchOffset分别(13,30)/(23,28)地图像素，经正式Controller统一96像素画布对照手掌。336帧边缘审核与原生全帧/尾首/动作衔接复查作为开发证据，正式验收仍按7.2执行。

2026-10-25批次扩大：本基础篇仍按已确认的真实四单位交付，然后依次一本→二本→萨满法术→三本→混沌球；二三本篇分别扩充目录为4/8/8及4/8/11。不为实现全批次提前引入占位单位。

实现中核实的局部框架缺口：总部演出默认将所有源帧套用目标模板的宽高比；新阶段原画和4×2源格并非都为方形，会拉伸建筑并造成端点跳变。沿用既有FrameAnimationFrame，不增加数据格式：CrownBoardController按SourceUv与纹理真实像素计算帧宽高比及路面裁切坐标；CrownHeadquartersAssets以真实世界尺寸登记中间帧，首尾直接引用已批准的静态建筑Sprite。旧方形帧/方形模板公式结果保持原值。代码审查与HQ-T2同时覆盖真实端点、比例及旧总部回归。

第1轮代码审查发现两个旧二阵营展示fallback，成立并在既有入口修正：CrownCommanderPresentation明确HasCommander与空展示，不把未定义人物的阵营映射到共和国；Board不显示该阵营指挥官开场/能力条。CrownTechnologyRules.HasCatalog按实际配置判定；Board科技按钮和悬停入口、TechnologyController.Open/OnShow/Refresh共同处理无目录状态，Buildings未知阵营返回空而非共和国类别。大本营按钮保持独立于科技目录的可操作性。没有新增哥布林英雄或占位科技。HQ-F1与旧功能回归补充：哥布林无指挥官条/科技目录，两人类阵营原人物和四科技类别可达，大本营升级不受无科技影响。

唯一独立审查来自goblin_faction_plan_review，原结论不通过。已核实并修正：死亡12帧及352总帧、所有真实条件Task、正式菜单入口、Spawn准确方法与地图Units/Guards边界、投射物最终键Crown_GOB_JAV_Projectile及源/运行路径与导入表、脱手/飞行/重新取矛连续性。主代理对照CrownAnimationData.Validate、CrownAnimationRules.Select、CrownStages.InitializeConfiguredUnits/Spawn、现有manifest.projectiles消费代码和修订Plan逐项自核：成立意见均有确定落点，不存在未解决的需求或框架硬阻塞，可进入步骤c。原审查记录保留Temp，不发起第二次同类Plan审查。

2026-10-25首次验收后进入修正趟次1：哥布林旗帜profile绿色阈值由(.035,.14)改为(-.04,.015)，保留蓝色差门槛与旧profile隔离；四单位正式布局MapOffset.y统一下移22地图像素（地面3→-19，蝙蝠飞行根点26→4、死亡接地点3→-19），投矛两LaunchOffset同步由(13,30)/(23,28)改为(13,8)/(23,6)。不改变身体Scale、姿势像素或共同画布。修正已有落盘，需round-3独立复审及主代理重验ART-02、ART-04和受影响的染色、全336帧接地/衔接及投射物。

### 7.4 当前制作入口与本次续跑边界

2026-10-25本次仅处理阵营篇与一本篇；其余篇不在本次实施范围。期间项目已完成动画精度迁移与旧生成脚本清理，前文manifest、CrownAdditionalAnimationAssets/CrownAnimationAssets/CrownFrameBakeAssets及Resources/Editor制作目录描述仅保留为历史制作证据，不能再次执行。当前动画参数唯一来源是正式CrownAnimationData.asset，布局唯一来源是CrownPresentationData.asset，通过Unity Editor序列化维护；图片完整源在ArtSources/Animations/Originals，导入和运行路径分别使用CrownAnimationResolutionAssets.ImportSprite/RuntimePath，动画路径使用该类AssetPath。禁止恢复旧生成器或以历史JSON覆盖正式资产。本次复审、验收、现状文档均以当前原生资产为准，正式Review记录该变化和回归证据。

### 7.5 修正趟次2：单帧颜色与握点

修正趟次1的所属色和共同地面基线实际复验通过，但新运行预览确认BOY Move F1～7比Idle/F8偏橙，JAV轻攻击F4手掌已放开而矛仍在头上。按用户要求使用内置image_gen对这8张完整源图分别重绘，BOY只修木材/衣料/皮肤色调，JAV F4只修发射前托握关系（首张候选残留额外手掌，弃用，第二张局部删去后才可导入）。沿每张原图完整画布尺寸导入，不裁边或按包围盒归一化；不改原帧Scale/Offset、布局、时长和ImpactFrame=4。源/运行替换前保存快照，经ImportSprite捕获完整源后按现有精度导出器更新派生图、manifest和索引，复查两外观全部18段及受影响循环/动作衔接。仅本趟一次round-4独立复审后正式重验，主干仍不通过则按流程终态，不自动增加第三趟。

同一修正趟次2的开发预览进一步确认F8仍有尾首色差，追加F8单帧重绘，实际总计9张。新完整帧虽保留原作者画布，但主体略有缩小、足底登记略变；因此上段“不改Scale/Offset”修订为：Boy Move全段按Idle头部/躯干/裸足骨段使用同一共同Scale（原0.9552396整体乘1.05），各帧只按真实支撑足底登记Y偏移，不改变x、GroundMotion、时序、事件、布局或其他动作。该登记是重绘后的导入修正，不按武器/全图包围盒逐帧缩放，不建立单位专属生成器；直接经Unity SerializedObject维护唯一正式Move.asset，保留修改前原生资产及地标表，round-4一并审查。
