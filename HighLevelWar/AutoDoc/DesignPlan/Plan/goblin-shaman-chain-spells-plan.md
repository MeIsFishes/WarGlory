# 哥布林萨满治疗波与闪电链实施 Plan

## 1. 需求明确

### 1.1 需求对齐

1. 范围仅GOB-SHM自带的治疗波与闪电链、直接需要的通用链选择/表现/UI。依赖二本篇已Completed；普通攻击仍6～12单段，不接管三本大祭司或其他同期任务。
2. 治疗波20SP、首段2、每目标5～10；闪电链20SP、首段3、每目标4～8基础魔法伤害。均最多3不同单位、每次后跳2、不衰减、各段独立沿统一载荷取值。
3. 用户已确认：治疗仅同玩家受伤存活单位含自己，后跳优先当前HP/有效MaxHP最低；闪电仅存活敌人，后跳最近。治疗再按距离，闪电再按当前HP；最终按占地Top、Left、稳定Id。地空均可，建筑/死亡/中立不合法；同队盟友不是同玩家治疗对象。距离沿现有足迹最近正交距离，四格去重。
4. 入场/上限20SP、己方开始+5沿前篇。施法消耗主要行动，可先按正常移动再施法，之后不能移动/普攻。合法施法仅扣一次20，两技能共用SP；取消、19SP、非法/失效首目标不消耗。选择首目标后显示完整预计链，确认时变化则更新并要求重新确认，不换首目标。
5. 逐击及同步回调后依当前状态重新找后继；先保存上一命中足迹，首目标死亡仍继续，后继失效从上一有效位置重选，无候选或战局结束停止。单目标可以施法，不退已成功费用。
6. 验收采用原案6.1流程log；主代理检查相关资产编排，未要求游戏截图。全部以下ART/FUNC及受影响关键旧回归为主干，不预先降级；f前单独规划实际趟次，失败最多两趟修正、每趟一次代码复审。

### 1.2 美术资产验收覆盖

| 美术case / 原编号 | 资产落点与实施 | 主代理检视与状态覆盖 |
| --- | --- | --- |
| S-A1 / ART-01 | Art/Skills两图标、既有CrownSkillItem/Board提示、双语名称/费用/首段范围/取消原因 | 检查图标内容与引用、可用/19SP/0SP/取消/无目标布局，费用徽章及文字无裁切，不混图标 |
| S-A2 / ART-02 | 两独立8帧施法动作、黄白细治疗连接/蓝白折线连接、各4帧连接及小命中/结束组；正式Animations及Additional/Effects | 全帧/全部邻对、Idle衔接、统一尺度与杖头来源；实际0/1/2跳组合、逐目标/提前结束、低强度治疗暖点、蓝白电击、无遮挡白屏。关联S-F2/F3 |
| S-A3 / ART-03 | 复用CrownCellHint的路径几何/TargetMark、CombatDetails，链顺序与各目标效果范围 | 检查首目标、两后段箭头/序号、有效/无效/边界/四格、轮廓及数值遮挡，四格只一条命中。关联S-F4/F6 |

### 1.3 程序功能验收覆盖

