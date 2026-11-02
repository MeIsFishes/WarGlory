# 哥布林一本兵种实施 Plan

> 2026-10-25验收收尾：用户本次指定“仅功能验收（不进游戏）”，替代下方原流程log规划。既有a～d沿用；主代理已完成F-ECO、F-COMBAT、F-BOARD、A-ASSET及F-REGRESSION直接功能调用，ART-01～04、FUNC-01～05及关键回归通过，正式Review为`AutoDoc/DesignPlan/Review/goblin-tier-one-roster-review.md`，状态Completed。全目录模型校验已通过，先前GOB-ARM前置阻塞不再存在。本轮不修改生产代码或资源参数；下方旧阻塞和游戏内趟次保留为历史，未在本轮进入游戏。Git未接入，提交/推送不适用。

2026-10-25恢复状态：a～d完成，唯一Plan review及code round1通过；T1-ART全部通过，T1-F3B仅功能验收通过。07:31:51Z正式Menu入口被其他会话GOB-ABR缺布局阻挡；10:05:59Z该布局已存在，但10:06:22Z再次经Launcher启动后，实际全目录校验报`Missing configured animation group: GOB-ARM / Hit`，frontEndExists=False。GOB-ARM仅有Idle原生动画，不能靠刷新索引恢复。后续实际招募/战斗未判通过。没有本篇新修正差异，未重复审查或消耗本篇两趟修正回路。具体剩余合法输入和操作见`AutoDoc/Temp/goblin-tier-one-pending-acceptance-inputs.md`，保持In Progress，待正式目录完整后续f。

## 1. 需求明确

### 1.1 需求对齐

1. 输入为`2026.10.24/goblin-tier-one-roster.md`，2026-10-25由Todo切In Progress。阵营基础篇Completed、独立审查已关闭；已有四单位、模型、攻击、36段336帧和正式单位文档，沿用其可追溯最终状态，不重复实现或制作。
2. 四者属性/食金费用/补给均按4.1：小子15HP/1甲/5～10/移动4/55食，长矛手15/0/5～10/4/55食，掷矛兵12/0/4～8/4/55食，蝙蝠12/0/4～12/5/30金；未列资源0，补给各2。现有统一0回合招募/订单限制、物理结算、近战1、投矛2、不同目标条目相加/同条目一次，沿用之前用户确认与已实现口径。蝙蝠Flying|Beast，三地面外观/方圆木条盾/赤脚破衣与自然身体2/3保持。
3. 新增天生被动`goblin-bat-ambush`（突袭）：每次独立击及反击结算前，目标当前HP严格低于最大HP的50%时增加一层优势；精确半血不触发，本次伤害跨线不追溯。优势沿现有掷两次取高并与劣势相抵；不改全局伤害/反击/飞行规则，不永久标记目标。
4. 复用CrownPassiveAttributes一次性参数注册、技能所有权/存取/回池生命周期。现有RollRules缺生命条件，扩展通用可选阈值声明，贯通攻击构建、每击结算、预览缓存与AI可见事实；不用单位ID特判、监听反复加减优势或平行状态。
5. 第6.1主体方式为流程log验收，由主代理通过正式StageGroup实际招募、移动、攻击；双标签组合无当前真实兵种可作目标，T1-F3B独立采用流程允许的仅功能验收，直接实际规则入口验证，不伪造战场标签。美术为实际资产编排，不要求游戏截图。下列ART/FUNC及关键旧功能全部主干，分别判定。掷矛兵现有MinRange=MaxRange=2，验收按精确两格，邻格不合法。

### 1.2 美术资产验收覆盖

| 原编号 | case | 实际资产与编排检视 | 通过条件 |
| --- | --- | --- | --- |
| ART-01 | T1-A1 | 四单位Previews与Additional/GOB-BOY/SPR/JAV完整动作、模型路由、CrownUnitController；复用阵营篇全帧结果并核对当前hash，变动重新逐对检视 | 草绿皮肤、赤脚破衣、棒方盾/双手一矛无盾/过顶托握矛圆盾；全状态同源、相邻无非预期跳变 |
| ART-02 | T1-A2 | GOB-BAT九动作与布局/模型，翼根/翼指、悬空根点和死亡落点 | 无骑手，无站地替代飞行，翼形完整，九状态齐全 |
| ART-03 | T1-A3 | 实际Production四单位立绘/名称/属性编排；CrownSkillItem的突袭图标及说明；CrownCombatPreviewDisplay对9/10/11HP目标的因素列表 | 无图文错配/裁切；被动不可选，无主动SP条；只有条件成立显示突袭优势来源。关联T1-F4，分类单独判定 |
| ART-04 | T1-A4 | 当前Presentation＋三Idle/动作，和IMP-MIL同相机、脚底基线对比 | 自然身体2/3，不按透明画布或装备测量；蝙蝠不套哥布林比例 |

