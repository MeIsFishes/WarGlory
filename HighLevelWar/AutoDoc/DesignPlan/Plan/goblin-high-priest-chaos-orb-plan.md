# 混沌之球实施 Plan

## 1. 需求明确

### 1.1 需求对齐

用户指定本篇并要求逻辑验收，本次以“仅功能验收，不进游戏”覆盖第6.1节流程log方式；美术仍由主代理检查资产编排。唯一前置三本已Completed，其他兵种和萨满法术不改。2026-10-25制定Plan前Todo切为In Progress。

1. GOB-HPR天生主动`goblin-chaos-orb`：20SP、占主行动，射程5正交格，可见有效地图格均可选，允许先移动；施法后不能再移动/普攻。取消与非法不扣费、不消耗行动，沿统一技能入口处理。
2. 同格一球，归属首次施放玩家；仅同玩家、创建者之外的其他持该技能单位可注入，最多4次。注入仍消耗20SP和主行动，不限制同一个非创建者跨回合重复贡献。盟友/敌方不能同格创建或注入。创建者死亡不取消已有球。
3. 创建时记录固定所属玩家到期OwnTurn=当前+2，注入不改变期限；所属回合开始、操作机会前结算，其他玩家回合不扣数。到期球按创建ID顺序结算。
4. 基础8伤害/4治疗，每注入+2/+1，0～4范围5/5/9/9/13。范围阶段配置为0:Diamond:1、2:Square:1、4:Diamond:2；中心计入，图外裁切。按爆炸时实际站位，敌方存活战斗单位受固定魔法技能伤害，同玩家受治疗；非同玩家盟友/中立/建筑不作用。地空同样，多格每球仅一次；满血不溢出、死亡不复活。
5. 球不创建单位、不占格、不阻挡，不添加普攻/推动/驱散入口；玩家退出移除所属球，战斗结束/Stage回收清理。存档克隆保留球、强度、期限与创建顺序。
6. 三档无实体核的流动紫色球，悬停/确认中的五个注入计数与两档倒计时（用户本轮明确取消球体上方常驻文字）、创建/注入/等待/爆炸/结束皆有反馈。每个有效范围格一滴普通水：同玩家绿、敌紫、空/不作用对象淡紫；液滴从中心散开下落、近地摊薄融入，无持续水洼。数量不按单位数变化，多格仍仅一组伤害/治疗数字。
7. 规则补齐采用此前三本续作记录中已确认的整体方案及本案建议口径，收敛为上述唯一方案；不新增盟友共享注入、立即引爆或AI专用人格。

### 1.2 美术资产验收覆盖

全部主干，检查真实资源/正式Prefab/Controller消费关系，不以文件存在或功能结论代替品质。

| 编号 | case | 资产与编排检视 |
| --- | --- | --- |
| ART-01 | A-ORB | 三张策划球体原画复制为正式Skills资源，动态AreaEffect条目消费对应档；悬停/确认中的注入0～4与剩余2/1文字、透明中心流动能量和层次 |
| ART-02 | A-RANGE | 既有CellHint条目显示当前范围与注入新增范围，十字/3×3/菱形及角落裁切；同时保留中心定位，关联F-LEVEL/F-EDGE |
| ART-03 | A-STATES | HPR现有Chaos动作+新图标+AreaEffect条目，创建缩放/注入能量传入、球体轻流动、爆炸每格水滴下落摊薄/结束移除；实际时间采样检查五状态 |
| ART-04 | A-FEEDBACK | 绿紫水滴和既有HP反馈、只读Summary、满注入/归属/创建者/SP/非法提示；地空与2×2只一份结果数值 |
| ART-05 | A-DROPS | 同一中性透明普通水滴图在Controller着色绿/紫，非发光、少高光；每个有效格一个独立复用条目，5/9/13滴与图边，无额外碎滴或持续地面 |

### 1.3 程序功能验收覆盖

全部主干，每个case有直接生产入口的输入与可判定输出。