| 功能case / 原编号 | 功能落点 | 流程log操作与判定 |
| --- | --- | --- |
| S-F1 / FUNC-01 | SkillRules统一消耗、只读预览/确认，原回合恢复 | 20成功扣一次→0，19拒绝，预览/取消不改HP/SP/RNG/行动；先移后法合法、法后移动/普攻拒绝，真实己方四次开始0/5/10/15/20封顶 |
| S-F2 / FUNC-02 | ChainTargets/SkillAttack→Healing载荷 | 受伤友链，首段2/后跳2，最多3各5～10、不衰减/不溢出，不治敌；治疗按HP比例最低排序 |
| S-F3 / FUNC-03 | ChainTargets/SkillAttack→Magical载荷 | 首段3敌链，每目标基础4～8，最多3、不用6～12普攻/不击友，统一魔法减伤 |
| S-F4 / FUNC-04 | 足迹距离、Query与预览共用 | 首段治疗2/3、闪电3/4分别可/不可，后跳2/3分别接/不接；第三目标可在施法者首段射程外 |
| S-F5 / FUNC-05 | 逐击重选/提前结束 | 单目标正常施放，无后继提前结束/不退费，中途失效不转非法对象 |
| S-F6 / FUNC-06 | Id集合、HP比例/距离/Top/Left/Id排序、确认快照 | 多候选/2×2去重、同状态多次预览一致且RNG不变；改首目标重算，预览/实际顺序一致，确认变化须再次确认 |
| S-F7 / FUNC-07 | 命中足迹值快照、CollectDead生命周期 | 首目标低HP被电死，仍从其原足迹找到后继；无后继正常结束、不从施法者重算 |
| S-F8 / FUNC-08 | Owner/受伤/可见目标过滤 | 自治受伤自己、满血、飞行、敌我/同队盟友、建筑、死亡/中立逐类真实尝试；不复活或静默改首目标 |

关键回归：萨满普通闪电仍单目标/6～12、旧牧师治疗/恢复事件、投石随机三落点与卡尔固定八槽、旧技能直接施放/费用/取消、前篇冷准备门槛、无SP单位隐藏。动态回调与预览无副作用等难以仅用场景区分的分支另以最小隔离生产入口补充，不代替原流程log。

### 1.4 验证入口、直接调用与清理

主代理复用`Assets/Resources/Editor/CrownBattleStageEntry.asset`，经公开`BbxCommon.Editor.GameStageEntryLauncher.Start(entry)`进入现有`HighLevelWarGameEngine.EnterBattleStageGroup`。启动前用Unity导出原参数备份，仅SerializedObject修改已有Startup：MapId、Players的Control/Team/Faction、Units的位置/Hp/Sp、资源与Tier，关闭AI/雾/默认驻军。主体场景forest-ridges 24×18/2玩家；盟友分支使用现有anse-islands 42×42/4玩家，己方与另一玩家同Team，另保留敌方，第四槽关闭，避免双人同队立即结束。两地图与入口已实际核实存在。治疗输入通过Startup.Hp设置受伤，不在进入后写Component凑状态；同法设置19/0/20SP和低HP死亡首目标。

按功能覆盖表在正式UI选技能/首目标、预览/确认/取消，通过实际按钮或同一Commands执行，等待完整StageGroupReady、Board与演出返回Ready。记录每次启动的参数/UTC/Editor.log字节偏移，过滤本次CrownFlow/CrownRule并保留异常；日志记录Owner/回合/Revision、首目标与每跳Id/足迹/来源、HP/SP前后、费用/行动/效果区间、预览与实际顺序及释放/到达时点。证据归档`AutoDoc/Temp/goblin-shaman-chain-spells-<trip>-flow-log.md`和同前缀startup/state/console文件。具体布局与实际趟次仍在e门槛逐项规划，不跳过e。

仅功能补充在非Play隔离输入使用既有`CrownVerificationDataScope`、`CrownEconomyRules.AddUnit`/Startup和属性来源API建场，直接调用生产`CrownSkillRules.Error/Execute/PreviewTargets`、`CrownSkillChainRules.Next/Preview`、`CrownCombatRules.Resolve`、`CrownHealingRules.Resolve`。输入至少包含三个玩家的敌我/盟友、2×2、HP比例与距离并列；输出断言预览HP/SP/RNG不变、排序/Id去重、每次扣费一次。候选变化分支用生产治疗/伤害先使候选满血或死亡，再从保存的上一命中足迹调用同一Next，断言排除失效对象/重选合法后继/无候选停止；实际链效果调用顺序与回调后重选另核对源与真实事件。首目标死亡续跳仍须真实Play，不以此补充替代。最小一次性Editor脚本仅承载这些直接调用，不新建测试框架或长期程序集，结果写同前缀`functional-result.md`。