### 1.3 程序功能验收覆盖

| 原编号 | case | 操作与明确判据 |
| --- | --- | --- |
| FUNC-01 | T1-F1 | 正式聚落分别招募四者，记录每笔食金/补给和实际单位属性、标签/模型，无他阵营身份或重复扣费 |
| FUNC-02 | T1-F2 | 正式入口分别设置食物不足、黄金不足和补给已满，尝试生产，记录拒绝原因/余额/订单/人数/占用不变；UI禁用与正式拒绝入口分别记录 |
| FUNC-03 | T1-F3、T1-F3B | 正式战斗实际攻击步兵、骑兵、野兽、远程、飞行，预览与真实标签对照；双标签用仅功能验收直接实际CrownAttackRules/AttackData，输入具有Cavalry|Beast、Archer|Flying及Archer|Mage|Flying的stats投影，验证+6、+7、+7而非复合远程重复计数，物理护甲照常；不改CSV或运行Component伪造目标 |
| FUNC-04 | T1-F4 | 原Startup预置三只最大HP20的IMP-MAG，HP9/10/11，蝙蝠实际分别攻击；9为Advantage且来源突袭，10/11为Normal。再由合法敌军攻击存活蝙蝠触发反击，独立判断目标HP；预览不改RNG/HP/技能来源。补充缓存目标HP改变、后续独立击跨线、重复Grant/复制恢复自核 |
| FUNC-05 | T1-F5 | 实际四单位移动并攻击：移动4/4/4/5，近战1、掷矛2、蝙蝠飞行与野兽；合法落点/地形与旧飞行规则一致，射程不按武器图长改变 |

## 2. 数据部分

### 2.1 涉及到的数据概览

技能定义及阈值为静态CSV/黑板；拥有权与来源仍在CrownUnitState.Skills/AttributeSources。目标当前HP只来自本次权威单位/预览副本/AI已观察事实，最大HP来自同一属性投影；不新增Component、不把目标生命写入被动配置。

### 2.2 原有数据类与配置改动

| 原类/配置 | 改动 |
| --- | --- |
| CrownAttackRollModifier | 追加TargetHpBelowPercent:int，默认0无约束，1～100严格小于，越界拒绝；Copy保留，SameAs包含该字段。RollRules接受原六段或可选第七段，旧六段默认0；存档旧字段缺失默认0 |
| CrownAttackFactor | 保存相同阈值；标签/地形选择与实时生命条件分开匹配。未知HP不触发生命条件；整数long交叉乘法避免50%误差和int溢出 |
| CrownAttackData及缓存 | Create/Build追加可选targetHp输入，原调用兼容；保存本次当前生命与投影最大生命。因素保留条件声明以供逐击重判，只有当前匹配因素参与RollInfo和目标预览。回池清理；缓存按现有目标HP/Revision/位置/护盾刷新 |
| CrownSkillCsvData.csv | 新增goblin-bat-ambush，Activation=Passive，PassiveTask=CrownPassiveAttributes，主动字段空；PassiveBlackboard含RollRules规则第七段50，Advantage1/Disadvantage0，攻击ID筛选GOB-BAT-PRIMARY |
| CrownUnitCsvData.csv | 仅GOB-BAT.SkillIds追加被动，保留现有属性和其余行；不更改名册/阶段 |
| Loc_zh_CN.csv/Loc_en_US.csv | 新增技能名/效果说明和通用条件展示；参数化阈值说明从唯一黑板读取，不复制数值到UI分支。静态技能说明保留触发条件，无实现细节 |

## 3. 游戏逻辑部分

### 3.1 涉及到的游戏逻辑概览

单位出生沿Grant初始化被动→现有来源登记→攻击构建Task透传条件→实际逐击、纯预览及AI观察用各自当前目标事实匹配。Task图及Context结构保持，通用能力缺口属于本篇默认授权；影响序列化声明与公开可选参数，需记录兼容及全调用点检查。