| 编号 | case | 验证落点 |
| --- | --- | --- |
| FUNC-01 | F-CAST | SkillRules.Error/Execute；20/19SP、距离5/6、取消、未拥有/行动已用、非法格，前后状态无非法副作用 |
| FUNC-02 | F-LEVEL | 5名实际HPR依次创建/注入，0～4数值、5/5/9/9/13格；Preview只读且与执行一致 |
| FUNC-03 | F-REJECT | 第5次、创建者本人、敌/盟友同格拒绝，SP/行动/球数不变 |
| FUNC-04 | F-TURN | BeginTurn两次所属回合到期、敌方回合不变、注入不延期；非目标回合恢复旧SP规则 |
| FUNC-05 | F-IMPACT | 到期前移动圈内外，按最终站位/归属敌伤我疗、满血封顶、普通护盾及魔法减免 |
| FUNC-06 | F-UNIQUE | 2×2覆盖多格一次伤害/治疗，地空、盟友、中立、建筑排除、死亡不复活 |
| FUNC-07 | F-EDGE | 中心、边缘、角落三档实际格集合，不补面积或绕图 |
| FUNC-08 | F-LIFETIME | 创建者被正式攻击击杀后仍爆，多球同回合按ID顺序；序列化克隆独立、连续球不能复活死者 |
| FUNC-09 | F-CLEAN | 球格可移动/停留；Retire/EndBattle/Component回收清理，无后续补爆 |

## 2. 数据部分

### 2.1 涉及到的数据概览

静态唯一参数来自技能EffectBlackboard；同一技能的只读查询显式解析该黑板，不继承范围阶段残留。权威运行状态挂现有CrownBattleState，UI读取表现知识快照，不另建权威状态。

### 2.2 新增数据列表

CrownDelayedAreaState/Spec及Stage、Drop为可序列化BattleState子数据，字段分别承载球身份/期限/注入、捕获配置、阶段形状/资源、逐格效果色；不新建Component/CSV/SO，均无独立加载生命周期。

### 2.3 原有数据类新增字段

| 类/配置 | 改动与兼容 |
| --- | --- |
| CrownBattleState | DelayedAreas列表及NextAreaId，默认空/1，旧存档兼容。条目保存ID、SkillId、Owner、CreatorId、Cell、Created/ReadyOwnTurn、Injections及捕获规格，不持有单位引用 |
| CrownBattleEvent | 可空Area快照及Area事件类型/落点色信息，旧事件默认空；知识快照复制区域列表，回池清空 |
| CrownSkillCsvData.csv | 新主动Other，CastCellTask=CrownSkillDelayedAreaCells、EffectTask=CrownSkillDelayedArea，20SP/UsesAttackAction，AnimationGroup=Chaos；数值/阶段/球与水滴键在EffectBlackboard |
| CrownUnitCsvData.csv | GOB-HPR.SkillIds追加唯一技能ID，保留全部原有属性 |
| Localization | 双语技能、参数化描述和归属/满阶/倒计时/确认/状态提示，不硬编码可调数值 |

新可序列化CrownDelayedAreaState/Spec为BattleState子数据，不新建Component、CSV类型或SO。Spec捕获参数使创建者死亡和保存恢复不依赖活动单位；配置校验拒绝非法阶段、负数或溢出。

## 3. 游戏逻辑部分

### 3.1 涉及到的游戏逻辑概览

SkillRules→同步Task登记/增强区域→BeginTurn到期→现有伤害/护盾/死亡及治疗公共规则→事件知识快照→Board表现。复用统一行动与SP；跨回合不保留Task Context。

### 3.2 原有逻辑改动

| 类 | 改动 |
| --- | --- |
| CrownEconomyRules.BeginTurn | OwnTurn递增后、获得操作前调用区域到期结算；不以全玩家回合递减 |
| CrownActionRules.Retire / CrownTechnologyEffects.EndBattle / CrownBattleComponent回收 | 同步清理所属/全部区域，清理不爆炸 |
| CrownCombatRules / CrownHealingRules | 补共享固定区域效果入口，复用DamageFromStats、IncomingDamageListeners、DamagePreparing/Completed、TemporaryShield.Absorb、PendingAttackDeaths与统一死亡结算；治疗复用ReceivedHealing和生命封顶。允许创建者不存在，以保存ID/Owner归因，避免伪造单位或普通攻击继承 |
| CrownPresentation.KnowledgeFrame | 复制区域快照与清理；区域事件有时长/效果时点，跳过不重复结算，不用权威终态提前展示尚未发生的区域变化 |

