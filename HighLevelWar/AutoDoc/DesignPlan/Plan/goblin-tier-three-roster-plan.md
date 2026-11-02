# 哥布林三本兵种实施 Plan

> 2026-10-25验收收尾：用户本次明确指定“仅功能验收（不进游戏）”，覆盖原7.4流程log规划。既有a～d沿用，主代理完成F-ECO、F-COMBAT、F-BOARD、A-ASSET、F-REGRESSION，ART-01～05/FUNC-01～06及关键回归通过；正式Review为`AutoDoc/DesignPlan/Review/goblin-tier-three-roster-review.md`，状态Completed。当前全模型目录校验成功。混沌主动尚未实现，独立文档保持Todo；本篇Chaos动作不代表技能已实现。本轮无生产代码/CSV/资源参数修改，无新代码复审或产品修正回路，Git提交/推送不适用。下方正式场景操作规划保留为原历史方案，本轮没有执行。

## 1. 需求明确

### 1.1 需求对齐

来源：`AutoDoc/DesignPlan/2026.10.24/goblin-tier-three-roster.md`。2026-10-25用户明确选择“按此方案实施三本与混沌，补必要共用能力”，确认调查记录中的规则方案；二本单位、萨满法术不在本篇实施范围。

1. 大王寨开放重装野猪骑士GOB-ABR、食人魔战士GOB-OGW、大祭司GOB-HPR；数值严格按4.1表，未列资源0、三本生产1回合。低阶已存在单位不转职、不改属性。
2. 骑兵与祭司1×1，近战射程1；骑兵沿现有骑兵标签、不附加Beast。食人魔战士2×2、Large身份，移动5；摔跤手对正式大型目标获得1层统一优势，包含合法反击；防守不周仅对本单位真实反击，在其他修正后减伤50%，逐击一次、向下取整、沿统一最低伤害1。
3. 大祭司单目标射程2魔法闪电10～18；20SP入场，每己方回合恢复5封顶20。混沌主动本身在下一篇接入，本篇不继承萨满法术或以普攻替代混沌。
4. 完成三单位立绘、头像、所属色、全动作与选中布局；哥布林身体为普通成年人类2/3，骑手按身体地标独立于猪测量；食人魔不套此缩放。
5. 原6.1采用流程log验收，美术由主代理检视实际资产编排。本篇ART-01～05、FUNC-01～06分类覆盖。调查初期二本尚未接入；开发期间其他会话已接入GOB-ARM/BOAR/OGR/SHM。本篇不修改其内容，FUNC-02按当前实际二本配置建立旧部队前置；ART-01/03复用正文指定原画与现有资源作对照，不替代二本自身验收。

## 2. 数据部分

### 2.1 涉及到的数据概览

静态内容沿DataApi现有单位、攻击、技能、模型、阵营CSV与CrownAnimationData/CrownPresentationData。状态仍由CrownBattleComponent下CrownBattleState/单位状态持有，不建立第二套战斗状态。

| 既有配置 | 新增行/调整 |
| --- | --- |
| CrownUnitCsvData.csv | GOB-ABR：HP30/Armor3/Move5/Food180/Gold0/Supply4；GOB-OGW：110/4/5/0/250/12、2×2、Large；GOB-HPR：25/0/4/0/100/5、SP20/5/20；各自独立攻击/模型/头像 |
| CrownAttackCsvData.csv | GOB-ABR-PRIMARY物理14～22、GOB-OGW-PRIMARY物理24～50，均射程1；GOB-HPR-PRIMARY魔法10～18射程2、单目标1击，复用魔法攻击构建Task |
| CrownSkillCsvData.csv | goblin-wrestler、goblin-poor-defense：天生Passive，分别复用CrownPassiveAttributes的RollRules与Changes；不配主动范围、SP或行动 |
| CrownUnitModelCsvData.csv | 三条Priority=0默认模型与Idle/Move/Primary/Hit/Death动作组；祭司施法动作另留清楚的正式请求组，由下一篇使用 |
| CrownFactionCsvData.csv | Goblin名册追加三本三单位；保留其他会话已加入的二本行，不新增占位 |
| Loc_zh_CN.csv / Loc_en_US.csv | 单位/攻击/技能名称、定位、被动描述与通用反击修正因素文本 |

### 2.2 原有数据类新增字段

| 类型 | 改动与兼容 |
| --- | --- |
| ECrownAttribute / ICrownUnitStats / CrownUnitStats / CrownUnitCsvData | 追加CounterDamageReduction属性，默认0，公开统计接口只读、CSV基础单位返回0，由已有技能属性来源配置50。重置、克隆、观察/AI快照均需保留；补齐CrownAttributeRules.FinalValue及AttributeName/AttributeNames通用读取和名称，不新增每单位专用布尔字段 |
| CrownUnitStartupData | 新增Sp=-1通用初始SP输入，-1保持CSV InitialSp，非负覆写且不超过实际SpMax；由正式CrownStages.InitializeConfiguredUnits消费，沿原Startup快照及重启恢复，不在Play后直接写Component。用来在无混沌主动的本篇建立SP0/19/20验收前置 |

