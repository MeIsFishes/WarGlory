# 争点模仿训练

## 1. 核心数据来源

### 1.1 Component

独立 Windows 模拟器从 `CrownBattleComponent.State` 导出行动前观察和 `CrownPointActions` 合法候选。每条样本保存选兵用的全场地形和单位，以及教师选中单位的局部观察和合法动作。教师标签由单位、落点及释放动作组成，包含相应模式和目标。价值标签取当前动作及以后该方还能取得的击杀分，再加本方胜负分。双方决策均可入样，开发集按整局种子划分。[轨迹格式与裁判](../point-simulator/point-simulator.md)

### 1.2 Csv和ScriptableObject配置项

每局 `initial.catalog` 保存当时 13 个兵种的属性、攻击和技能配置，`prices` 给出兵价。训练准备核对采集版本、文件 SHA-256、兵种和能力定义。推理载入权重时核对输入编码器指纹，进入对局时核对能力词表和目录。旧布局权重按[自对弈迁移规则](../point-selfplay/point-selfplay.md)加载。

## 2. 逻辑驱动

### 2.1 System

模型与行为树对局时，行为树一侧使用 `CrownAiPlanner.NextPointAction`，模型一侧返回单位、落点和释放动作。模拟器根据合法候选和已求出的移动路径组装 `CrownAction`。也可通过 `play --opponent` 让另一份冻结权重控制对手。Windows Player 为两方生成合法选项，由 `CrownActionRules.Execute` 在同一个战斗状态上结算。分步模仿权重可直接作为在线训练的起点。[争点自对弈强化学习](../point-selfplay/point-selfplay.md)

#### 2.1.1 重要的System顺序依赖

回放首步读取 `initial.observation`，随后每步读取上一步的 `after` 和本步的 `legal`。编码器先用全场地形和单位计算选兵分数，再为选中的单位提取地形、战略支点、单位及能力，换算相对偏移，并把该单位每个候选行动与相应目标的攻击预览一同编码。回合数、先后手和占点计时仅保存在回放中。随机数内部状态、当前命令的结算事件及终局分数均排除在决策输入之外。正式规则接受动作并递增状态版本后，模拟器才记录下一观察。

### 2.2 StageListener

当前无。

### 2.3 关联Task启动入口

示范和实战对手沿用单位行为树入口 `CrownAiPlanner.NextPointAction`，由 `TaskContextCrownAi` 汇总战场，`TaskContextCrownUnit` 按单位战术配置运行 `BehaviorTask`。模型方在独立模拟器的同一决策位置提交命令，Player 对双方执行相同的合法性与版本校验。

### 2.4 调用链路梳理

**数据。** `collect.py` 可用指定版本的 Player 并行生成行为树对局，逐局调用模拟器的 Node 核验器复算命令、路径、占点和回报，生成带文件摘要的索引。`prepare.py` 读取已核验批次，将整局种子分配到训练集和开发集，按开局评分、各步阵亡和最终胜负复算每个决策的剩余回报，再写入分片缓存。压缩分片保存选兵棋盘、候选单位掩码、被选单位的窗口和合法释放选项。缓存 schema 14 保存传送的第一格标签、该格对应的目的格候选和第二格标签，使用 `board-selection-local10-shared-forecasts-v3` 布局。教师回放支持 schema 10 至 12。准备样本时将旧版技能记录转换为作用格，并保留行动前的普通攻击预览和实际受击计数。更早的开局可用新版模拟器按种子重新采集。缓存与模型记录输入布局、编码器指纹和训练奖励版本。`--extra-training` 将新批次的全部对局加入训练；`--split-from` 逐一核对原批次的种子切分。两批共用采集构建且种子互斥。含模型控制标记的对局会被示范导入器拒绝。[采集](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/collect.py) · [样本准备](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/prepare.py)