### 3.3 Task桥接与查询隔离

CrownSkillRules.QueryCells增加可选validateCell=true，TaskContextCrownSkill增加CheckTargetCell输入并回池重置。AvailabilityProblem、IsInstant、MaximumRange以false查询全局资格，不被unit.Cell上的归属/创建者/满注入拒绝污染；Error/Execute与实际目标预览仍true，且Commit再次重验。正式回归覆盖“脚下有自己不能注入的球，但仍可选其他格创建”。

Task checker已依据正式Task文档确认现有节点/职责匹配字段扩展不能承担该状态，新增通用TaskOnceCrownDelayedArea，仅Mode=Preview/Commit字段。两张单入口同步行为树：Cells为Root→Sequence→既有SkillCells→DelayedAreaPreview；Effect为Root→DelayedAreaCommit。节点只桥接业务规则；.task.setting经项目ConvertTaskSetting.bat生成json/editor.json，不手写导出。

## 4. UI部分

### 4.1 涉及到的UI部分概览

在既有CrownBoard增加动态区域条目列表，不新增页面或UiScene，不运行时拼静态层级。现有Battle UI编辑场景、CrownBoardUiBuilder、Resources/UI/CrownBoard.prefab与Stage映射保持一致；Prefab内部引用由Builder生成，必要时按既有Exporter重导出场景。

### 4.2 新增Ui条目

| View | 主要控件 |
| --- | --- |
| CrownAreaEffectView | 单个非射线Sprite（无球上文字）；Board原有HoverCell/CellInfo格子信息显示剩余回合/注入/伤害/治疗，并绘制实际范围，离开清除；所有静态层级由CrownAreaEffectUiBuilder.Build创建 |

| Controller | Model与响应 |
| --- | --- |
| CrownAreaEffectController | Board传入快照/落点/阶段与时间，仅显示球、注入光流或普通水滴，沿UiList池化；隐藏/关闭清引用 |

### 4.3 原有UI改动

| View/Builder | 改动 |
| --- | --- |
| CrownBoardView / CrownBoardUiBuilder | 新AreaEffects手动布局UiList，位于既有OverlayLayer，单体/每格水滴皆由同一可复用条目表现；Builder保持其他控件 |

| Controller | 改动 |
| --- | --- |
| CrownBoardController及Interaction | 渲染当前可见区域、5/9/13落点及逐格色；EffectBlackboard的AreaStages声明识别通用延迟区域技能，为Other增加独立确认路径，不使用PreviewTargetTask或Chain。确认快照包含Revision/格子/球ID/注入/期限/SP/行动，确认前重验，变化先刷新确认，不自动施放；取消沿现有pending清理。目标固定格子、不跟随格上单位。范围预览区分当前与新增格；普通悬停球显示Summary与实际范围，仅处理可见格。事件消费来自表现快照，不泄露不可见对象 |

## 5. 美术部分

### 5.1 涉及到的美术表现概览

保留现有HPR完整Chaos动作，单球图通过轻微旋转/缩放/Alpha表现能量流动，水滴真实散开/下落/近地摊薄融入，不把普通闪电当球或水滴。图标遵循既有深海军蓝能力图风格。

### 5.2 美术资产完整性检查

| 资产 | 现有候选 | 结论/处理 |
| --- | --- | --- |
| 三档球体 | 本篇media内stage-one/three/five透明原画 | 实际打开检视后复制成独立正式Skills资源，按累计1/3/5档，不重画合适资产 |
| 水滴 | 本篇5/9/13混合绿紫分散原画 | 仅作参考，整体图无法逐格适配实际阵营/边缘；新增单个中性半透明普通水滴，运行时着绿/紫，避免截出背景或复制整张图 |
| 技能图标 | 现有技能图只能风格参照 | imagegen生成紫色能量球施放图，海军蓝铺满、无文字/第二框 |
| 状态/数字/格线 | 现有字体/CellHint/HP反馈 | 直接复用，不新增字体/音效；现有HPR施法28资产中的Chaos动作复用，不更改角色动作参数 |

### 5.3 新增美术资产