## 3. 游戏逻辑部分

### 3.1 涉及到的游戏逻辑概览

招募和移动沿CrownEconomyRules/CrownBoardRules及CrownUnitFootprint；攻击和反击沿CrownCombatRules与CrownAttackData.Process。防守不周补充的是统一反击修正能力，按单位属性生效，不能按单位ID判断。大型优势通过CrownPassiveAttributes声明，不新增Task节点或图。

### 3.2 原有逻辑类改动

| 类 | 改动方向 |
| --- | --- |
| CrownCombatRules | 增加共享反击最终伤害修正；AppendPreviewStrikes调用既有ExpectedDamage，传入同一反击减伤；保留优势/劣势、护甲和最低伤害规则 |
| CrownAttackData | Process在DamagePreparing后、护盾吸收前应用Counter标记和统一反击修正；DamageRoll、上下界同步反映真实结果；主动攻击不变 |
| CrownPlayerColors.SourceProfile | 三本运行帧与预览键使用既有红衣源色Profile0，沿原缓存材质和着色Shader，黄色/草绿皮肤不承担队色 |
| CrownUnitStats.CopyFrom / CrownAttributeRules.CopySnapshot | 保证属性重置/克隆、被动来源恢复、观察数据与AI所见反击伤害一致，无挂载重复；CrownAiSystem.Tactics反击成本继续消费Preview，纯主动威胁估算不无条件减半 |

不改反击资格、不加次数、冲锋、践踏、摔倒和控制。CrownStages正式启动输入消费Sp覆写并验证上限；未填仍沿原初始SP，重启保留原输入。必要框架能力已获策划案实施流程授权，最终Review记录API影响、默认值兼容与预览/实结算/旧单位/重启回归。

## 4. UI部分

### 4.1 涉及到的UI部分概览

复用已有招募条目、兵种信息、技能图标、SP区和CrownUnit战场表现；三本行进入现有Tier分组。没有新增页面、控件、静态层级或UiScene，因此不创建或手写UiSceneAsset。被动图标只悬停，不可施放；两被动同时显示。2×2沿现有完整占地选择/布局，不在Controller拼装第二套选中框。

## 5. 美术部分

### 5.1 涉及到的美术表现概览

本次使用imagegen内置工具制作参考一致的真实姿态序列，正式配置由Unity MCP序列化。以本外观Idle首帧为基准，统一画布、人物尺度、地面锚点；全部帧和每对相邻帧检查颜色、体型、服装纹样/破口、肢体比例、握点、武器直轴、关节/重心，含循环与Idle衔接，发现问题单帧重绘并复查。

### 5.2 美术资产完整性检查

| 资产组 | 用途 | 候选与路径 | 复用结论与依据 | 缺失/处理 |
| --- | --- | --- | --- | --- |
| 三单位主体 | 战场与动作基准 | 策划正文3张原画，路径见调查记录；实际已查看 | 原画可作制作参考，不能冒充动画 | 新制完整动作、头像、预览并导入 |
| 三单位正式模型/动画 | 全部使用状态 | 调查时只有一本，其他会话随后接入二本；均没有本篇三本外观 | 无可直接复用的三本同身份动画 | 新增GOB-ABR/OGW/HPR正式资产 |
| 2×2选中与队色 | 巨型交互、归属 | CrownUnit.prefab及现有占地渲染、Crown_UnitDye.mat | 直接复用框架，衣物承担队色 | 检查黄色皮肤不被队色污染，必要时修正既有配置 |
| 普攻闪电 | 单目标发射与命中 | 现有法师Crown_Arcane_Projectile实际为橙色火焰法球 | 投射物不能复用；不使用链状/混沌素材 | 新制Assets/Resources/Crown/Art/Skills/Crown_Goblin_Lightning.png，正式ActionSettings.ProjectileKey=Crown_Goblin_Lightning；Impact可沿既有命中反馈单独复用 |
| 被动图标 | 两被动信息 | Assets/Resources/Crown/Art/Skills现有图标系统 | 沿既有风格，语义不同需新图 | 新制摔跤手、防守不周独立图标 |

### 5.3 新增美术资产

