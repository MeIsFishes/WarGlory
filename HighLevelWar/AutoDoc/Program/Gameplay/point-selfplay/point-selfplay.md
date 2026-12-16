# 争点自对弈强化学习

## 1. 核心数据来源

### 1.1 Component

独立 Windows Player 持有双方共用的 `CrownBattleComponent.State`。Python 接收行动前观察、阵营、状态版本及当步合法动作。采样端保存学习方实际发出的命令、该完整命令的对数概率和当时的价值估计。训练器直接读取模拟器写出的逐步击杀分与终局胜负分，整理成每局的训练回报。独立评测工具可以从开局目录和阵亡事件重算奖励。[轨迹与裁判](../point-simulator/point-simulator.md)

### 1.2 Csv和ScriptableObject配置项

单位价格、攻击和技能定义来自模拟器加载的正式配置。权重携带编码器摘要、词表及能力目录，推理时核对编码器与当局目录。批次配置绑定起始权重与 Player 构建指纹，局头分别记录双方权重摘要。[模仿权重和输入约定](../point-imitation/point-imitation.md)

## 2. 逻辑驱动

### 2.1 System

每步由 Player 导出可选单位、各落点的普通攻击与治疗对象、散射格和技能作用格，两个模型在这些选项上评分并经本机连接轮流出令。传送先返回一个起始格，收到该格对应的合法目的格后，再提交最终释放命令。旧回放从已记录的移动和技能候选还原可选单位。`CrownActionRules.Execute` 执行并推进状态。训练时学习方从策略分布采样，冻结对手按最高分出令。评测时两个模型都按最高分出令。[模拟入口](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointWorker.cs) · [双方策略接口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)

#### 2.1.1 重要的System顺序依赖

每个开局交换学习方阵营各打一场。训练器在首次采集时按并发局数启动无图形 Unity 进程，队列按种子和阵营逐局分配。每个模拟器在上一局回放发布后领取下一局，训练更新和保存权重期间保持连接。下一代沿用这些进程，每局按新指令绑定学习方与对手。训练达到目标或按控制台请求保存并停止时，训练器关闭并等待全部模拟器退出。进程日志按槽位存放在实验根目录的 `player-logs/`。续训仍核对实验保存的构建指纹，绑定旧构建的实验使用其原有协议。[采样队列](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo_rollouts.py)

CUDA 最多并行十六局，同代共用一个 Python 进程里的学习方和冻结对手，各局独立保存随机数和采样凭据。CPU 最多并行八局，各采样进程分别加载模型。对手在上一代与实验起始模型之间交替选择，首次使用起始模型。学习方在每次选择中混合策略概率与当前合法选项上的均匀概率，均匀部分的权重由 `--action-noise` 设置。冻结对手和独立验收沿用各步最高分决策。

