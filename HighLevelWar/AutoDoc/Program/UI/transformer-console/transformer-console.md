# Transformer 训练控制台

## 1. 核心数据来源

### 1.1 Component

控制台读取实验的 `config.json`、`summary.json` 和后台任务的 `status.json`。当前开局来自学习方的采样回调，已保存局数和代数来自成功发布的模型。对局由独立模拟器运行。[自对弈流程](../../Gameplay/point-selfplay/point-selfplay.md)

### 1.2 Csv和ScriptableObject配置项

当前无。工程内的训练源码和回放核验器位于 `Simulation/TransformerForecast~/`。实验默认写入 `AutoDoc/Temp/ai-training/`，每次任务的参数、进度和日志在 `Library/TransformerForecastConsole/<任务标识>/`。本机设置和上次任务标识保存在 `UserSettings/TransformerForecastConsole.json`。旧训练台使用独立的设置文件、后台进度目录和模拟器，两个版本可同时运行。

## 2. UI界面

### 2.1 关联界面Controller列表

Windows 上双击 [StartConsole.cmd](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/Desktop/StartConsole.cmd)，或打开编辑器菜单 `Crown/Transformer`。启动脚本调用本机 x64 .NET Framework MSBuild 增量构建项目，然后打开 WPF 桌面程序。构建日志存放在 `Library/TransformerForecastConsole/build.log`。构建后也可直接运行 `Builds/TransformerForecastConsole/CrownTransformerConsole.exe`。程序从所在目录查找工程，接受 `--project "工程目录"`，同一工程重复打开同版本会激活对应窗口。[桌面工程](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/Desktop/CrownTransformerConsole.csproj) · [Unity 菜单入口](../../../../Assets/Scripts/HighLevelWar/Editor/CrownTransformerWindow.cs)

构建支持系统安装的 .NET Framework 4.8 Targeting Pack。本机也可将微软引用程序集包里的 `build/.NETFramework/` 复制到 `Library/TransformerConsoleBuild/ReferenceAssemblies/`，由桌面工程自动识别。该缓存只在编译时使用。[微软 .NET Framework 4.8 引用程序集](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3)

“续训已有实验”按名称列出可续训的 PPO 实验。选定后，控制台会恢复该实验最新的模型、优化器和采样参数。如有随实验归档的模拟器，窗口会优先选用。可设置追加的偶数局数、训练设备及新开局种子下限。新训练和续训中，“训练设备”同时控制双方模型落子和 PPO 参数更新。“自动”在 CUDA 可用时使用 GPU，其余情况使用 CPU。

“从已有模型继续训练”按名称列出归档版本、实验最新代和分步模仿训练模型。直接放入 `Models/Transformer/` 的兼容 `.pt` 模型按文件名显示。选定名称后，点“从选定模型开始”，控制台以该权重初始化新实验，创建默认输出目录，并用新优化器自动运行指定局数。当前攻击预览版控制台按共享兵种与攻击类型的输入布局筛选可续训实验和样本缓存。兼容的旧分步权重可迁移到新实验，旧布局样本需从兼容的教师对局重新制备。可调整每代开局数、随机种子、学习率、训练遍数、批大小、PPO 裁剪、价值损失权重、目标 KL 和 GAE λ。没有可用模型或实验时，界面显示空列表和提示，训练按钮停用。“运行环境”可指定 Python、Node.js 和模拟器。Python 运行 PPO 训练。Node.js 用于教师数据和独立模拟验收的回放核验。[训练环境](../../Gameplay/point-imitation/point-imitation.md)

在运行进度区填写版本号并点“归档模型”，即可复制实验最新完成一代的权重。训练进行时取当前任务的实验，空闲时可在续训模式选择其他已有实验。归档位于 `Models/Transformer/version-<版本号>/`，其中 `version.json` 记录版本号、原实验、代号和权重摘要，`policy.pt` 可用于推理或新训练。每个版本号只能使用一次。