### 3.2 原有逻辑改动

| 类 | 明确改动与边界 |
| --- | --- |
| TaskOnceCrownAttackSourceFactors | 从现有RollRule将生命阈值完整透传到因素，不在被动初始化或构建时永久固化bool；来源继续skill:映射NameKey，无新节点字段/生命周期 |
| CrownAttackData.Process/Acquire/Cache | 权威Process在抽样前读取实际target.Hp；多击重建保留当前HP，第一击伤害不反改首击RollMode；反击沿同一Acquire/Process链。预览只读自身快照，不抽实战随机 |
| CrownCombatRules | DamageBound/概率/Preview/AppendPreviewStrikes及组内重建传正确HP；Preview每个预测击前重判，反击在预测前击后独立判断。范围/物理/全局RollDamage/CounterAmount规则保持；条件多击概率使用与逐击阈值一致的分支，不以首击mode固定后续击 |
| CrownAttackRollRules | Resolve/Snapshot/TargetRules以显式当前/最大HP匹配，原标签/地形规则兼容；未知当前生命不触发条件。Incoming声明同样沿正式目标生命事实匹配，不丢失新字段 |
| CrownAiObservation及直接调用方CrownAiSystem.Tactics/CrownAiStrategy/CrownAiPlanner | 可见目标Hp/MaxHp传到同一规则；危险评估使用己方目标实际HP；友军/敌方观测武器保留无来源ID声明。无生命事实的通用属性估算不假装残血；不向规划器泄漏单位定义或隐藏敌方状态 |
| CrownControlsSkillsAssets.Import | 将现有单张技能图Import公开，保持原导入设置；MCP可直接复用而不运行会重写其他控制素材的BuildImages，不新增平行导入器 |

Task checker已独立按正式文档确认“可以通过给现有节点增加字段拼出”：扩展其消费的RollRules声明即可，复用Root→Apply的CrownPassiveAttributes与Root→Sequence→Build/Sources的CrownAttackMeleePhysical，不新增监听、节点、Context或蝙蝠专用攻击图。现有图不改，不重写json/editor.json/.task.setting；节点/图集正式文档同步新增声明事实。

## 4. UI部分

### 4.1 涉及到的UI部分概览

复用已导出的生产、技能条目、悬停说明与攻击预览，无View/Prefab/UiScene结构变化，无Builder导出变化。CrownSkillItemController原Passive分支禁止点击/主动SP，技能来源继续从同一技能行解析。

### 4.2 原有表现逻辑改动

| 类 | 改动 |
| --- | --- |
| CrownCombatPreviewDisplay | 因素列表只显示当前匹配生命条件的来源，RollInfo使用同一判据；10/11不显示突袭生效，9显示突袭与优势 |
| CrownAttributeRules.Attacks | 无具体目标的属性说明展示条件“目标生命低于…%”，不将声明显示为无条件；与技能阈值同源 |
| CrownTechnologyText | 既有黑板文本模板确定追加RollRules.TargetHpBelowPercent读取唯一规则第七段，并与现有带AttackId路径采用同一字段读取；说明使用该投影键，不能在Controller硬写50或按技能ID分支 |

## 5. 美术部分

### 5.1 涉及到的美术表现概览

UI-STYLE-001深蓝黄铜，技能图标沿edit-unit-ability/icons.md。原四单位立绘、336帧、身体布局、独立标枪和共用面板直接复用阵营篇最终资产，若后续发现跳变仍按用户要求单帧重绘、同尺度重导出复查。

### 5.2 美术资产完整性检查

| 资产组 | 候选实际路径 | 复用结论/依据 | 处理 |
| --- | --- | --- | --- |
| 四单位完整帧与预览 | Assets/Resources/Crown/Art/Units/Additional/GOB-*/及Units/Previews/Crown_GOB_*_Preview.png | 已有可复用：阵营篇完整状态、九张单帧修复及最终相邻检查通过 | 当前hash/模型/布局核对，作为本篇编排基础 |
| 现有面板与技能条目 | Crown/UI/CrownProduction、CrownSkillItem及Art/UI | 已有可复用，原被动交互/说明规格符合 | 直接引用，不新增静态UI |
| 突袭技能意象 | Crown_Skill_Catapult/Reload与英雄能力图仅可作风格参考；蝙蝠肖像是身份图 | 需要新增：现有图不能表达趁弱俯袭能力，不能把他能力图当占位 | 新生成方形图标，深蓝铺满，蝙蝠俯扑/爪牙动作清楚，无文字/数值/第二边框 |