每趟结束回收隔离Context/单位、解除观察回调，临时Assets脚本和测试专属附属物经Unity正常删除（meta交Unity管理，不人工操作），删除Temp测试源码并核验无遗留；不删除正式证据/基线。游戏结束仅停止本篇Play；恢复入口前确认仍是本篇参数，避免覆盖同期会话。最终e/f与正式Review摘录实际输入输出，不能只引用Temp或静态检查。

## 2. 数据部分

### 2.1 涉及到的数据概览

复用CrownUnitCsvData、CrownSkillCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownAnimationData及CrownBattleEvent；业务状态仍归BattleComponent，技能临时选择状态归池化TaskContextCrownSkill，UI只持有确认快照。无新Component类或持久化链管理器。

### 2.2 原有数据类新增字段

#### 2.2.1 原有Component类新增字段

| 类 | 新字段与默认 | 用途/兼容 |
| --- | --- | --- |
| CrownBattleComponent内CrownBattleEvent | ChainIndex=0、HasEffectOrigin=false、EffectOrigin=Vector2.zero | 链命中序号与上一命中足迹中心值（地图格坐标，Y向上）。默认保留普通事件；不伪造Actor/目标Id，不保留死亡单位引用 |

#### 2.2.2 原有CsvData类新增字段

| 类 | 新字段与默认 | 用途/兼容 |
| --- | --- | --- |
| CrownSkillCsvData | PreviewTargetTask为空、PreviewTargetBlackboard为空 | 显式只读目标预览图；旧技能留空，绝不为悬停运行随机TargetTask。主动/被动校验及Catalog同步 |

#### 2.2.3 原有ScriptableObject类新增字段

| 类 | 新字段与默认 | 用途/兼容 |
| --- | --- | --- |
| CrownAnimationData的ActionSettings | Beam=false、BeamHoldSeconds=0 | 配置驱动连接式投射物；正式asset唯一作者源，公开导出同步，旧配置默认普通飞行 |

#### 2.2.4 原有TaskContext与普通运行数据扩展

| 类 | 新字段与默认 | 用途/兼容 |
| --- | --- | --- |
| TaskContextCrownSkill | OwnerOnly/WoundedOnly=false；显式ChainSpec、ChainSteps、命中Id集合、跳号、上次有效足迹值 | 过滤与跨阶段链载荷；每阶段黑板独立，规格/结果显式复制，借用/异常/回池清空集合与引用 |
| CrownAttackAnimation/CrownProjectileStyle/CrownProjectileFlight | Beam=false、BeamHoldSeconds=0 | 从正式作者配置投影到同一飞行，Reset归零，不另造参数源 |

### 2.3 原有配置新增与修改

| 配置源 | 本篇内容 |
| --- | --- |
| CrownSkillCsvData.csv | goblin-healing-wave、goblin-chain-lightning；Active，SpCost20/Cooldown0/UsesAttackAction1；CastCellTask复用CrownSkillCastCells；Target/Preview图为CrownSkillChainTargets、各自独立相同参数；Effect图复用CrownSkillCatapult |
| CrownAttackCsvData.csv | GOB-SHM-HEALING-WAVE（Healing/Friendly/5～10/单击/Min0/Max2/SkillOnly）、GOB-SHM-CHAIN-LIGHTNING（Magical/Enemy/4～8/单击/Min1/Max3/SkillOnly）；独立AnimationGroup与ImpactGroup，复用Healing/Magical构建图 |
| CrownUnitCsvData.csv | 仅GOB-SHM SkillIds挂两技能，AttackIds保留普通PRIMARY首项并追加两SkillOnly载荷（普通选择排除SkillOnly），数值及其他单位不改 |
| CrownUnitModelCsvData、Animations | GOB-SHM追加HealingWave、ChainLightning请求映射及两8帧正式Action；两4帧Projectile连接动画、两4帧Impact动画，条件沿既有公开Task，直接维护asset |
| Localization/Loc_zh_CN.csv、Loc_en_US.csv | 技能名称/动态效果、确认/链路径/状态原因模板，数值读取SpCost、Attack与链黑板参数，不写实现细节 |

