# 争点模拟采集器

独立的[扩展单位对战](../expansion-match/expansion-match.md)复用争点裁判和战斗执行入口，单独构建。下文描述训练采集器。

## 1. 核心数据来源

### 1.1 Component

模拟器的 `CrownBattleState` 按单位列表序号读写共享运行时数据。争点场景按连续生成的单位 ID 统计当回合受击次数和首次阵亡的奖励。每回合按首次受击顺序通知观察者并重置计数。争点对局按单位记录占区阵营。移动、登场、离场、阵亡和易主通知会更新双方在区域中的单位数。可行动阵营与敌方目标的槽位列表按战场原顺序排列，成员或所属阵营改变后在下次列举合法行动时重建。散射预览仍检查范围内各阵营及中立单位。详见[战斗规则与对局状态](../../Specific/combat-system/combat-system.md)。

策略回合的 `CrownPointPaths` 按可选单位顺序保留每格的前驱坐标，收到落点后才回溯实际路径。教师回合直接使用行为树提供的路径。两者都保留协议要求的可达格、地形代价及动作顺序。模拟器保留规则和统计读取的有序事件，跳过面向玩家的历史文本及表现帧。

每局从对象池取得一个 `CrownBattleComponent`。它持有独立的 `CrownBattleState`、阵营、地形、单位、战斗随机状态和资源监听器。争点地图全图可见且没有建筑。局部场景持有争夺点、当前对手回合的独占资格，以及连续守满的对手回合数。两军使用同一战术参数来源，阵营身份和角色字段可在初始记录中核查。

### 1.2 Csv和ScriptableObject配置项

`CrownUnitCsvData` 提供单位基础价格、占地、移动类型、攻击与技能。兵表位于 `CrownPointScenario.Roster`。战斗读取游戏的攻击、技能和规则配置。单位配置文档 `CrownAi_republic_consul_tactics` 继承公共兵种并补入刺客，行军评分读取对应战线参数。构建器在打包前后核对代码与配置摘要，运行时按 Player 构建 ID 核验清单。每个文件头记录版本，初始记录另存本局实际采用的完整单价表。

## 2. 逻辑驱动

### 2.1 System

采集器直接调用 `CrownAiSystem.BuildUnitActions` 所在的正式决策链，由 `CrownActionRules.Execute` 提交命令。独立进程用命令行控制批量局数、连续种子和单局上限。

自对弈训练通过 `--policy-worker 1` 启动常驻模拟器。构建清单以 `policyWorkerProtocol` 标明协议 3。模拟器在同一连接接收每局的种子、阵营、输出目录和双方权重摘要。每局独立建立战场，结束时解绑单位变更监听，清空观测和路径缓存并归还战斗组件。回放成功发布后才通知训练器可以派发下一局。空闲进程等待下一条指令，收到停止指令后退出。[模拟器入口](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointWorker.cs)

模型对局由 Python 推理入口设置 `--policy-port` 和 `--policy-side`。在协议 1 下，指定一侧通过本机连接取得命令，另一侧由原单位行为树行动。加上 `--policy-both 1` 时以协议 2 握手，按当前行动阵营分别向两个策略取命令。两方共用合法选项、正式动作校验及争点裁判。实时连接使用 schema 12。开局发送完整观察。推理端在 `ready` 或常驻任务 `play` 中声明 `tokenRows=1` 时，模拟器按观察版本合并单位变化，从紧凑表读取生命、位置和行动数据，结合规则计算的有效属性生成单位、攻击和技能冷却的变化行。新增、易主或能力布局改变的单位附完整快照，移除的单位按 ID 注销。旧连接仍可使用 `tokenEvents=1` 对应的变动单位快照与行标记。每次决策附带当前合法选项，普通攻击、治疗和散射另附逐目标预览。`header.policy` 记录主模型阵营与权重摘要，双模型对局另存 `opponentSha256`。双行为树示范也使用同版预览。[模仿训练与配对实战](../point-imitation/point-imitation.md) · [争点自对弈强化学习](../point-selfplay/point-selfplay.md)

推理端在 `ready` 或 `play` 里声明 `actionRows=1` 时，模拟器将合法落点、攻击、治疗、散射及技能按行动单位打包。每个候选含落点分组、能力相对行号、对象引用、瞄准格和几何信息。效果预览按候选序号、能力和受影响单位单独排列。技能需要两次选点时，先传起点，选中后再查询目的地。未声明该能力的连接继续接收原有 `moves` 和 `skills`。回放始终保留原始合法选项及完整预览。[合法候选](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointActions.cs)