每局回放发布且学习方采样凭据写完后，训练器立即把该局交给独立的 CPU 进程。这个进程在整个训练任务内复用，逐局读取回放，将实际命令与落子时记录的概率、价值对齐，并计算已完赛对局的优势。模拟器同时领取下一局。整代采集结束后，训练器按阵营、开局种子和局内行动的原顺序汇总样本。遇到截断局时，先用本代冻结模型对最终局面估值，补齐该局优势，随后才开始 PPO 更新。优化器按当前策略计算命令概率，与已保存的旧概率构成 PPO 比率。[样本整理](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo_samples.py) · [代际更新](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

### 2.2 StageListener

当前无。

### 2.3 关联Task启动入口

双模型直接从各自的策略返回命令。评测时省略对手权重，另一方即由 `CrownAiPlanner.NextPointAction` 通过原兵种行为树行动。[行为树入口](../point-simulator/point-simulator.md)

### 2.4 调用链路梳理

**从选单位到回传本方分数。** 学习方依次选择单位或结束回合、行动落点及其可执行的具体行为、模式与目标。普通命令的概率为选单位、选落点和选释放的条件概率乘积。传送再乘以给定起始格后选中目的格的概率。两次选格共用一条采样凭据和一次回报。选兵和价值估计共用全场地形与单位 token。选定单位后，以锚点为中心提取 21×21 的局部窗口，裁去越界部分，并读取合法攻击的逐目标预览。结束回合跳过该窗口。模拟器从可达性查询的前驱格还原正式执行路线。一次己方决策的即时回报包含从该动作到下次己方决策前取得的全部击杀分，因此对方回合的反击也能归到己方动作。分出胜负时，最后一次决策另计本方胜负分。限额截断时，保留截至最后动作已经取得的击杀分，用评论家从己方视角对实际截断局面估值。GAE 沿己方决策序列计算优势和价值目标。[落子概率](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/policy.py) · [在线训练](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**CUDA 落子。** 一次训练进程内，实验起始模型作为冻结对手常驻显存。再次匹配它时校验权重摘要和设备，沿用冻结权重、相对地形表和已录制的计算图。每代采样结束后解除对局地形、单位版本和调度器的关联，重置当代计数。学习方及其他代的对手分别加载。选兵的地形和相对地图中心坐标固定，每局按冻结策略保存其地形嵌入及注意力的键和值，单位行随当前观察计算。局部地形根据地形种类、目标标志和相对偏移查表，表在同一冻结模型下跨地图复用。局部单位与能力行随当前视角重建并一次投影到各层。模拟器提供变动单位的完整记录，编码器按单位重建属性行，换边时刷新仍在冷却的单位。选兵时，批次中同一槽位的同局、同视角、连续编码版本可以保留未变单位的表示及键值。成员增减、模型或视角切换、版本不连续、变化行超过增量容量等情况会整批重新投影单位。每步重新计算选兵分数、价值和动作。[局部编码](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/encoding.py) · [CUDA 推理](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/cuda_rollout.py)

**跨局调度。** 一代有多对开局时，GPU 调度线程按模型、选取方式、决策阶段和地形格数分组，每批最多十六条。只有一组就绪时立即处理。队首只有一条，而其他组已有多条时，允许较大的组先执行一次，随后优先处理队首。当前 CUDA 图提交后，调度线程在等结果前先为队首对局准备选兵观察。每份观察随请求使用一次，技能目的地请求直接使用已构建的候选。选中单位后才构建该局的局部输入，结束回合的局跳过局部评分。只有一对开局时直接复用单条推理。[合批调度](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/rollout_batch.py)

**上传与回放。** 每批检查模型参数版本，权重改变后重建投影和计算图。选兵和局部落子各自按实际请求数选择 CUDA 图，容量向上取到最近的 2 的幂，最多取本次并行上限。例如上限为 16 时，3 个选兵请求使用 4 路图，其中一局结束回合后，剩余两局使用 2 路局部图。各档按需录制，共用冻结模型的录制流，分别维护输入缓冲和选兵状态。索引和特征以 int32 和 float16 写入锁页内存，选兵对数概率保留 float32。回放时整块上传该档缓冲，在显存中恢复计算类型并回传有效结果。学习方按实际候选数使用本局、执棋方独立的随机数流，冻结对手取最高分。无法使用计算图时由普通 CUDA 运算完成相同决策。权重更新使用单独的带梯度计算。[CUDA 推理](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/cuda_rollout.py)

`metrics.json` 中的 `cudaRolloutBatches` 按实际批大小统计请求批次。`cudaRolloutTokens` 记录全场和局部地形的读取与投影行数、选兵单位行的读取、投影和复用量、局部单位及能力投影量。单位投影数和 `inputBytes` 上传字节数含固定容量的补齐部分，复用数只计有效单位。`boardsPreparedAhead` 统计在等待上批结果前提前准备的选兵观察数。`cudaRolloutGraphs` 和 `cudaRolloutFallback` 记录本代新增的计算图录制次数及回退原因。[代际更新](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**参数更新。** PPO 按原有随机排列顺序取批次。使用 CUDA 更新时，后台线程将下一批已结算样本整理到锁页内存，经独立 CUDA 流上传。计算流在读取该批前等待上传完成，上一批的梯度计算可与传输重叠。每轮更新沿用原有批次边界和 KL 停止条件。[批次预取](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/train.py) · [更新顺序](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**运行与恢复。** 独立的 Windows 训练控制台可启动自对弈并显示进度，团结编辑器的 `Crown/Transformer` 菜单也可打开该程序。也可以在项目根目录运行以下 PowerShell。双方落子和 PPO 更新默认都使用 `--device` 选定的设备，自动选择时优先使用 CUDA。运行 `--device cuda --rollout-device cpu` 可让双方在 CPU 落子、在 GPU 上更新权重。学习方在落子设备上按开局和阵营初始化随机数流，因此切换设备后，相同种子可能产生不同动作。CUDA 落子和更新均使用完整 FP32。每代的 `metrics.json` 分别记录 `rolloutDevice` 和 `updateDevice`。早期记录缺少 `rolloutDevice` 时，该代使用 CPU 落子。[训练控制台](../../UI/transformer-console/transformer-console.md)

首次训练使用空目录。续训会恢复最近一代的权重和优化器，并核对训练配置、输入布局、奖励版本和模拟器构建。执行设备由本次启动参数决定。归档权重或其他兼容的分步权重可作为新实验的起始模型，新实验单独初始化优化器。从已有共享类型的上一版迁移时沿用权重，新编码关闭单位价格和争点中心标志。加载更早的已登记独立 ID 布局时，分别将兵种、攻击嵌入取平均，作为两个共享类型向量，保留技能嵌入及兼容的注意力层和决策头。新增的飞行、骑兵、魔法攻击输入列的权重初始化为零，位置、动作几何和技能半径的权重按新的归一化尺度换算。已有的攻击预览分支和受击次数权重保留，缺失时将对应的输出权重和输入列置零。迁移后模型的决策可能改变，旧实验不能原地续训。[权重加载](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)

```powershell
$py = "$env:USERPROFILE\.cache\highlevelwar-point-ai\venv\Scripts\python.exe"
$initial = 'AutoDoc/Temp/ai-training/2026-11-23-point-imitation-7000-staged/best.pt'
$player = 'Builds/CrownSimulatorForecast/CrownSimulator.exe'
$runDir = 'AutoDoc/Temp/ai-training/point-ppo-example'
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py $initial $player $runDir --seed 20281000 --pairs 12 --iterations 3 --device cuda
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py $initial $player $runDir --seed 20281000 --pairs 12 --total-games 1072 --device cuda --resume
```

`--iterations` 指定目标总代数。`--total-games` 指定偶数的累计训练局数，含已经完成的对局。上例从 72 局继续到 1,072 局，最后一批只取剩余开局，每个开局两方各执一次。`--additional-games` 以已发布记录为起点，再增加指定局数。续训沿用实验的采样与 PPO 配置，从最后实际使用的种子顺延。同一输出目录同时接受一个训练进程。

新实验的动作噪声写入 `config.json` 与各代 `metrics.json`。噪声比例为零时沿用纯策略采样。续训继承实验配置，旧配置缺少动作噪声字段时按零处理。

如果顺延的训练种子会覆盖历史评测开局，可用 `--opening-floor` 为新开局指定种子下限。例如在上述训练目录已达到 1,072 局后，以下命令使用新的种子区段继续 10,000 局。首个跳段的轮次会记录跳过的种子数量，恢复时可以核查前后区段。重复同一参数会从实际进度继续。

```powershell
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py $initial $player $runDir --resume --pairs 12 --seed 20281000 --opening-floor 20300000 --total-games 11072 --device cuda
```

每个 `round-NNN/` 在整批成功后发布。最新一代的 `policy.pt` 可独立推理，`optimizer.pt` 保存续训状态。新一代发布后清理上一代按最新代策略保存的这两个文件。此前实验留下的权重和实验起始模型 `initial.pt` 继续保留。各代的 `metrics.json` 记录父代和对手、并行采样槽数、局数、完赛累计得分及参数更新。每局采样凭据在构造样本后清理。发布后清理原始回放，`games/matches.json` 保留按阵营和种子排列的配对索引。配对索引的 `recordedRewards` 保留原始终局记录，`stepRewards` 按动作前版本列出产生击杀分的步骤，`terminalRewards` 为本局胜负分，`rewards` 为双方各自的整局累计分。恢复时校验检查点摘要、开局数、种子及模型谱系，并补做权重清理。

**配对评测。** 可以指定固定对手权重，也可使用原单位行为树。每个种子分别执两方打一局，两个阵营合计最多 16 个模拟器并行。模拟器在一个进程内连续完成分配给它的开局。模型按权重、决策阶段和棋盘格数收集已就绪的请求，每批最多 16 条。模型对模型时两方均可合批，行为树在各自的模拟器内决策。为两种对手分别选择空输出目录。比较两个权重对同一对手的表现时固定种子段，并核对 `matches.json` 中的开局摘要。[配对评测入口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)

```powershell
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py "$runDir/round-003/policy.pt" play $player "$runDir/eval-initial" --opponent $initial --seed 20283000 --pairs 20
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py "$runDir/round-003/policy.pt" play $player "$runDir/eval-trees" --seed 20283000 --pairs 20
```

用 `play --mirror-opening` 可以在相同兵表和镜像站位上进行换边赛。每对两局使用相同的单格据点、先手阵营和战斗随机种子，只交换控制方。偶数边长棋盘上的中央单格偏向一侧，两种策略各执一次该侧。评测汇总的 `mirroredOpening` 标记与每局头部对应。[开局与逐格核验](../point-simulator/point-simulator.md)

```powershell
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py "$runDir/round-003/policy.pt" play $player "$runDir/eval-mirrored-trees" --mirror-opening --seed 20420000 --pairs 50
```

## 3. 所属GameStage

对局运行在独立 Windows Player 的 `CrownPointSimulation`。权重更新和换边赛由仓库内的 Python 命令行程序驱动。[模拟采集 Stage](../../GameStage/point-simulation/point-simulation.md)