## 3. 游戏逻辑部分

### 3.1 涉及到的游戏逻辑概览

技能仍经范围→目标→效果三阶段Task和Execute消耗；所有实际伤害/治疗复用统一构建与Process。链选择纯查询共享给UI与执行，正式每击回调后重选，演出仍由BattleEvent及同一时钟推进。现有CrownBattleStage已加载Crown Data/Task及Board UI、Battle/Projectile Systems，不新增System、Stage、LoadItem或注册。

### 3.2 原有逻辑类改动

#### 3.2.1 原有System逻辑改动

| System | 确定修改与边界 |
| --- | --- |
| CrownProjectileSystem | Beam配置驱动完整连接，治疗显式Beam才启用飞行；后跳来源用事件值快照，不依赖死亡单位。旧治疗无飞行、普通弹道与系统注册/顺序保持现有路径 |

#### 3.2.2 原有规则与Task逻辑改动

| 类/入口 | 确定修改与边界 |
| --- | --- |
| CrownSkillRules Query/TargetProblem/Execute | 增加显式只读PreviewTargets入口、过滤同Owner/受伤；链策略的首/后目标统一排除Owner<0中立，不修改现有IsEnemy将中立视为敌对的全局语义；将目标阶段ChainSpec显式复制到效果Context；非法首目标先拒绝、消耗仍一次。多格首目标允许指其占格而不错误要求等于锚点 |
| CrownTechnologyText | 在既有Attack.DamageMultiplier模板入口旁补充只读Attack.DamageMin/Max投影，描述直接读取关联攻击区间；Cast.Range、Target.MaxTargets/BounceRange沿原黑板模板，不建立第二份显示数值 |
| TaskOnceCrownSkillCells | 增加OwnerOnly/WoundedOnly两个通用过滤字段，默认false，范围本身仍纯查询，不夹带随机或链执行 |
| TaskOnceCrownSkillAttack | 若有显式ChainSpec，逐击共享Next、保存Id/足迹、沿现有Resolve与同步回调，重新选择；没有该规格完全保留现有单体/区域/固定环。统一死亡回调/回池，不新增重复结算节点 |
| CrownCombatRules/CrownHealingRules | 链首目标校验后，后继以受验证链载荷交既有技能结算入口，处理施法者射程外的后继；不改普通攻击范围/反击/魔法减免和治疗回调。给每次新增命中事件记录链来源值快照及跳号 |
| CrownProjectileFlight | 按配置从来源到目标完整连接，沿当前释放/到达时钟；后跳不重播施法起手，ChainIndex0普通路径不改 |
| CrownPresentation、CrownAnimationRules/Choices | 链后跳时长与来源、两新Impact组准备，继续先PrepareCurrent再绘制；同一时钟在到达时呈现HP与数值，首段仅一次施法，0/1/2后跳均正确结束 |

Task方案见AutoDoc/Temp/goblin-shaman-chain-spells-task-design.md，独立缺失节点规格见AutoDoc/Temp/goblin-shaman-chain-spells-missing-nodes.md：新增单入口行为树CrownSkillChainTargets和确定性链节点，复用CastCells与SkillAttack图。已完成task_checker独立检查；缺口是动态候选/Id/足迹及只读查询契约，非随机与确定性差异本身。按task工作流.setting转换及立即图校验，文档同步节点/Context/图集/索引。

## 4. UI部分

### 4.1 涉及到的UI部分概览

沿现有CrownBoard/CrownSkillItem/CrownCellHint、CrownBattleUI编辑场景及导出Asset；不新增页面、静态层级、Prefab或UiScene。既有CellHint的PathRoot/PathShape与TargetMark可表达三个连接/序号，既有CombatDetails可滚动显示逐目标区间，既有ConfirmPanel呈现施法确认与取消。