新训练与续训共用固定的 PPO 更新方式。模型前向使用 BF16 混合精度，批内输入补齐至最长序列。结束回合保留选兵和价值训练，跳过局部动作网络。使用 CUDA 训练时，显卡需要原生支持 BF16。[参数传递](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/Desktop/Training.cs)

“PPO 参数”中的“动作噪声（%）”设置每个选择步骤从合法候选均匀抽样的比重。填零可关闭噪声。续训显示实验保存的值，旧实验缺少此字段时显示零。[PPO 自对弈](../../Gameplay/point-selfplay/point-selfplay.md)

“模仿训练”按名称选择已核验的教师对局或当前布局的样本缓存。攻击预览版按回放索引识别格式 10、11 和 12 的教师对局。缺少行动前攻击预览的旧版回放需用新版模拟器重新采集。可设置模型维度、注意力头数、编码器层数、训练遍数、每批决策数、学习率及设备。每批决策数默认 512，可手动调整。训练器跨分片凑批并在后台预取下一批。维度须能被头数整除。控制台为教师对局准备样本并训练分步模型，模型生成后出现在名称列表。选中教师对局后可单独归档，在 `Models/Transformer/Teachers/<数据集名称>/` 保存原始回放、索引和构建记录。归档数据可直接选作训练来源。[模仿训练流程](../../Gameplay/point-imitation/point-imitation.md)

“模拟验收”按名称选择模型，以及另一个模型或兵种行为树作为对手。可设置开局数、种子和镜像开局。同一开局换边各打一局，两边的对局可同时进行，总共最多并行 16 局。两个训练台都在可用时自动使用 CUDA，同一冻结权重每批最多处理 16 条落子请求。进度条按已写出回放的局数逐局累计。对局结束后统一核验回放，再输出 `evaluation.json`、对局索引与核验结果。胜率按完赛局计算，截断单独统计。验收结果独立于训练，结果写出后清理原始对局回放。[配对验收流程](../../Gameplay/point-imitation/point-imitation.md)

### 2.2 每个Controller监听的Component变量

后台任务面板保留 PPO 的总局数、代数和保存进度。对弈中按实际结束局数更新进度，同时显示本代进行中的局数和学习方累计决策数。每局回放发布后，后台开始整理该局的训练样本。对弈结束后，界面显示正在整理本代训练样本。剩余样本汇总完毕后，界面显示优化批次进度。模仿训练显示样本准备的分片数和已完成遍数，另显示初始评估、训练及开发集评估各阶段已处理的决策数。每遍结束后显示开发集预测准确率、决策数、单位选择和动作类型准确率、最佳完整命令准确率及轮次。当前布局的动作类型准确率要求单位和动作类别同时正确。模拟验收显示胜率、胜负平、截断、平均回合与均分。PPO 在代际边界响应停止，模仿训练在样本准备或当前训练遍结束后响应停止。启动或运行失败时，窗口显示原因并提供完整日志。[后台任务入口](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/console_job.py)

### 2.3 不同Controller之间的跳转关系

后台任务遇到状态文件占用时会短暂重试，保留上一次进度并继续运行。终态在主状态文件持续占用时单独写出，控制台优先读取这一终态记录。

关闭桌面窗口或 Unity 后，独立的 Python 后台任务继续运行。重新打开同一工程的控制台会读取上次任务的进度和日志。后台进程意外退出时，已有实验可以从最后发布的一代继续。界面通过本地文件读取进度和日志，使用原生 WPF 文本框显示日志。[任务监控](../../../../Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/Desktop/TrainingJob.cs)

## 3. 所属GameStage

控制台是独立的 .NET Framework 4.8 Windows x64 工具。桌面源码位于 Unity 忽略的 `TransformerForecast~/Desktop/`，构建产物位于 `Builds/TransformerForecastConsole/`。对局由模拟器 Player 的 `CrownPointSimulation` 驱动。[模拟采集 Stage](../../GameStage/point-simulation/point-simulation.md)