`Assets/Resources/Crown/Art/Skills/Crown_ChaosOrb_1/3/5.png`、`Crown_Chaos_Droplet.png`及`Crown_Skill_ChaosOrb.png`。透明球/滴保留完整主体，能力图不透明海军蓝。使用现有公开ImportSprite/导入流程和资源索引；Unity资产由MCP生成/保存，不手写.meta/asset。原图保留ArtSources，正式动画参数不新建专用生成器。

## 6. Utils新增函数

CrownDelayedAreaRules提供规格解析、At/Cells/Preview/Commit/OwnTurnStarted/Clear及只读Summary，同一结果供Task、UI和验收复用。一次遍历单位并用完整足印判覆盖，天然每单位一次；临时集合池化清理。固定效果与HP反馈按既有事件链扩展Duration/Impact/Apply，不伪装成必须有存活施法者的普通攻击。

## 7. 实现顺序建议

### 7.1 实现顺序与Todo

1. [x] BattleState/Event子数据、规格与技能/单位/本地化配置，保存有界基线。
2. [x] 通用区域规则、固定效果公共入口、回合/清理/知识快照整合。
3. [x] Task节点与两张setting转换、正式文档及目录校验。
4. [x] 动态条目View/Controller/Builder、Board列表/确认/预告与事件演出接入。
5. [x] 球体复制、图标/滴制作、导入/资源索引、Builder生成Prefab与编辑场景结构检查。
6. [x] 玩家/美术/程序/单位/Task现状文档、编译与开发验证：更新AutoDoc/Design/Specific/combat-system/combat-system.md、AutoDoc/Program/Specific/combat-system/combat-system.md、AutoDoc/Art/Modules/units/units.md、AutoDoc/Art/UI/battle/battle.md、AutoDoc/Project/Units/goblin/gob-hpr.md；新增AutoDoc/Task/TaskNode/TaskOnceCrownDelayedArea.md、TaskGraph/CrownSkillDelayedArea.md，更新各自Index与TaskContextCrownSkill.md。按实际View/Controller改动同步AutoDoc/Program/UI/crown-board/crown-board.md。
7. [x] 独立代码审查（初始至多两轮），处理成立项与主代理复核。
8. [x] 主代理验收与Review，状态/清理/结束审计；非Git仓库提交/推送不适用。

### 7.2 预计验收趟次

a～d完成后主代理再登记正式准入。预计3趟，游戏场景全部不适用：C-CAST调用SkillRules.Error/Execute与规则Preview，覆盖F-CAST/LEVEL/REJECT/EDGE→FUNC-01/02/03/07；C-TURN调用BeginTurn与正式伤害/移动/Retire/清理，覆盖F-TURN/IMPACT/UNIQUE/LIFETIME/CLEAN→FUNC-04/05/06/08/09；C-ART在Edit Mode实际条目/Board/CellHint编排及时间采样，覆盖A-ORB/RANGE/STATES/FEEDBACK/DROPS→ART-01～05。必要回归包括既有投石技能/普攻、SP、保存复制、跳过演出、迷雾和对象池。二本萨满内容排除；现有链闪的攻击关联缺口不属于本篇实现。

所有输出保存输入、预期、实际与原编号，采用最小内存脚本；不新增测试框架/永久验收程序集。验收脚本和专属附属物结束清理，.meta不操作。主干失败按父skill最多两趟产品修正/每趟一次代码复审/重验，非代码探针错误如实记录。正式Review摘录自足证据，主干通过才Completed；框架能力缺口、兼容与回归写入Review。

Plan审查处理：唯一独立审查发现4项均接受。查询用途显式隔离、Other独立确认/重验/取消、确定悬停查看入口和迷雾限制、结构/文档落点分别按以上内容修正。仅改Prefab内部字段，UiScene Group/PrefabPath/DefaultShow/Position/Scale/Pivot不变时保留既有导出；需重导出时只从既有Battle UI编辑场景的Exporter执行，禁止手改Asset。主代理结合原代码自核：全局查询不取目标拒绝，Other不触发Chain契约，悬停信息不依赖施法，结构编号连续；没有剩余实施硬阻塞。

用户追加约束：球体上方不显示剩余回合或注入数；仅悬停说明/施法确认保留数值。建筑排除采用新增通用Building标签，当前瞭望塔配置标记；不把IsSummon等同建筑，未来移动召唤单位可正常作用。区域日志可见性按可见格/已知受击目标，不依赖创建者存活。
