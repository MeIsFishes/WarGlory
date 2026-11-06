# 冰霜吐息与冰冻实施 Plan

## 1. 需求明确

1. 用户允许In Design实施，2026-11-06切换In Progress；采用本篇完整定义：30SP，占一次攻击；只作用巨龙指定侧外紧邻固定2×2，边界裁去，无敌人拒绝，不可平移。敌方飞行/多格相交各一次18～28魔法伤害与冰冻，不附加普通吐息。
2. Frozen至目标下个己方回合结束；不叠加、不刷新、不因受击解除。禁止移动、普通攻击、反击、主动施法，中断持续施法并沿对应退款。防守劣势为攻击者获得一层优势，经通用抵消，不翻倍或改成攻击者取低。
3. 原6.1流程log验收覆盖FUNC-01～06；ART-01由主代理检查实际范围、动作、独立吐息/命中、冻结标识及禁用提示编排。与名册/角抛/祷告合并正式StageGroup验收，分类case分开。

## 2. 数据部分

### 2.1 原有运行时数据增量

| 数据 | 字段/归属及生命周期 |
| --- | --- |
| CrownBuffKind / CrownUnitState.Buffs | 追加Frozen枚举，复用Buff唯一实例及ExpiresOwnTurn=目标OwnTurn+1；复制/回收/存档沿现有Buff路径，旧枚举数值不变 |
| CrownAttributeSource | 复用临时来源status:frozen，IncomingRollRules配置攻击者Advantage=1，不能用Outgoing或普通AttackBlocked冒充冻结；Buff结束同步移除来源 |
| TaskContextCrownSkill | 增加EffectEventStart（进入效果前State.Events.Count），池重置；按本次Actor、AttackId、有效命中事件及TargetId去重，仅给真实命中存活者附加状态，不能扫描旧事件或回调产生的其他伤害 |

### 2.2 原有配置增加行

| 配置 | 确定内容 |
| --- | --- |
| CrownSkillCsvData / CrownAttackCsvData | northern-frost-breath，Attack、30SP、UsesAttackAction；Northern_FrostDragon_FrostBreath，SkillOnly、Scatter魔法18～28，四向固定2×2查询/目标Task，Effect序列复用技能攻击再施加Frozen |
| CrownUnitModelCsvData / 双语Loc | Northern_FrostDragon_FrostBreath动作映射及独立特效；冻结图标、持续时间、禁行动与受攻击优势提示 |

## 3. 游戏逻辑部分

### 3.1 原有逻辑改动与最小节点

| 入口 | 改动 |
| --- | --- |
| CrownSkillRules / 技能Task | 共用四向Footprint邻接查询，选侧返回固定2×2，PreviewTargets重新推导HintCells；确认重验可攻击敌人、SP/行动/方向。TaskOnceCrownSkillAttack复用Scatter选中格、HashSet目标去重、原魔法结算/死亡，不复制伤害逻辑；最小Frozen状态节点使用真实新命中事件及存活目标；新增节点先经task_checker，正式图转换 |
| CrownBuffRules | ApplyFrozen不叠加不刷新，调用ChannelRules.Cancel沿祷告/施工退款，登记Incoming临时来源；OwnTurnEnded移除到期Buff和来源；所有权变更校准剩余到目标新拥有者的下一己方结束，不留下永久状态 |
| CrownBoardRules移动预算/路径验证，CrownAttackRules.Available，CrownSkillRules.AvailabilityProblem | 共用IsFrozen动作条件，覆盖移动、普通攻击、所有反击、主动施法；不可只改UI或NextAttackTurn。冻结不消除原行动记录，解冻后按正常新回合权限 |
| CrownSkillRules.AiAction及AI移动/反击查询 | 四向技能先由同一范围入口枚举四个方向代表格，再逐个调用Error/Preview，按完整Footprint筛选敌人，不依赖敌人锚点处于范围内；与玩家共用动作及Incoming快照，不额外收费/伤害/计时 |

必要框架增量为通用冻结行动条件、Incoming来源与命中事件游标；策划案流程默认授权。兼容既有Buff、普通射击装填、Incoming优势抵消、原散射与Channel；最终Review记录契约、生命周期及回归证据。

## 4. UI部分

实施期收敛：Task checker确认复用SkillCells增加Shape/AreaWidth/AreaDepth，而非另建DirectionalCells节点；SkillTargets增加AllCells。两个多节点阶段均Root→现有TaskNodeSequence→叶节点，Root只接一个子节点，沿TaskApi.ValidateImmediateDefinition正式校验。独立叠层增加AimMode=None/AtCell/CardinalToCell与OriginOffsetX/Y，经第二次Task checker认可；旧四字段Overlay图保持原契约，新通用七字段AimedOverlay入口承载定向参数。命中及落空事件在写入前捕获AimOrigin/AimCell纯值，普通攻击用实际目标格，散射用同次指定侧格。中立目标沿既有OwnTurn的Round时钟，只在player=-1的下一Round结束事件清除Frozen，不在其他玩家结束时提前清除。

### 4.1 原有UI改动

| View | 控件 |
| --- | --- |
| CrownBoardView / CrownSkillItemView / 单位条目View | 无新增静态控件；复用技能确认、CellHint、状态图标与详情文本 |