### 4.2 原有Ui/Hud改动

| View/页面 | 控件修改 |
| --- | --- |
| CrownBoardView/战场 | 复用Skills、CellHints、CombatDetails、ConfirmPanel/Preview/Confirm/Cancel；不新增或删除序列化引用 |
| CrownCellHintView/动态条目 | 复用PathShape/TargetMark，按链节点来源和目标画线与序号，不重复四格标记 |

| Controller | 数据监听与响应 |
| --- | --- |
| CrownBoardController及Interaction/CombatPreview | Changed沿原生命周期；只为显式PreviewTargetTask生成完整链/数值；首目标选择进入既有确认面板，缓存Id/足迹/HP/SP/修订的确认快照。Confirm重算，变化更新并要求再确认，不提交旧Revision或换首目标。取消/切选择/隐藏清理预览，后跳不调用随机目标图 |
| CrownCellHintController | 增加链几何/序号的通用表现入口，复用UiPathShape；由UiList回收，不创建GameObject |
| UiPathShape（现有BbxUiItem） | 原Set只画半格归一化路径，增加SetLink接收任意两点/宽度/颜色的通用箭头几何；旧Set显式切回网格模式，无玩法规则或新层级。同步AutoDoc/UIItem/UiPathShape/UiPathShape.md和UiItemIndex |
| CrownBoardController的DrawProjectile | Beam配置用完整连接长度/宽度、弱尾端淡出；普通飞行仍原绘制。不会把所有治疗或其他技能改成链 |

UI路由为仅既有控件的逻辑/内容变化；Group、默认显隐、位置及Prefab数据不变，故不手改导出UiScene，不以重建页面代替现有组件。

## 5. 美术部分

### 5.1 涉及到的美术表现概览

延续本篇羽饰佝偻赤脚萨满Idle1，治疗引导掌/提杖、闪电收肩/前刺为两独立8帧施法，F5唯一释放。两连接各4帧、两小命中各4帧；治疗黄白连续细束/弱暖点，无星芒光团，闪电蓝白折线/紧凑电击，无冰晶白屏。两图标符合现有深海军蓝背景手绘器物风格，无边框/文字/徽章。

### 5.2 美术资产完整性检查

| 需求 | 已有实际候选 | 复用结论/依据 | 缺口与处理 |
| --- | --- | --- | --- |
| 萨满主体/普通状态 | Originals/Additional/GOB-SHM及9正式片、512预览 | 身份、尺度与统一锚点直接复用 | 普攻不是两种法术，新画两施法，不覆盖9旧片 |
| 技能图标 | Crown/Art/Skills/Crown_Skill_Catapult.png、Crown_Skill_Reload.png | 仅风格参考，语义不同不能直接复用 | 新两图标 |
| 治疗/电弧方向 | DesignPlan/media/2026.10.24/goblin-shaman-chain-spells两关键帧原画 | 使用已有项目原画作绘图参考 | 原画不是序列/单段贴图，新画连接和小命中序列 |
| 普通蓝白bolt/ArcaneImpact | Additional/Effects/Crown_GOB_SHM_Bolt.png、现有ArcaneImpact | 保留原普攻，不能冒充完整链视觉组 | 新黄白/蓝白连接和各小命中 |
| 路径箭头、选择、费用/取消面板 | CrownCellHint.prefab、CrownBoard.prefab、CrownSkillItem.prefab | 现有路径几何、数字和滚动容器满足布局，直接复用 | 只增加数据绑定/几何逻辑 |

### 5.3 新增美术资产

