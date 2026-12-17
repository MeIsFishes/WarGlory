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

每个开局交换学习方阵营各打一场。训练器在首次采集时按并发局数启动无图形 Unity 进程，队列按种子和阵营逐局分配。每个对局槽位在上一局回放发布后领取下一局，训练更新和保存权重期间保持连接。下一代沿用这些进程，每局按新指令绑定学习方与对手。训练达到目标或按控制台请求保存并停止时，训练器关闭并等待全部模拟器退出。进程日志按模拟器进程编号存放在实验根目录的 `player-logs/`。发布整代结果时，Windows 暂时拒绝重命名且目标目录不存在时，训练器最多重试十次。持续失败则报告错误，续训从最后成功发布的一代恢复。续训仍核对实验保存的构建指纹，绑定旧构建的实验使用其原有协议。[采样队列](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo_rollouts.py)

当前构建通过 `policyWorkerLanes` 声明一个常驻模拟器可同时维护四局。CUDA 采集最多启动十个进程、同时运行四十局。进程内每局独占战斗状态、策略连接和增量缓存。模拟线程发出行动请求后可推进其他对局，收到答复后在同一线程恢复对应战斗。缺少多局能力的旧构建仍按每进程一局、最多十六局采集。同代共用一个 Python 进程里的学习方和冻结对手，各局独立保存随机数和采样凭据。CPU 最多并行八局，各采样进程分别加载模型。对手在上一代与实验起始模型之间交替选择，首次使用起始模型。学习方在每次选择中混合策略概率与当前合法选项上的均匀概率，均匀部分的权重由 `--action-noise` 设置。冻结对手和独立验收沿用各步最高分决策。

[常驻模拟器](../../../../Assets/Scripts/HighLevelWar/Simulation/CrownPointWorker.cs)在行动结算时复制会继续变化的奖励、事件和路径，未变单位沿用已有的序列化行。每局按八步一组在后台顺序写入压缩回放，最多保留一个正在写入的块。写终局前等待已提交的写入并补齐尾块，关闭压缩流后再发布文件。