| Controller | 状态监听与交互 |
| --- | --- |
| CrownBoardController技能选择/状态预览 | 四侧邻接方向提示，选择任一侧仅显示该侧固定2×2；边界只显示实际格；确认交规则重验，既有动态提示回池 |
| CrownUnitController / CrownSkillItemController / 单位详情与战斗预览 | 复用CrownUnitView.ReloadIcon作为状态图片槽：Frozen优先显示冰晶，未冻结时恢复装填图标/隐藏逻辑；装填与冻结同时存在时详情分别列出两者。CrownBoardController.Interaction在既有Skills UiList追加BindStatus冻结条目，与欠费独立并存，沿池化生命周期显示持续时间/禁行动/Incoming优势；巨型/飞行沿Footer锚点标识，隐藏/死亡/换绑/回池清除，不另存状态 |

无新Prefab静态层级或UiScene，不运行时创建静态页面。

## 5. 美术部分

### 5.1 完整性检查

| 资产组 | 现有实际候选及结论 | 处理 |
| --- | --- | --- |
| 巨龙吐息本体 | Resources/Crown/Art/Units/FlatFrames/Northern_FrostDragon/Crown_NOR_FDR_Pose_08.png及正式Northern_FrostDragon_FrostBreath动作 | 已有张口技能姿态；保留双足双翼及染色翼带，普通吐息另组，不烘入特效 |
| 冰霜吐息/命中 | Assets/Resources/Crown/Data/Animations/Shared_Effects_ArcaneImpact_Light.asset及Heavy为泛奥术，Holy/Healing亦不符冰霜；无连续冰霜流 | 明确新增十二张独立冰雾/碎晶吐息帧及六张冰霜命中帧；源图ArtSources/Animations/Originals/Crown/Art/Effects/Northern_FrostBreath/，正式Resources同镜像及动画精度导出 |
| 范围及状态 | 既有CellHint和ReloadIcon图片槽，暂无Frozen图标 | 范围/图片槽复用；技能图标深海军蓝铺满背景、无边框文字；战场状态冰晶图标透明底。源图ArtSources/General/Originals/Crown/Art/Skills/，运行同镜像；均按实际UI显示精度 |

### 5.2 新增资产规格

| 资产 | 类型与用途 | 路径及规格 |
| --- | --- | --- |
| Crown_Skill_NorthernFrostBreath / Crown_Status_Frozen | 技能深蓝底图标/状态透明图标 | Resources/Crown/Art/Skills/；前者遵循edit-unit-ability/icons.md，后者用于ReloadIcon；均按实际显示尺寸，独立原图归档 |
| Northern_FrostBreath_Stream / Northern_FrostBreath_Impact | 十二帧吐息及六帧冰霜Impact | Resources/Crown/Art/Effects/Northern_FrostBreath/及Data/Animations；独立流动，四方向正确朝向，与本体/命中时序组合；技能攻击载荷Impact映射后者，技能PresentationTask叠加前者 |

## 6. 实现顺序与Todo

1. [x] 扩展Frozen枚举与技能事件游标，代码审计Buff/临时属性Copy、存档、池回收及转属；实际转属重基准通过，独立续局边界未运行如实记录Review。
2. [x] 配置技能/载荷/双语文本及Task图，经task_checker后生成正式转换产物；Root→Sequence结构经真实定义校验。
3. [x] 接入四向区域、真实命中后状态、回合结束清理及全动作禁用，共用AI入口。
4. [x] 修改既有Controller范围选择、冰冻提示和Incoming攻击预览。
5. [x] 制作冰霜/冻结图标及缺失特效，序列化并公开导出正式技能动画映射，主代理组合编排及动态检查。
6. [x] 编译、代码审查、主代理正式StageGroup合并验收；同步Task及Program/Design/Art现状。本篇验收均内联，无落盘临时C#或测试运行资源；整组仍在进行，入口将在组末恢复。

## 7. 分类验收覆盖

### 7.1 美术资产主干

| 原编号 | case | 检视 |
| --- | --- | --- |
| ART-01 | FROST-ART | 实际四向固定范围、龙技能姿态、独立冰霜流/Impact、Frozen图标与禁行动文本组合；主代理检查正式资产及多帧，巨型/飞行完整状态，不误示远程普通吐息 |

### 7.2 程序功能主干

| 原编号 | case | 正式流程log操作与通过条件 |
| --- | --- | --- |
| FUNC-01、02 | FROST-AREA | 实际方向选择与施放，40→10，18～28魔法载荷、友军不伤、飞行可中、2×2只一次；转换Y向上示例至项目Y向下，验证上/右固定区域与边界裁切 |
| FUNC-03、04 | FROST-CONTROL | 到目标下个己方结束前移动/攻击/反击/主动施法均拒绝；祷告中断按原退款；受击不解冻、不重复刷新；Incoming一层优势与劣势抵消、无额外翻倍，环境伤害无攻击优势；到期来源/提示清除 |
| FUNC-05、06 | FROST-COST | 无敌军/SP不足拒绝且无消费；10经四次自然回复5达到30，途中均不可再放；共享原SP/维护/回合入口 |

正式入口GameStageEntryLauncher→既有CrownBattleStageEntry→CrownBattleStageGroup；直接使用强类型战斗入口承载合并参数，阵营菜单沿已有Completed篇证据。共享其他a～d通过篇的会话、日志及相关祷告/名册回归。分别记录ART/FUNC，未通过不标Completed。