| 资产组 | 类型/用途/规格 | 预期路径 |
| --- | --- | --- |
| HealingWave、ChainLightning施法 | 2×8完整透明人物帧，固定共同画布/身体比例，独立动作剧本；同一Idle基准 | Originals及运行Additional/GOB-SHM，Animations/CrownAnimation_GOB_SHM_* |
| HealLink、LightningLink | 各4帧透明横向可连接束，固定画布/端点；首段和后跳由同资产及值来源组合 | Additional/Effects/及完整Originals；正式Projectile组 |
| HealHit、LightningHit | 各4帧透明紧凑暖点/电击，小范围收束，固定画布 | 同Effects，正式Impact组 |
| 两技能图标 | 各512方，深海军蓝底、无内框，中心手绘符号 | Assets/Resources/Crown/Art/Skills/Crown_Goblin_HealingWave.png、Crown_Goblin_ChainLightning.png |

制作前写两完整分段剧本和VFX时序；全部32帧逐一对Idle/本组基准，检查每对体型、颜色、衣物、比例、动作、双手/握点/杖端，坏帧单帧重绘。透明完整源进ArtSources，正式动画参数直接维护asset，不新增按萨满/动作生成参数脚本。已有通用切图/清理/导入、精度与索引流程接入，最终统一显示尺度复采并记录静态/播放/事件证据。

## 6. 其他资产部分

### 6.1 其他资产完整性检查

| 资产 | 来源与用途 | 结论 |
| --- | --- | --- |
| zap1.ogg | Assets/Resources/BbxCommon/Audio/Library/Digital Audio/zap1.ogg，项目既有库，电击分段声 | 直接复用，音量/帧沿正式动画事件，不复制参考游戏音频 |
| Crown_Sfx_Heal | CrownAudio.Play("Heal")现有治疗事件路径及项目随附音库 | 沿同一治疗音效入口，配合每段连接形成柔和连续反馈，不引入外部音源 |

## 7. Utils新增函数

新增业务共用`CrownSkillChainRules`（Gameplay），供Task、预览与执行使用：校验目标、按值足迹查Next、构建只读Preview及确认快照比较。比较HP比例使用整数交叉乘法，不浮点近似；使用当前有效属性。最多3步、小集合由Context/现有对象池所有，查询不调用随机数、不写战局，不增加全局静态状态或独立更新器。

## 8. 实现顺序建议

以下顺序与Todo逐项对应，仅包含实际变动；GameStage/UiScene无新注册，不设置用户确认停点。

1. 运行数据与生命周期：Context链规格/结果/已命中/足迹值快照、BattleEvent来源/跳号、投射物表现字段，定义兼容默认和回池清理。
2. 配置数据与动态描述：PreviewTarget可选字段与校验、两技能/载荷、仅SHM技能授予、CrownTechnologyText的Attack.DamageMin/Max真实字段投影及旧描述回归、双语模板与模型动作映射。
3. 共用规则、Task图及文档：纯ChainRules、通用Cells过滤、链节点/图及现有SkillAttack桥接；正式.setting转换/立即图校验和Task文档。
4. 现有System与表现：Projectile/Presentation/准备入口支持Beam与链来源、单次起手与逐命中时间；不改普通飞行/旧治疗。
5. 既有UI Controller：复用现有View引用、UiList/PathShape、逐目标预览、确认变化/取消和不足状态，不拼静态层级。
6. 美术、单帧修复与导出：先剧本、再2动作/4效果组/2图标，逐帧及邻对修复，直接正式asset、导入/精度/索引与同尺度复采。
7. 现有声音接入：核对现有Heal/zap资源并接正式声音事件/音量，不下载素材。
8. 编译审查、e/f实际验收、Review与文档/状态/Git/代理收尾：静态/编译/目录校验、一次全面专用代码审查及成立意见处理；e明确实际趟次后主代理流程log+资产编排+最小隔离补充，失败按次数闭环；正式Review后同步现状文档、Completed/Warning与Git/代理关闭。

Todo：

- [x] 1 运行数据与生命周期。
- [x] 2 配置数据与动态描述。
- [x] 3 共用规则、Task图及文档。
- [x] 4 现有System与表现。
- [x] 5 既有UI Controller。
- [x] 6 美术、单帧修复与导出。
- [x] 7 现有声音接入。
- [x] 8 编译审查、e/f实际验收、Review与文档/状态/Git/代理收尾。