每局回放发布且学习方采样凭据写完后，训练器立即把该局交给两个跨代复用的 CPU 编码进程之一。编码进程逐局读取回放，将实际命令与落子时记录的概率、价值对齐，并计算已完赛对局的优势。编码时按局共享全场地形和重复的局部窗口，预先生成按相对位置、地形种类和目标标记排序的索引键，逐步保留动态特征。模拟器可同时领取下一局。整代采集结束后，训练器按阵营、开局种子和局内行动的原顺序汇总样本。遇到截断局时，先用本代冻结模型对最终局面估值，补齐该局优势，随后才开始 PPO 更新。优化器按当前策略计算命令概率，与已保存的旧概率构成 PPO 比率。[样本整理](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo_samples.py) · [代际更新](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

### 2.2 StageListener

当前无。

### 2.3 关联Task启动入口

双模型直接从各自的策略返回命令。评测时省略对手权重，另一方即由 `CrownAiPlanner.NextPointAction` 通过原兵种行为树行动。[行为树入口](../point-simulator/point-simulator.md)

### 2.4 调用链路梳理

**从选单位到回传本方分数。** 学习方依次选择单位或结束回合、行动落点及其可执行的具体行为、模式与目标。普通命令的概率为选单位、选落点和选释放的条件概率乘积。传送再乘以给定起始格后选中目的格的概率。两次选格共用一条采样凭据和一次回报。选兵和价值估计共用全场地形与单位 token。选定单位后，以锚点为中心提取 21×21 的局部窗口，裁去越界部分，并读取合法攻击的逐目标预览。结束回合跳过该窗口。模拟器从可达性查询的前驱格还原正式执行路线。一次己方决策的即时回报包含从该动作到下次己方决策前取得的全部击杀分，因此对方回合的反击也能归到己方动作。分出胜负时，最后一次决策另计本方胜负分。限额截断时，保留截至最后动作已经取得的击杀分，用评论家从己方视角对实际截断局面估值。GAE 沿己方决策序列计算优势和价值目标。[落子概率](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/policy.py) · [在线训练](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**CUDA 落子。** 一次训练进程内，实验起始模型作为冻结对手常驻显存。再次匹配它时校验权重摘要和设备，沿用冻结权重、相对地形表和已录制的计算图。每代采样结束后解除对局地形和调度器的关联，重置当代计数。学习方的 CUDA 推理模型在一次训练中跨代保留，参数与 PPO 优化器、起始对手相互独立。每代采集前从父代检查点加载学习方。双方权重相同时，本代对手借用学习方的推理实例。选兵的地形和相对地图中心坐标固定，每局按冻结策略保存其地形嵌入及注意力的键和值。局部地形根据地形种类、目标标志和相对偏移查表，表在同一冻结模型下跨地图复用。局部单位与能力行随当前视角重建并一次投影到各层。实时采样时，[推理入口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)将模拟器合并发送的变化行写入本局缓存。单位行更新特征列 4 至 28，移动同时修正占地和各行坐标。攻击行只改伤害、次数、射程及魔法伤害标志，技能行只改剩余冷却。阵营回合推进时，模拟器按新回合数换算冷却。增删能力或单位易主时按快照重建该单位。旧模拟器提供的变动单位快照仍由原编码器读取。PPO 样本从完整回放独立编码。选兵时，CPU 将当前局面的全部存活单位行写入锁页缓冲。GPU 按批次重算单位表示和选兵层键值，复用已缓存的地形表示和键值。每步重新计算选兵分数、价值和动作。[局部编码](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/encoding.py) · [CUDA 推理](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/cuda_rollout.py)

**跨局调度。** 一代有多对开局时，GPU 调度线程按权重、决策阶段和地形格数分组，每批最多十六条。学习方和冻结对手的检查点 SHA-256 及设备相同时，共用冻结推理实例和计算图。批内按每局的执棋方分别采样或取最高分，只有学习方推进随机数流并记录概率和价值。权重不同时分批推理。只有一组就绪时立即处理。队首只有一条，而其他组已有多条时，允许较大的组先执行一次，随后优先处理队首。局部动作提交 GPU 后，调度线程可以准备并提交其他对局的选兵请求，再等上一批的回传事件并将结果交给对应的模拟器。选兵和局部动作各有独立的锁页缓冲。复用局部缓冲前先取回上批结果，队列为空时直接取回结果。每份观察随请求使用一次，技能目的地请求直接使用已构建的候选。选中单位后才构建该局的局部输入，结束回合的局跳过局部评分。只有一对开局时直接复用单条推理。[合批调度](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/rollout_batch.py)

**共享输入。** Windows 常驻模拟器配合 CUDA 采集时，默认使用 `CROWN_SHARED_INPUTS=40`，请求模拟器按 40 维 FP16 布局增量维护单位、攻击和技能行，同时共享动作候选。设为 `1` 使用原紧凑特征与共享候选，`tokens` 只共享紧凑特征，`0` 关闭共享。每个采集槽位在本代独占 1 MiB，按开局种子和观察版本检查帧头。推理端检查本局协商的列宽、数据块长度和单位顺序，分别为选兵与局部动作构造批次。模拟器仍通过本机连接接收命令。只支持紧凑共享的模拟器沿用原列映射。未支持共享或无法建立映射时继续使用原连接。`metrics.json` 的 `sharedFrames` 和 `sharedBytes` 分别记录使用共享通道的决策数及共享载荷字节数，`modelRowFrames` 记录实际接收的 40 维帧数。显存上传量见 `cudaRolloutTokens.inputBytes`。[采集入口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo_rollouts.py) · [实时编码](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)

**C# 批次构造。** Windows x64 上，40 维共享模式默认启用 `CROWN_CSHARP_BATCH=1`。训练进程通过 [加载模块](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/managed_batch.py) 调用本机 .NET Framework 4 编译器，将 [C# 输入模块](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/RolloutBatch.cs) 按源码摘要编译并缓存到用户目录。模拟器各自写共享帧。Python 保留词表和单位能力对应关系，按权重、阶段、输入格式和地形格数调度请求，提供本批各局的帧、候选块和缓冲区布局。C# 逐批生成选兵单位行及掩码，按选中单位生成局部地形索引、单位和能力行、动作组、目标、效果预览及二次选点特征。结束回合跳过局部动作。C# 合并整批数据，写入 PyTorch 持有的锁页缓冲区。设为 `0` 或无法初始化 C# 模块时，使用 Python 输入构造。共享帧校验失败时终止本次采集。

使用 PyTorch 自带的 CUDA 12 运行库时，C# 在当前流中提交整批异步拷贝，录图后由 PyTorch 重放对应的上传节点。运行库不匹配时沿用 PyTorch 上传。地形投影缓存、显存类型转换、计算图、模型和训练更新仍由 PyTorch 管理。`cudaRolloutTokens` 中的 `csharpBatches`、`csharpBoardInputs`、`csharpLocalInputs` 和 `csharpUploadBytes` 分别统计 C# 构造的批次、选兵请求、局部请求和经 C# 上传路径传输的批次字节数，后者包含补齐和计算图重放。

**合批随机采样。** 默认由 PyTorch 按对局生成随机数。设置 `CROWN_BATCHED_SAMPLING=1` 可在支持 NVRTC 的 CUDA 环境启用[合批采样](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/cuda_sampling.py)。首次使用时按设备比对独立生成器的样本和计数器。验证通过且候选容量不超过 2048 时，把各局种子和计数器写入锁页表，在同一批中生成选兵或落点与释放的随机数。各局独立推进计数器。编译或自检不通过时保留逐局采样。冻结对手继续取最高分。

**上传与回放。** 前一代采集线程退出后，[采集器](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo_rollouts.py)将新一代权重原位写入推理模型，重算各层键值投影的权重、偏置和局部地形表。扩容前的图仍引用旧表时，同步刷新各表的地形区。每局首次选兵时重新计算全图地形投影。学习方单独采样和双方同权重合批共用一套带采样标记的图。每批检查参数版本，发现换代流程以外的参数变化时重建投影和图。选兵和局部落子各自按实际请求数选择 CUDA 图，容量向上取到最近的 2 的幂，最多取本次并行上限。例如上限为 16 时，3 个选兵请求使用 4 路图，其中一局结束回合后，剩余两局使用 2 路局部图。各档按需录制，共用推理模型的录制流，分别维护输入缓冲和选兵状态。跨代沿用容量与输入格式匹配的图，容量不足、地图格数或上传方式变化时按需重新录制。重新启动训练时从检查点恢复权重，计算图在新进程内重新录制。实时推理从模拟器的紧凑候选块中选取当前单位，将几何特征、局部索引和预览合并写入该批的锁页内存。旧连接仍使用按单位构造的数组。索引和特征以 int32 和 float16 写入锁页内存，选兵对数概率保留 float32。回放时整块上传该档缓冲，在显存中恢复计算类型并回传有效结果。学习方按实际候选数使用本局、执棋方独立的随机数流，冻结对手取最高分。无法使用计算图时由普通 CUDA 运算完成相同决策。权重更新使用单独的带梯度计算。[CUDA 推理](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/cuda_rollout.py)

`metrics.json` 中的 `cudaRolloutBatches` 按实际批大小统计请求批次。`cudaRolloutTokens` 记录全场和局部地形的读取与投影行数、选兵单位行的读取和投影量、局部单位及能力投影量。单位投影数和 `inputBytes` 上传字节数含固定容量的补齐部分。`pipelinedBatches` 统计在上一批结果交付前已提交的选兵批数。`mixedBatches` 和 `mixedDecisions` 分别统计同时包含采样和贪心决策的选兵批数与其中的决策数。`boardsPreparedAhead` 统计在等待上批结果前提前准备的选兵观察数。`cudaRolloutGraphs` 和 `cudaRolloutFallback` 记录本代新增的计算图录制次数及回退原因。共用推理时记在 `shared` 下。[代际更新](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**参数更新。** 恢复 AdamW 时先在 CPU 加载优化器状态，步数标量留在 CPU，一阶和二阶矩随参数进入训练设备。PPO 按原有随机排列顺序取批次。使用 CUDA 更新时，后台线程将下一批已结算样本整理到锁页内存，经独立 CUDA 流上传。计算流在读取该批前等待上传完成，上一批的梯度计算可与传输重叠。每轮更新沿用原有批次边界和 KL 停止条件。[批次预取](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/train.py) · [更新顺序](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**批内地形复用。** PPO 为选兵和局部观察分别建立批内索引。相对位置和全部特征相同的地形行只嵌入一次，动态行分别保留并重映射父级索引。各层用各自的权重投影键值，在注意力计算前按索引恢复样本顺序和补齐布局。反向传播累加同一地形行在不同位置的梯度。每批重新计算，权重更新后不沿用上一批的投影。

**固定更新方式。** 新实验和续训都按批内最长序列补齐选兵与局部输入（Padding），并用掩码排除补齐行。结束回合只训练选兵概率和价值。其余样本保持原顺序计算局部动作与技能第二点，再映射回原批次。整批都结束回合时，未使用的局部参数以零梯度推进 AdamW 状态。[批次与动作概率](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/policy.py)

PPO 前向固定使用 BF16 混合精度，概率、损失、模型参数和优化器状态保留 FP32。CUDA 训练要求设备原生支持 BF16，CPU 更新期间停用 oneDNN。新实验的 `config.json` 不保存这些执行选项。续训忽略旧实验中的 `skipEndTurn`、`packedTokens` 和 `bf16`，保留原配置文件。每代 `metrics.json` 记录实际执行方式。[更新与恢复](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/ppo.py)

**运行与恢复。** 独立的 Windows 训练控制台可启动自对弈并显示进度，团结编辑器的 `Crown/Transformer` 菜单也可打开该程序。也可以在项目根目录运行以下 PowerShell。双方落子和 PPO 更新默认都使用 `--device` 选定的设备，自动选择时优先使用 CUDA。运行 `--device cuda --rollout-device cpu` 可让双方在 CPU 落子、在 GPU 上更新权重。学习方在落子设备上按开局和阵营初始化随机数流，因此切换设备后，相同种子可能产生不同动作。CUDA 落子使用 FP32。每代的 `metrics.json` 分别记录 `rolloutDevice` 和 `updateDevice`。早期记录缺少 `rolloutDevice` 时，该代使用 CPU 落子。[训练控制台](../../UI/transformer-console/transformer-console.md)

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