| 资产组 | 类型/用途 | 规格与预期路径 |
| --- | --- | --- |
| 三单位动作 | PNG原图/运行帧 | ArtSources/Animations/Originals/Crown/Art/Units/Additional/{visual}/ 与 Assets/Resources/Crown/Art/Units/Additional/{visual}/；同一外观共同画布；Idle、Move、Primary轻/重、Hit轻/重、Death三套，祭司另有施法动作；受击8帧，死亡12～20帧，攻击至少8帧，动作与事件有独立分段剧本 |
| 正式动画 | CrownAnimationData | Assets/Resources/Crown/Data/Animations/CrownAnimation_GOB_*.asset，直接维护候选/帧键/时序/Scale/Offset/事件/ActionSettings，不新增单位专属参数生成脚本 |
| 布局与预览 | 现有SO/PNG | 在CrownPresentationData.Units追加正式布局，地图最大缩放按CrownMapZoom；CrownUnitPreviewAssets.Build逐外观生成预览 |
| 被动图标 | 方形PNG | Assets/Resources/Crown/Art/Skills/Crown_Skill_Goblin_Wrestler.png与Crown_Skill_Goblin_PoorDefense.png；不透明深海军蓝铺满背景、无烘焙边框/文字；双语说明与真实被动对应 |
| 单束闪电 | 透明PNG投射物 | Assets/Resources/Crown/Art/Skills/Crown_Goblin_Lightning.png，横向单束电弧，完整不裁切、无链状分叉目标/实体内核；由大祭司两套Primary正式ActionSettings引用 |

原图以通用CrownAnimationResolutionAssets.ImportSprite捕获，按Plan/Start(false)/Continue/ConfigureImports/VerifyImports/Finish现有流程导出，保留完整透明画布和原有已登记资产hash，不手写manifest或资源索引。通用CrownSpriteSheetAssets/CrownSpriteAtlasComponents只处理像素分割和Importer；CrownAnimationReviewAssets只用生产Controller/FrameAt做时间推进与同尺度预览，不写作者参数；不以整幅平移代替动作，不逐帧包围盒归一缩放。直接通过Unity MCP维护正式asset并Validate，不手写YAML或.meta。

## 6. GameStage部分

### 6.1 原有LateLoadItem改动

| 项 | 所属既有Stage | 改动与注册 |
| --- | --- | --- |
| CrownStages.InitializeBattle | CrownBattleStage，由CreateBattleStage注册为LateLoadItem | InitializeConfiguredUnits消费CrownUnitStartupData.Sp、校验实际SpMax并调用正式AddUnit；不新增Stage、不新增注册或重复初始化 |

Editor入口使用既有CrownBattleStageEntryAsset类型，在Assets/Resources/Editor/创建其缺失资产；Startup快照仍由正式Group入口和InitializeBattle一次性消费。

## 7. 实现顺序建议

### 7.1 实现顺序与Todo

1. 配置数据：追加通用反击属性及其重置/复制契约、CrownUnitStartupData.Sp强类型输入，维护单位/攻击/被动/模型/名册/双语配置；独立图标与动画尚未接入前不宣称可发布。
2. Utils与既有规则：统一真实反击最终修正与预览、观察/AI消费，复用CrownPassiveAttributes声明优势/减伤；InitializeBattle既有LateLoadItem消费Sp初始输入；编译并验证实际入口。
3. UI数据接入：复核已有招募/信息/技能/SP与2×2布局对新增数据的消费；没有新增页面或导出资产。
4. 美术资产：先写剧本与基准，再制作全动作及图标；逐帧/逐邻对检查并单帧重绘；Unity MCP维护正式动画与布局，经既有导入/精度/索引/预览流程保存，统一尺度与播放复查。
5. 文档与静态检查：按edit-unit的九章结构生成AutoDoc/Project/Units/goblin三单位现状文档及直接相关美术/程序现状；未接入混沌不写成已实现。
6. 独立代码审查：实际代码/配置/资源接入按专用reviewer审查，初始至多两轮，主代理处理成立意见。
7. 正式验收与Review：按7.2～7.4执行，经现有GameStageWindow.CreateEntryAsset创建缺失的CrownBattleStageEntry.asset（存在则复用），同一入口改参数，不新增项目Launcher；失败依父流程最多两趟修正/每趟一次代码复审/重新验收；主干通过后才Completed。无Git仓库时提交推送不适用，不初始化。结束关闭本篇审查代理。

Todo与以上顺序一一对应：配置数据→Utils与既有规则→UI数据接入→美术资产→文档与静态检查→独立代码审查→正式验收与Review。

### 7.2 美术资产验收覆盖

全部为主干；检视实际原图、正式动画/布局、Prefab消费引用和统一尺度编排及真实播放，文件存在不能作为通过证据。