项目未接入Git，不初始化/切分支/改远端。保留二本已验收资源和同期其他任务差异，不人工修改meta。本篇a–h已完成：唯一Plan审查五项成立意见处理；d round1修正、round2通过；f首次Profile失败经修正趟次1及唯一round3意见处理后，S1r1/S2r1/S3r1真实流程与S4隔离35项全部通过。主代理正式Review结论通过，现状文档已同步，正文Completed五行头/路径已核验；Git不适用，审查代理已完成并确认无运行遗留。

现状文档具名范围：`AutoDoc/Project/Units/goblin/gob-shm.md`的天生技能、攻击行为、两新动作清单/分段剧本/资源索引；`AutoDoc/Task/TaskNode/TaskOnceCrownSkillChainTargets.md`及SkillCells/SkillAttack、TaskNodeIndex，`TaskContext/TaskContextCrownSkill.md`及索引/通用子图索引，`TaskGraph/CrownSkillChainTargets.md`及SkillCells/SkillCatapult/TaskGraphIndex。程序更新`AutoDoc/Program/Specific/combat-system/combat-system.md`，玩家更新`AutoDoc/Design/Specific/combat-system/combat-system.md`，美术更新`AutoDoc/Art/Modules/units/units.md`与`AutoDoc/Art/UI/battle/battle.md`，只记录实现后证实的行为，不写未来预期。

最终正式Review必须自足记录：链选择/预览与Context/CSV的必要能力缺口、事件来源/Beam跨模块契约、模板读取小扩展；影响调用方、默认值兼容、资源/序列化导出、旧治疗/普通飞行/随机投石/固定环/技能消耗回归与实际验收结果。框架改动已由策划案实施流程默认授权，不另请求许可；不得夹带无关重构。


验收修正趟次1：首次实际预览暴露AttackIds缺少技能载荷，已遵循原CrownAttackProfile拥有契约补齐两SkillOnly Id；不修改Profile构造或普通选择器。普通PRIMARY顺序与6～12保留，新增档案仅供技能显式请求。补开发烟测及本趟唯一round3复审后重验。

修正趟次1 round3发现普通威胁/AI直接枚举漏排SkillOnly，已在CrownThreatRules和CrownAiObservation两普通估计入口补排；CrownUnitCsvData的PrimaryAttack/HealingAttack限定普通档案，Healer继续表示普通治疗能力，不把一次主动治疗法术变成普通牧师类别。技能仍显式请求其档案，不改Profile拥有检查、不按ID特判。影响面及0/19/20SP普通威胁、AI武器/牧师分类和新两法术开发验证列入本趟；本趟不追加第二次reviewer。

最终验收与偏差：正式Review为AutoDoc/DesignPlan/Review/goblin-shaman-chain-spells-review.md，分类记录ART-01～03、FUNC-01～08及五关键回归；五次Launcher调用中两次未通过、三次r1完成，不隐去首次失败。按用户最后仅逻辑校验要求，不再执行额外S5美术趟次，既有全帧/编排/UI证据保留；最终56项配置/引用检查通过，未新增Play或图片操作。两验收脚本已由Unity删除，入口恢复、Editor非Play/非编译。修正趟次2未用。

用户追加文档范围：combat-system玩家文档极简化为共用战斗规则，单位/英雄/具体技能与美术细节不重复承载；两法术的完整现状保留在gob-shm九章、Task及Program/Art文档，精简文档提供单位导航。此为文档职责调整，未改代码/配置/资源，不使已取得的行为验收失效。

文档粒度最终以用户补充为准：保留共用计算关系和基础规则，战斗设计正文现107行、约3500字符，伤害/优势/护盾/治疗、足迹移动、回合经济/修复/补给及占领均保留，仍移除兵种/英雄/具体技能和动画美术个案；原文备份在Temp。