**选兵与局部观察。** 选兵时，每个地形格和每个场上存活单位各占一个 token，位置取相对地图中心的偏移。所有可选单位共用一次全场注意力计算。选出行动单位后，以该单位锚点为中心，在两个坐标轴上各取相对偏移 −10 到 +10 的 21×21 矩形，越界部分裁掉，多格占地不扩大窗口。选择结束回合时跳过局部窗口。窗口包含地形、目标区域、与窗口相交的存活单位及其攻击与技能。地形格、单位、释放位置和目标位置使用相对于观察单位锚点的偏移。可命中的目标超出地形窗口时，追加其单位 token，使该目标的实例、位置及生命状态仍可被候选动作引用。双方共用当局的地形、单位记录及占地索引。在线 CUDA 选兵复用本局地形在当前模型下的嵌入和注意力键值，每批重新投影全部存活单位行。局部窗口按当前单位视角编码，按锚点复用相对地形坐标。在线推理按模拟器发送的变化行更新属性、攻击和技能冷却。自对弈协商 40 维共享输入时，模拟器增量维护模型需要的 FP16 特征行，推理端整块读取。推理端按当前词表提供类型编号。Windows x64 的 CUDA 自对弈默认由同一进程内的 [C# 模块](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/RolloutBatch.cs) 生成局部窗口、相对位置和阵营视角，合并各局输入。关闭该模块时由 Python 执行相同编码。旧版紧凑共享格式由推理端按列展开。新增单位、易主和能力布局变化时重建对应单位，旧模拟器沿用变动单位快照。离线回放从行动前完整观察和同一步的候选预览构造相同输入。[局部编码](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/encoding.py)

**输入标识。** 所有兵种共享 `<unit>`，所有攻击模式共享 `<attack>`，技能保留 `skill/<ID>`。兵种和攻击 ID 用于配置查找、候选关联和命令还原，不参与按 ID 查表的嵌入。40 维属性中，按零起始编号，单位行第 27、28 列分别表示飞行和骑兵，攻击行第 29 列表示当前伤害类型是否为魔法。三列均为独立的 0 或 1，其余标签不作为输入。单位行的第 3 列保留为零，兵价、预算和击杀评分都不作为单位属性。全场和局部共用单位行，攻击行只进入局部观察。

**地形与目标。** 地形行编码平原、森林、山地、道路、丘陵、浅滩、水面和桥梁。第 5 列不标记争点中心，第 6 列标记静态任务目标格。`objectiveCells` 可以指定多个不连续的格子，显式空列表表示无目标。未指定时，争点回放从 `center` 与 `zoneSize` 还原范围，无目标信息则全为零。区域不改变全场坐标原点。训练输入仍按双方全可见的战场构造。

**攻击预览与落子。** 每条预览引用候选命令、攻击模式和受影响单位。输入包含生命、护盾变化的上下限、优势或劣势、伤害期望、治疗标志及命中概率。策略将同一命令的各个目标结果汇总，参与落点和释放评分。单位 token 含当前阵营回合的受击次数。正式主动技能从施放者当前格施放，模型输出技能 ID 与作用格。传送的第一次释放选择指定被传送单位的起始格。游戏收到这次选择后才返回该起点的合法目的格，模型用同一份局部观察选择第二格。冲锋只选相邻方向格。实际命中对象与移动距离由游戏结算。价值头使用选兵时的全场表示。模仿损失监督单位、落点、释放以及己方剩余回报。传送另监督给定起始格后的目的格选择，两个格子都计入整条命令的准确率，动作类别指标要求单位和类别均匹配。[策略与训练目标](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/policy.py)

**训练与恢复。** 首次实测使用 Windows、Python 3.12、PyTorch 2.10.0 的 CUDA 12.8 构建。RTX 5060 Ti 上以 BF16 训练、FP32 评估，CPU 可运行训练与单步推理。新环境在 Python 3.12 虚拟环境中先安装对应设备的 PyTorch，再安装版本文件。以下 PowerShell 从项目根运行，示例输出目录须为空。缓存可从原始记录重建。[依赖版本](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/requirements.txt)

```powershell
$py = "$env:USERPROFILE\.cache\highlevelwar-point-ai\venv\Scripts\python.exe"
$data = 'AutoDoc/Temp/ai-training'
$base = "$data/teacher-forecasts"
$cache = 'Temp/point-imitation-forecasts'
$runDir = "$data/point-imitation-forecasts"
$teacher = 'Builds/CrownSimulatorForecast/CrownSimulator.exe'
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/collect.py $teacher $base --reference 'Builds/CrownSimulatorForecast/simulation-build.json' --seed 20262500 --games 128 --workers 4
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/prepare.py $base $cache --dev-games 16
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/train.py $cache $runDir --decoder staged --epochs 2 --batch-size 512 --seed 1741
```

新训练默认每批 512 条教师决策，可用 `--batch-size` 调整。训练集按洗牌后的分片和样本顺序连续组批，开发集按固定顺序单独组批。每遍只在所有分片结束后提交最后一个不足额的批次。模型处理当前批时，后台线程读取并整理下一批。CUDA 使用页锁定内存并异步传输到显卡，CPU 训练直接消费准备好的张量。

`best.pt` 是开发集完整命令匹配率最高一遍的权重，`latest.pt` 同时保存优化器、批大小、跨分片设置和已完成轮次。`metrics.json` 保存初始化对照、各遍损失与准确率，`split.json` 保存具体种子、样本量与数据指纹。`--resume --epochs 3` 从最近完整一遍继续到第三遍，沿用相同缓存、学习率和种子。省略批大小时从检查点恢复，旧版检查点沿用每个分片分别结算尾批的规则。离线完整匹配要求行动单位、落点、释放动作、模式及目标全部与教师一致。另报存在多种合法命令时的结果，以及教师攻击、治疗样本的结果。[训练入口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/train.py)

新训练默认采用 `staged` 分步解码。`--decoder joint` 以一个落点内最高的合法释放分数为该落点评分。推理和续训按权重中的格式号自动选择，旧版格式为 1，分步格式为 2。用 `evaluate` 可为两种权重补算同一开发集的阶段指标。`landingAfterCorrectUnit` 和 `actionAfterCorrectLanding` 统计模型自行走对前序步骤后的表现；`landingGivenTeacherUnit` 与 `actionGivenTeacherLanding` 固定教师的前序选择，分母为全部单位命令。`actionGivenMultiActionTeacherLanding` 仅统计教师落点有多个合法行为、模式或目标组合的命令。这些阶段指标都排除结束回合，行为项要求模式和目标同时正确。

在新的 Python 环境复现上述 GPU 配置，可先执行 `& $py -m pip install torch==2.10.0 --index-url https://download.pytorch.org/whl/cu128`，再执行 `& $py -m pip install -r Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/requirements.txt`。采集更多同版示范时，将 `$teacher` 指向与原批次配套的完整 Player 目录中的可执行文件。例如下列命令在单独的输出目录中生成并核验新种子。

```powershell
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/collect.py $teacher "$data/teacher-20276000" --reference "$base/audit/simulation-build.json" --seed 20276000 --games 100 --workers 4
```

**回放与配对实战。** 用 `predict` 在轨迹的指定版本仅凭行动前信息预测，并与记录作比较。用 `play` 启动独立无窗口 Player，通过仅绑定本机的 TCP 连接交换初始观察、合法候选及策略命令。实时推理支持按行动单位读取模拟器生成的紧凑候选块，把能力偏移和目标引用转换为局部窗口中的行号。跨出窗口的受影响单位仍附加在可见单位之后。训练和回放继续从原始合法动作构建相同输入。同一开局交换阵营控制权各打一次，对局文件头标记模型一侧和权重 SHA-256，`matches.json` 记录双方控制对照、结束原因、权重及构建版本。可用原有 `verify.mjs` 独立核验每条轨迹。[推理与配对对局](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)

```powershell
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py "$runDir/best.pt" predict "$base/episodes/episode-20262506.jsonl.gz" --revision 0
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py "$runDir/best.pt" --device cuda evaluate $cache
& $py Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py "$runDir/best.pt" play Builds/CrownSimulatorForecast/CrownSimulator.exe "$runDir/matches" --seed 20265001 --pairs 20
```

训练台可从已核验的教师回放准备样本，也可使用具名的样本缓存。旧训练台仍可读取原先归档的教师回放，攻击预览版从新采集的教师回放准备样本。创建模仿模型时可设置 `--width`、`--heads`、`--layers`。维度须能被头数整除，续训沿用检查点内的网络结构。[训练台](../../UI/transformer-console/transformer-console.md)

单位 token 使用行动前的 `acted` 字段区分已行动与未行动。模型可以选择原地待机。全场选兵和局部窗口的单位字段语义相同。旧编码缓存须从兼容的教师回放重新制备。旧布局的分步权重可用作新自对弈实验的起点，不能原地续训。开发集报告单位、落点、释放及完整决策准确率。[编码](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/encoding.py) · [指标](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/train.py)

配对验收自动选择 CUDA，无可用 CUDA 时使用 CPU。命令行可在 `play` 前传入 `--device cpu` 显式选择 CPU。两个设备都按就绪请求跨局合批。独立核验通过后，`evaluation.json` 记录胜负平、截断、完赛胜率、平均回合、均分，以及推理设备 `rolloutDevice`、实际分配的模拟器数 `rolloutWorkers` 和批次分布 `cudaRolloutBatches` 或 `cpuRolloutBatches`。批次分布的键为该批的实际请求数，值为出现次数。控制台使用 `--discard-replays`，汇总写出后清理原始回放，保留对局索引和核验结果。教师示范入口仍拒绝含模型控制标记的对局。[验收入口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/infer.py)

## 3. 所属GameStage

训练与回放是仓库内的 Python 命令行程序。实战由独立 Windows Player 的 `CrownPointSimulation` 运行。[模拟采集 Stage](../../GameStage/point-simulation/point-simulation.md)