| 编号 | 美术case | 资产与编排检查 |
| --- | --- | --- |
| ART-01 | A-RIDER | GOB-ABR全部动画、头像/招募预览；比对正文二本参考的升级装备，赤脚/无镫/鞍/单铁片/破条圆盾/侧刀，盾背握持自然、刀尖直切；全帧服装/身体/坐骑连续 |
| ART-02 | A-OGRE | GOB-OGW全部动作、黄色肤色与衣物队色、直轴尖刺棒、2×2选中组合及地面锚点；不缩为普通体型；关联F-FOOTPRINT |
| ART-03 | A-PRIEST | GOB-HPR待机/普攻/施法/受击/死亡/头像；羽饰、双手同杖、直轴、赤脚；对照萨满参考，不能改成佝偻抵地姿态 |
| ART-04 | A-INFO | 三本招募预览、属性/被动/技能图标、SP与普通单束闪电/命中编排；两被动并存、普攻非链状非混沌；关联F-COMBAT/F-SP |
| ART-05 | A-SCALE | 人类参照与骑手/祭司同地面身体地标图、正式Scale/Offset/布局结果；排除装备/坐骑，不按画布总高量2/3；食人魔不缩小 |

### 7.3 程序功能验收覆盖

全部为主干；旧二本前置使用其他会话当前已接入的真实配置，不扩展其实现范围。

| 编号 | 功能case | 正式功能落点与行为验证 |
| --- | --- | --- |
| FUNC-01 | F-RECRUIT | CrownEconomyRules/名册；村庄锁定、升三本招募三单位，检查资源/人口4/12/5/属性/1回合生产 |
| FUNC-02 | F-REGRESSION | 升级前后已有四个一本、其他阵营二本原身份/属性/数量不变、低阶目录仍在；使用当前实际二本前置 |
| FUNC-03 | F-FOOTPRINT | 2×2食人魔战士在窄道、边缘、可容纳通路移动；同次真实范围攻击覆盖多格仅一击，不缩格或越界 |
| FUNC-04 | F-COMBAT | 大型与普通目标当前标签/身份不同；攻击/换目标/合法反击检查优势因子与掷值，不加控制或固定伤害 |
| FUNC-05 | F-SP | 大祭司射程2内外普攻、伤害10～18魔法/单目标；消费SP后推进己方/敌方回合，己方+5封顶20；未拥有萨满/混沌主动 |
| FUNC-06 | F-COUNTER | 食人魔战士两被动并存；主动不减半、合法反击50%、20→10/10→5及奇数/最低值、逐击一次，预览/实结算一致，不增加反击资格或SP消耗 |

### 7.4 验收趟次与证据

先确认a～d完成并建立入口参数/新日志隔离位置，再执行：预计3趟，现有CrownBattleStageEntryAsset只有类型、尚无资产；通过GameStageWindow.CreateEntryAsset(typeof(CrownBattleStageEntryAsset))创建Assets/Resources/Editor/CrownBattleStageEntry.asset，存在则复用。按每趟设置Startup.MapId、Players各自Faction/Control/Team/资源/BuildingTier/Units、Seed、Fog=false、AiEnabled=false、SpawnMapUnits=false，以GameStageEntryLauncher.Start进入正式战斗StageGroup。每名初始单位的坐标、HP/Shield与Sp来自CrownUnitStartupData，SP前置使用新增通用Sp输入，不添加假技能或在Play后写状态。共享场景可合并操作，但ART与FUNC case单独判定。

| 趟次 | 场景与操作顺序 | 功能映射 | 美术映射与证据 |
| --- | --- | --- | --- |
| T3-RECRUIT | 哥布林村庄→升级大王寨→逐个生产→检查既有低阶与三本信息 | F-RECRUIT/F-REGRESSION → FUNC-01/02 | A-RIDER/A-INFO → ART-01/04；本次隔离flow-log及编排记录 |
| T3-COMBAT | 正式测试地图：2×2通路/边缘→真实范围命中→大型/普通目标→主动/反击/多击对照 | F-FOOTPRINT/F-COMBAT/F-COUNTER → FUNC-03/04/06 | A-OGRE → ART-02；记录输入、掷值、修正、命中与HP差 |
| T3-PRIEST | 大祭司普通射程边界、SP恢复回合；三外观正式播放与统一尺度/队色编排 | F-SP → FUNC-05 | A-PRIEST/A-INFO/A-SCALE → ART-03/04/05；原图/导入参数/统一尺度预览/整段播放分开记录 |

日志保存AutoDoc/Temp/goblin-tier-three-roster-<trip>-flow-log.md；不要求游戏截图，不补拍无关图片。验收只用最小一次性脚本调用正式玩家动作入口；验收结束删除专用脚本及测试附属文件，.meta交Unity管理。正式Review摘录自足证据，不依赖Temp长期存在。