Windows 常驻模拟器收到带 `sharedRows` 的 `play` 请求且成功打开对应共享内存时，按单位 ID 排序维护连续的动态特征块。协商 `featureWidth=40` 时，块头按单位 ID 顺序保存 ID 与格号，后面连续排列各单位的本体、攻击和技能行。每行含 40 个小端 FP16 值，阵营相对第 0 方记录。单位行第 4 至 28 列记录动态属性，攻击行包含攻击定义和实际伤害类型，技能行包含施放参数及剩余冷却，未使用列清零。列号从 0 开始。原共享格式按单位打包 ID、格号、25 个单位特征、每种攻击的 6 个特征和每个技能的冷却。首帧建立各块，之后按变化通知改写对应部分。单位增删或能力布局变化时重新排列块，直接复制仍有效的部分。每步将连续缓存整块写入共享内存，启用 `sharedActions` 时同时写入候选和效果预览。原连接保留版本、块长度、候选索引、结构变化和命令。模拟器收到命令后才能复用内存，结束对局时解除映射。无法打开映射时沿用原协议，超过剩余容量的块通过原连接传送。Windows x64 的 CUDA 自对弈可由训练进程内的 [C# 模块](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/RolloutBatch.cs) 使用这些帧构造选兵及局部动作批次并提交上传。模拟器进程无需创建 CUDA 上下文。对局回放仍保存完整观察和合法动作。[模拟器通信](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointWorker.cs)

双模型自对弈按单位复用已序列化的回放记录。每次结算只刷新变化通知和动作事件涉及的单位，名册变化后重新对齐记录顺序。每一步仍写出完整的 `after.units`。行为树可能直接更新战略目的地，有教师参与的对局每步重新读取完整名册。

#### 2.1.1 重要的System顺序依赖

上一动作结算后读取当前行动方的状态和合法选项。开局保护期间照常记录区域占用，独占资格保持为空。保护期后的每个阵营回合在起始效果完成后登记独占资格，裁判监听当前战场的单位变化，逐格检查移动和伤亡等事件。争夺、空点或易主会立即取消资格并清零累计进度，相邻对手行动之间的己方回合也须持续独占。同阵营单位可以接防。正式规则结算回合末效果后才累计本次进度，达到规定的完整对手回合数时判胜。

### 2.2 StageListener

当前无。每局独立归还战场、单位和预演缓存，每次决策释放其 Task Context。

### 2.3 关联Task启动入口

`CrownAiPlanner.NextPointAction` 建立 `TaskContextCrownAi`，收集双方单位。每个候选单位通过 `TaskContextCrownUnit` 运行兵种配置的 `BehaviorTask`。目标、位置、行军及行军后攻击使用兵种配置的各评分 Task，技能沿用单位技能配置与正式可用性判断。

### 2.4 调用链路梳理

**构建与启动。** 团结编辑器菜单 `Tools/Crown/Build Windows Point Simulator` 生成 `Builds/CrownSimulatorForecast/CrownSimulator.exe` 及其运行库、数据目录和 `simulation-build.json`。分发时复制整个目录。从项目根目录运行下列 PowerShell 命令可等待批次退出。

```powershell
$run = Start-Process .\Builds\CrownSimulatorForecast\CrownSimulator.exe -WorkingDirectory $PWD.Path -WindowStyle Hidden -PassThru -Wait -ArgumentList '-batchmode -nographics --episodes 2 --seed 4180 --output Builds/sample-4180'
$run.ExitCode
node .\Assets\Scripts\HighLevelWar\Simulation\TransformerForecast~\verify.mjs .\Builds\sample-4180\episode-4180.jsonl.gz .\Builds\sample-4180\episode-4181.jsonl.gz
```

`--episodes` 控制局数，`--seed` 给出首局种子。省略种子时程序随机选择本次批次的起始种子，逐局递增并记录。每局从头抽部署方向、双方所在边、先手、中央可达支点、地形、共同预算和双方阵容。程序接受 `--max-rounds`、`--max-actions` 和 `--max-seconds` 设置单局上限，到达上限会保存截断轨迹。`--output` 指定目录，省略时使用程序旁的 `Episodes/<UTC时间>`。Unity 的 `-logFile` 可指定运行日志。新种子可以追加到现有目录，复跑同一种子使用新目录。正常完成或按限截断的批次返回退出码 0，执行故障返回 1。

`--mirror-opening 1` 用于同阵对照。程序只抽取一份兵表，按部署方向将每个单位的出生格、树林和岩石分别映射到对面，两军保持同样的兵种、数量和兵价。上下部署保留列并翻转行，左右部署保留行并翻转列。单格据点仍由原规则在中央可达格中选取。镜像局在 `header.mirroredOpening` 写入 `true`，离线核验器逐格校验地形及对应兵种。普通开局为双方各自抽取目标远程占比，镜像开局共用目标和兵表。编队按人数将目标占比取到最接近的可行整数席位，每次先确定席位所属类别，再从该类别中可负担的兵种抽取。近战与远程按主攻击最大射程分类，纯治疗单位使用其治疗射程。目标区间和双方目标写入 `initial.armyComposition`，回放从开局实例核验实际人数与目标。

**整局格式。** 每局一个 UTF-8、LF 换行的 gzip JSONL。格子用 `y × size + x` 编码，坐标从零开始。`header` 给出 schema、版本、种子和限额。`initial` 给出部署、地形与初始观察。`step.before` 指向上一条记录产生的状态版本，首步指向初始观察；每步存当前行动方的 `legal`、所选命令、已结算事件和 `after`。无雾观察可按 `side` 恢复双方视角。阵营编号为 0 或 1。

`--zone-size` 指定正方形争夺区的边长。区域以支点为中心向两侧等距展开，中心和角格都计入判定。单位的战线目标始终是支点中心。从 schema 3 起，`initial.zoneSize` 记录当局边长，schema 1 和 2 按历史固定边长核验。

`--protected-rounds` 指定开局保护的完整轮数。每个完整轮含双方各一次行动回合。保护期结束后的首个阵营回合开始登记独占资格，保护期内的占用时间不结转。传 0 时从开局计时。schema 4 在 `initial.protectedRounds` 保存该值，核验器对更早的轨迹按无保护期复算。

schema 5 在 `initial.requiredOpponentTurns` 保存所需的完整对手回合数。观察中的 `eligible` 表示本次对手回合的计时资格，`holdOwner` 和 `heldOpponentTurns` 分别表示已有完整回合进度的阵营与数量。尚无完整进度时两者为 −1 和 0。`step.turnEndEventCount` 给出结束回合命令中属于上一阵营结束结算的事件个数。核验器按逐格移动、死亡及此边界复算独占进度。schema 1～4 按各自版本的规则核验。

初始 `catalog` 保存兵表、基础属性、攻击模式、克制和技能。观察另存当前有效攻击区间、射程、护甲、剩余行动力、冷却与状态。历史样本可以离线读取采集时生效的参数。构造模仿样本时使用行动前观察与合法选项作为输入，所选动作为标签。随机数状态用于复现。价值标签取行动方从该决策起还能获得的击杀分和终局胜负分。

从 schema 2 起，`initial.armyBudgetRange` 保存采集时使用的预算上下限 `min`、`max` 和双方实配价差上限 `maxDifference`。`initial.budget` 是本局每方获得的预算，`armyValues` 是分别按兵价计算的两方实配总价。离线核验器按记录的范围复算开局。读取 schema 1 时，核验器使用该版本的固定配兵范围。

从 schema 7 起，回放的 `moves` 按单位列出合法落点，以及该落点下各攻击或治疗模式的目标。`routes` 保存起点、剩余移动力、可途经格和进入费用，供回放核验路线。地面单位可经过友军，飞行单位也可越过敌军，合法终点以 `moves` 为准。普通攻击和治疗的目标是单位 ID，散射目标是格子。schema 12 的 `skills` 按施放者、技能及合法第一格 `cell` 记录。冲锋选相邻方向格。传送的实时首轮候选只列可传送单位的起始格，并用 `followup` 标明需要再选一格。模型回传 `skillSource` 后，游戏用 `skillDestinations` 返回该起点的合法目的格。模型提交第二格后，游戏结算一次。回放在起点候选的 `destinations` 中保存对应目的格，已执行动作的 `source` 和 `cell` 分别记录选中的起点和目的格。游戏端从所选候选确定实际单位，执行后的回放动作保留目标 ID。`endTurn` 表示回合结束可选。实时策略连接提供可选单位 `actors`、移动落点及其攻击对象、技能作用格和回合结束选项。模型返回单位、落点与释放动作。游戏端按当前行动版本匹配候选，从生成该候选的前驱链恢复路线。原地攻击复用已选武器，移动抵达后按当前状态结算攻击或治疗。技能复用已选格的目标和范围提示，正式效果仍负责抽样、消耗与冷却。教师提交的路线通过正式路径校验。教师或模型动作的实际路线保存在 `step.action.path`。每个动作按行动前的掩码核对，执行成功且版本递增后才入档。

策略连接将移动、生成、死亡、属性刷新及技能冷却通知与行动和战斗事件合并，按被通知的实例 ID 从当前记录取数。相同单位的重复通知合并，冷却通知保留具体技能 ID。行为树连续行动时累计单位通知。单位观察的 `attacksReceivedThisTurn` 按当前行动方回合计数，一组连击对同一目标只计一次，反击独立计数。换边时双方计数清零，随后结算新回合的效果。两边模型共用当局的单位与占地记录。多对开局的 CUDA 自对弈中，双方检查点摘要和设备相同时，共用选兵地形的注意力键值，权重不同时各自缓存。完整观察写入回放供独立核验。[策略通信与单位观察](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointWorker.cs)

每组攻击的 `forecasts` 同时记录瞄准对象和受影响的单位 ID。直接攻击按单位、落点、攻击模式、目标分别输出生命与护盾的最小和最大损失、净掷骰判定及整组期望伤害。护盾包含临时护盾，预期伤害采用战斗面板的口径。治疗保存受目标缺血量限制的恢复上下限和预期治疗。散射保存每个可能受击单位的命中概率及命中时的单次预览。主动技能的合法选项只包含选格所需的数据，技能命中与伤害由正式技能图结算。预览使用战斗面板共用的数值计算，在提交命令前完成。[合法选项与预览](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointActions.cs) · [攻击计算](../../../../Assets/Scripts/HighLevelWar/Gameplay/CrownAttackData.cs)

单位观察中的 `acted` 表示正式行动状态。原地待机、移动后待机与结束阵营回合保留各自语义。实时模型的动作集合排除暂缓。独立核验器仍按带 `deferLimit` 的旧局头检查历史暂缓队列与次数。[模拟器合法动作](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointActions.cs) · [回放核验](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/verify.mjs)

奖励协议由 `header.trainingRewardVersion` 标识。版本 3 在 `initial.unitScores` 记录兵种评分，在 `armyScores` 记录双方开局总分。每种攻击或治疗模式取自身单次强度区间的整数均值，并按超出相邻一格的最大射程线性加成。兵种取各模式的最高分。开局单位第一次阵亡时，对方获得该单位占其所属阵营开局总分的份额，乘以每方的击杀奖励上限。该动作的 `step.rewards` 分别记录两方所得，多单位阵亡在同一步累加。

`end.rewards` 只记录胜负分。`end` 还保存终止原因、胜方、双方存活总价、阵亡总价 `lostValues` 和存活实例，供回放核对。核验器对历史轨迹先按原协议检查终局记录，再按逐步死亡事件和存活实例重算当前训练奖励。`roundsStarted` 是最后一条已执行命令所在轮次，`completedRounds` 是双方都已结束行动的轮数，`playerTurns` 是已结算的阵营回合数。截断用 `truncated` 和空胜方、空终局分表示，已取得的击杀分保留在对应动作。正常文件关流后从 `.partial` 发布。执行异常保留 `.failed.jsonl.gz`，进程被中止时留下的 `.partial` 供排查。

**维护与验收。** 维护白名单或接入新指令时，同时核对兵种 Task、正式动作校验、掩码编码和离线核验器；改变字段语义须更新 schema。重新构建后用同一组种子在新目录运行，核查末步独占、动作是否在掩码内、奖励、回合数和存储字节。核验器直接解压读取数据，可单独运行。[离线核验器](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/verify.mjs)

## 3. 所属GameStage

独立 Windows Player 进入 `CrownPointSimulation`，由基础引擎 Stage 加载正式资源及 Task，再从模拟 Stage 启动批次。[模拟采集 Stage](../../GameStage/point-simulation/point-simulation.md)