### 5.3 新增美术资产

| 资产 | 规格/用途 | 路径 |
| --- | --- | --- |
| Crown_Skill_GoblinAmbush | 方形手绘能力图，暖褐蝙蝠与米白牙爪、深蓝底，主体约七成；原图由内置image_gen生成，保存项目内，经Unity现有公开美术导入和索引流程；小图可辨，不含文字、锁/勾或烘焙框 | Assets/Resources/Crown/Art/Skills/Crown_Skill_GoblinAmbush.png；制作原图保留ArtSources/Skills/GoblinAmbush/ |

## 6. 实现顺序建议

### 6.1 实现顺序与Todo

1. [x] 配置数据契约：阈值声明/校验/相等与回池，保留六段和旧存档默认；保存本轮明确文件快照。
2. [x] 规则与Task：既有来源透传，实际逐击、反击、纯预览、缓存、AI全部生命事实消费；不修改全局优势/伤害/飞行规则。
3. [x] UI表现与文本：同源阈值说明、当前匹配因素展示、Passive交互与无SP资格。
4. [x] 美术与技能配置：生成/检视/正式导入图标，新增技能双语及GOB-BAT天生关联，按当前DataApi/资源索引公开流程刷新；不手写.meta/导出。
5. [x] 文档与开发验证：补正式Units/Program/Design/Art/Task及直接参数说明；最小一次性脚本调用真实规则检查9/10/11、奇数最大值/大数、旧规则、缓存/被动生命周期与AI/多击，不新增测试框架；Unity编译Console核对。
6. [x] 独立代码审查：初始最多两轮，主代理处理成立项和差异，全部硬阻塞关闭后准入验收。
7. [x] 主代理正式验收：按本次用户覆盖方式完成直接功能调用与资产编排，分类证据及正式Review齐备；无产品代码修正。
8. [x] 收尾：正式Review自足摘录关键证据，Completed五行文件头完整；无磁盘验收脚本、未改入口、未新启代理，提交/推送不适用。

### 6.2 预计验收趟次

a～d无硬阻塞后，先更新清单和进度说明再正式验收。预计四趟：

- T1-ART（Edit Mode）：检查生产与技能/攻击预览实际资产编排、四单位全状态及同尺度身体。T1-A1～4独立判定ART-01～04；复用阵营篇已检图时明确资源未变，不以存在/hash代替美术结论。
- T1-RECRUIT（正式Menu→Setup→forest-ridges）：选哥布林，聚落实际分别生产四者，可用资源由正常回合收入或原入口Startup输入提供；记录每笔前后余额、补给、单位身份/属性。通过原有入口分别设置食不足/金不足/补给满的合法初态，尝试订单并核对没有副作用。覆盖T1-F1/F2。
- T1-COMBAT（现有UnitAnimationTest正式Battle入口）：原Startup显式单位编排，四单位移动，攻击各已确认真实单标签目标，记录预览因素与攻击事件；蝙蝠跨不可通行地形合法移动、地面不可达边界，近战一格/投矛精确两格以及越界按实际命令与拒绝验证。覆盖T1-F3/F5。另同趟T1-F3B仅功能验收，场景不适用，最小一次性调用正式CrownAttackRules.Bonus与CrownAttackData.Create，目标仅为输入stats投影；记录上述三组标签、预期/实际Bonus与Factors，不进入游戏造标签或改配置。
- T1-AMBUSH（同一正式Battle入口复用，不另建入口）：预置最大HP20目标的9/10/11当前HP与三只蝙蝠，逐一预览并实际攻击；反击使用原Startup合法低血敌军攻击蝙蝠，记录目标在反击前状态、RollMode/来源/事件。覆盖T1-F4及关键反击/半血/独立击回归，T1-A3另检查提示布局。

共享入口参数变化可合并同趟中的子case，但保留case→原编号、操作→本次生产log→预期→实际映射。补给上限来自当前统一规则，不为测试改CSV。全部case及被动/旧六段规则回归为主干。验收脚本仅内存或最小一次性，结束删除脚本及测试专用附属物；输入快照经Unity序列化恢复。正式Review摘录关键结果、框架缺口/兼容、独立审查及失败修复，不只链接Temp。目标范围不扩大至二三本、法术、英雄或新AI人格。
