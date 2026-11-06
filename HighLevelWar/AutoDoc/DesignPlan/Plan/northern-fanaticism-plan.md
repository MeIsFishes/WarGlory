# 苦修士狂信实施 Plan

## 1. 需求明确

1. 流程log验收，与一本/SP/经济共享正式CrownBattleStageEntry入口；ART-01独立检查姿态/图标/状态编排。
2. 狂信20SP、Cooldown0、UsesAttackAction=false，零出生四次5恢复后首次可用。施放N回合至N+1己方回合结束，各攻击获得1层优势，持续中不可重复开启，不改伤害范围或次数。
3. 范围复用CrownSkillCastCells Instant，效果经标准属性来源、原攻击优势抵消及既有SkillRules统一支付。Task不跨回合持有、不新建轮询系统。

## 2. 数据部分

### 2.1 原有数据新增

| 配置/运行数据 | 新内容 |
| --- | --- |
| CrownSkillCsvData.csv | northern-fanaticism，Other，20SP，Cooldown0，不占攻击行动；EffectTask CrownSkillTimedAttributes；EffectBlackboard DurationOwnTurns=2、标准RollRules一层优势、排除Healing攻击 |
| Northern_Ascetic.SkillIds与模型ActionGroups | 天生狂信，独立SkillAction路由与正式动画 |
| CrownBuffKind | 追加TimedAttributes；CrownUnitBuff复用SourceId/ExpiresOnOwnTurn；实际属性存原AttributeSources，同一唯一来源skill-status:<Skill.Id> |
| 本地化 | 名称、模板描述、剩余己方回合、当前生效拒绝说明，中英完整 |

## 3. 游戏逻辑部分

### 3.1 新增Task节点

| 节点 | Context/字段 | 职责 |
| --- | --- | --- |
| TaskOnceCrownSkillTimedAttributes | 既有TaskContextCrownSkill；DurationOwnTurns:int默认2且正数，Blackboard来源 | 沿CrownTaskInputs.Source构建标准临时来源、应用于自身，记录匹配Buff，到期N+Duration-1；成功Resolved与原动画事件，消耗由统一入口提交 |

task_checker已独立检查正式Task文档，结论现有节点/字段扩展均不能完整表达：Passive Context与永久来源、玩家级整组替换、装填和单次移除Buff均不匹配。主代理采用此最小桥接节点，标准来源与事件生命周期不重复实现。

### 3.2 原有逻辑改动

| 入口 | 方向 |
| --- | --- |
| CrownBuffRules.Dispatch OwnTurnEnded | 撤回当前所属玩家到期TimedAttributes来源与Buff，来源ID配对；不清其他来源；序列化与回池沿原生命周期 |
| CrownSkillRules.AvailabilityProblem | 查同一skill-status来源，持续中只读拒绝；效果节点再次校验，失败不消费、不延长 |
| CrownSkillRules.AiAction | 在原Instant分支支持无RequiredBuff的Other即时增益：Error合法、未Acted且存在本回合CrownCombatRules.AttackError为null的普通攻击目标时才提出施放；保留RequiredBuff既有逻辑，不按狂信ID特判，不空放 |

## 4. UI部分

### 4.1 原有页面表现

| View | 变化 |
| --- | --- |
| CrownSkillItemView与CrownBoardView原技能列表 | 不新增整页结构，在技能图标右上增静态DurationBackground/DurationText角标，显示剩余己方攻击窗口（如2T/1T），与右下SP费用分离；同步CrownSkillItemUiBuilder及Prefab预加载导出，剩余同时写技能悬浮状态 |

| Controller | 变化 |
| --- | --- |
| CrownBoardController.SkillStatus / CrownBuffRules.DescribeScheduled | 正确显示狂信剩余己方攻击窗口及持续中不可再开；沿现有技能/SP状态和预览 |
| CrownSkillItemController | 沿已扩展绑定文案和ModelWrapper生命周期，无额外订阅 |

## 5. 美术部分

### 5.1 美术资产完整性检查

| 资产 | 候选与处理 |
| --- | --- |
| 苦修士本体/施放姿态 | ascetic-idle-v1.png身份参照，一本篇统一透明姿态图；专属动作双手举杖、仰头、十字架与蓝腰带保留，衣甲比例与待机一致；不烘焙动态特效 |
| 狂信图标 | 无准确图标，imagegen新制握杖与十字架蓝腰带语义；源ArtSources/General/Originals/Crown/Art/Skills/Crown_Skill_NorthernFanaticism.png，运行同路径Assets/Resources；实际UI尺寸导入 |
| 状态组合 | 复用技能图标/费用/不可用/剩余持续、单位攻击预览；主代理检查真实编排，图标与待机可辨，文本不遮挡 |

正式技能动画资产在Assets/Resources/Crown/Data/Animations/Northern_Ascetic/，通过官方Editor直接序列化，沿既有FrameAnimation与PresentationTask，不能新增单位专用作者参数生成脚本。

## 6. 实现顺序与 Todo

1. [x] 按已记录Task设计和task_checker结论新增最小节点及TimedAttributes到期/查重规则。
2. [x] 创建CrownSkillTimedAttributes.task.setting并用项目ConvertTaskSetting.bat正向转换，现有范围图直接复用，不手写导出JSON。
3. [x] 技能CSV/单位授予/中英模板及原技能状态文本，按同一持续字段解释回合。
4. [x] imagegen图标与一本动作，官方导入正式动画/模型路由和资源索引，单位帧统一尺度检视。
5. [x] refresh编译、独立代码审查；同步AutoDoc/Task/TaskNode、TaskGraph、TaskContext及索引，单位文档天生技能/剧本和当前机制现状说明。
6. [x] 主代理合并正式验收，清理临时脚本、写Review/Completed；回归原技能与被动、优势抵消和状态序列化。

## 7. 分类验收覆盖

### 7.1 美术资产case

| 原编号 | case | 主干 | 检视 |
| --- | --- | --- | --- |
| ART-01 | FANATIC-ART | 是 | 苦修士主体与施放帧、真实技能图标、SP费用及持续状态组合；风格/比例/杖握点一致，剩余可读，正式资源引用完整 |

### 7.2 程序功能case

| 原编号 | case | 主干 | 正式操作与通过条件 |
| --- | --- | --- | --- |
| FUNC-01 | FANATIC-SP | 是 | 实际零SP出生、四次有效恢复到20再施放，扣20，缺SP拒绝且无行动消耗；共享SP篇日志 |
| FUNC-02 | FANATIC-TURNS | 是 | N施放后攻击、N+1攻击均有1层优势，N+1结束后来源/Buff消失，N+2不保留；普通攻击行动仍可用 |
| FUNC-03 | FANATIC-REPEAT | 是 | 持续中反复点击/直接请求均拒绝，余额/期限/来源不变；序列化恢复后仍不叠加 |
| FUNC-04 | FANATIC-ROLL | 是 | 目标提供劣势，实际预览及攻击结算层数抵消，伤害范围与次数不变 |

与本批其他篇共享趟次但保留本篇路径与原编号。主代理对Task标准来源、所有者回合和清理配对做框架边界复核，不委托reviewer验收。
