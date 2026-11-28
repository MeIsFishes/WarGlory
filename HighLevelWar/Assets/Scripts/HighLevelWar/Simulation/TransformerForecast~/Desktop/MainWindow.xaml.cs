using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Crown.Transformer
{
    public partial class MainWindow : Window
    {
        private readonly string project;
        private readonly DesktopState state;
        private TrainingSettings Settings { get { return state.settings; } }
        private RunConfig config;
        private JobStatus status;
        private bool loading = true;
        private bool archiving;
        private bool Busy { get { return state.job != null && (status == null || !status.Terminal); } }

        internal MainWindow(string root)
        {
            InitializeComponent();
            project = root;
            ProjectLabel.Text = new DirectoryInfo(root).Name;
            ProjectLabel.ToolTip = root;
            string file = Training.StatePath(root);
            try { if (File.Exists(file)) state = JsonFile.Read<DesktopState>(file); }
            catch (Exception e) { Notice.Text = "读取本机设置失败。" + e.Message; }
            if (state == null) state = new DesktopState();
            if (Settings == null) state.settings = TrainingSettings.Defaults(root);
            if (Settings.imitationBatchSize == Settings.imitationBatchDefault)
                Settings.imitationBatchSize = TrainingSettings.DefaultImitationBatchSize;
            Settings.imitationBatchDefault = TrainingSettings.DefaultImitationBatchSize;
            RefreshChoices();
            if (Settings.resume && Settings.run == null) Settings.resume = false;
            ShowSettings();
            ReadHistory();
            PhaseText.Text = "等待开始";
            Poll();
            loading = false;
            UpdateControls();
            Closing += delegate
            {
                ReadPaths();
                try { ReadNumbers(); } catch (FormatException) { /* Preserve the last usable values. */ }
                try { ReadAuxNumbers("imitation"); ReadAuxNumbers("evaluation"); } catch (FormatException) { }
                Save();
            };
        }

        private void ShowSettings()
        {
            ModeBox.SelectedIndex = Settings.resume ? 0 : 1;
            PlayerBox.Text = Settings.player ?? "";
            PythonBox.Text = Settings.python ?? "";
            NodeBox.Text = Settings.node ?? "";
            GamesBox.Text = Number(Settings.games);
            FloorBox.Text = Number(Settings.openingFloor);
            DeviceBox.SelectedIndex = Math.Max(0, Math.Min(2, Settings.device));
            WidthBox.Text = Number(Settings.width);
            HeadsBox.Text = Number(Settings.heads);
            LayersBox.Text = Number(Settings.layers);
            ImitationEpochsBox.Text = Number(Settings.imitationEpochs);
            ImitationBatchBox.Text = Number(Settings.imitationBatchSize);
            ImitationRateBox.Text = Number(Settings.imitationRate);
            ImitationDeviceBox.SelectedIndex = Math.Max(0, Math.Min(2, Settings.imitationDevice));
            EvaluationPairsBox.Text = Number(Settings.evaluationPairs);
            EvaluationSeedBox.Text = Number(Settings.evaluationSeed);
            MirrorBox.IsChecked = Settings.mirrorEvaluation;
        }

        private static string Number(double value) { return value.ToString("G15", CultureInfo.InvariantCulture); }

        private void ShowPpo()
        {
            bool saved = Settings.resume && config != null;
            PpoHint.Text = Settings.resume ? "续训沿用实验保存的参数。" : "每个开局换边对弈两次，再按代更新模型。";
            PpoGrid.Visibility = !Settings.resume || saved ? Visibility.Visible : Visibility.Collapsed;
            PpoGrid.IsEnabled = !Settings.resume && !Busy;
            PairsBox.Text = Number(saved ? config.pairs : Settings.pairs);
            FirstSeedBox.Text = Number(saved ? config.firstSeed : Settings.firstSeed);
            RandomSeedBox.Text = Number(saved ? config.randomSeed : Settings.randomSeed);
            RateBox.Text = Number(saved ? config.ppo["lr"] : Settings.learningRate);
            EpochsBox.Text = Number(saved ? config.ppo["epochs"] : Settings.epochs);
            BatchBox.Text = Number(saved ? config.ppo["batchSize"] : Settings.batchSize);
            ClipBox.Text = Number(saved ? config.ppo["clip"] : Settings.clip);
            double noise = Settings.actionNoise;
            if (saved) config.ppo.TryGetValue("actionNoise", out noise);
            ActionNoiseBox.Text = Number(noise * 100);
            ValueBox.Text = Number(saved ? config.ppo["valueWeight"] : Settings.valueWeight);
            KlBox.Text = Number(saved ? config.ppo["targetKL"] : Settings.targetKl);
            GaeBox.Text = Number(saved ? config.ppo["lambda"] : Settings.gaeLambda);
        }

        private void ReadHistory()
        {
            config = null;
            if (state.job == null) ScoreText.Text = "";
            if (Settings.resume) HistoryText.Text = "没有可续训的实验。";
            else ShowModelHint();
            try
            {
                if (Settings.resume && !string.IsNullOrWhiteSpace(Settings.run))
                {
                    config = Training.Config(project, Settings.run);
                    string file = Path.Combine(Training.Full(project, Settings.run), "summary.json");
                    var rounds = File.Exists(file) ? JsonFile.Read<RunSummary>(file).rounds : null;
                    HistoryText.Text = config.CanResume ? string.Format("已完成 {0} 代，累计 {1} 局",
                        rounds == null ? 0 : rounds.Length, rounds == null ? 0L : rounds.Sum(r => (long)r.pairs * 2))
                        : "此实验使用旧输入或旧奖励。可切换到「从已有模型继续训练」。";
                    if (state.job == null && rounds != null && rounds.Length != 0)
                    {
                        var last = rounds[rounds.Length - 1];
                        ScoreText.Text = Score(last.wins, last.losses, last.truncated, last.meanScore);
                    }
                }
                ShowPpo();
            }
            catch (Exception e)
            {
                config = null;
                HistoryText.Text = "读取实验配置失败。" + e.Message;
                ShowPpo();
            }
        }

        private void ShowModelHint()
        {
            HistoryText.Text = Settings.checkpoint == null ? "暂无可用模型。生成分步模仿权重，或将已有的兼容模型放入 Models/Transformer。" :
                "以所选模型开始新实验，自动创建输出目录。";
        }

        private void ReadPaths()
        {
            Settings.run = SelectedPath(RunBox);
            Settings.checkpoint = SelectedPath(WeightBox);
            Settings.python = PythonBox.Text.Trim();
            Settings.node = NodeBox.Text.Trim();
            Settings.player = PlayerBox.Text.Trim();
            Settings.device = DeviceBox.SelectedIndex;
            ReadAuxChoices();
        }

        private static string SelectedPath(ComboBox box)
        {
            var choice = box.SelectedItem as TrainingChoice;
            return choice == null ? null : choice.Path;
        }

        private void ReadAuxChoices()
        {
            Settings.imitationSource = SelectedPath(ImitationSourceBox);
            Settings.evaluationModel = SelectedPath(EvaluationModelBox);
            Settings.evaluationOpponent = SelectedPath(EvaluationOpponentBox);
        }

        private void ReadAuxNumbers(string kind)
        {
            if (kind == "imitation")
            {
                Settings.width = Integer(WidthBox, "模型维度");
                Settings.heads = Integer(HeadsBox, "注意力头数");
                Settings.layers = Integer(LayersBox, "编码器层数");
                Settings.imitationEpochs = Integer(ImitationEpochsBox, "训练遍数");
                Settings.imitationBatchSize = Integer(ImitationBatchBox, "每批决策数");
                Settings.imitationRate = Real(ImitationRateBox, "模仿训练学习率");
                Settings.imitationDevice = ImitationDeviceBox.SelectedIndex;
            }
            else
            {
                Settings.evaluationPairs = Integer(EvaluationPairsBox, "验收开局数");
                Settings.evaluationSeed = Integer(EvaluationSeedBox, "验收种子");
                Settings.mirrorEvaluation = MirrorBox.IsChecked == true;
            }
        }

        private static int Integer(TextBox field, string label)
        {
            int value;
            if (int.TryParse(field.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value)) return value;
            throw new FormatException(label + "需要填写整数。");
        }

        private static double Real(TextBox field, string label)
        {
            double value;
            if ((double.TryParse(field.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                 double.TryParse(field.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)) &&
                !double.IsNaN(value) && !double.IsInfinity(value)) return value;
            throw new FormatException(label + "需要填写有效数值。");
        }

        private void ReadNumbers()
        {
            Settings.games = Integer(GamesBox, "追加局数");
            Settings.openingFloor = Integer(FloorBox, "开局种子下限");
            if (Settings.resume) return;
            Settings.pairs = Integer(PairsBox, "每代开局数");
            Settings.firstSeed = Integer(FirstSeedBox, "首个开局种子");
            Settings.randomSeed = Integer(RandomSeedBox, "随机种子");
            Settings.learningRate = Real(RateBox, "学习率");
            Settings.epochs = Integer(EpochsBox, "每代遍数");
            Settings.batchSize = Integer(BatchBox, "每批决策数");
            Settings.clip = Real(ClipBox, "裁剪幅度");
            Settings.actionNoise = Real(ActionNoiseBox, "动作噪声") / 100;
            Settings.valueWeight = Real(ValueBox, "价值权重");
            Settings.targetKl = Real(KlBox, "目标 KL");
            Settings.gaeLambda = Real(GaeBox, "GAE λ");
        }

        private void Save()
        {
            try { JsonFile.Write(Training.StatePath(project), state); }
            catch (Exception e) { Notice.Text = "保存本机设置失败。" + e.Message; }
        }

        private void RefreshChoices()
        {
            bool wasLoading = loading;
            loading = true;
            try
            {
                string jobRun = state.job == null ? null : state.job.output;
                var runs = Training.RunDirectories(project, Settings.run, jobRun);
                var resumable = runs.Where(Training.CanResume)
                    .OrderByDescending(run => File.GetLastWriteTimeUtc(Path.Combine(run, "summary.json")))
                    .Select(run => new TrainingChoice(Path.GetFileName(run), run)).ToArray();
                var models = Training.ModelChoices(project, runs).ToArray();

                RunBox.ItemsSource = resumable;
                string selectedRun = string.IsNullOrWhiteSpace(Settings.run) ? null : Training.Full(project, Settings.run);
                RunBox.SelectedItem = resumable.FirstOrDefault(choice => string.Equals(choice.Path, selectedRun, StringComparison.OrdinalIgnoreCase))
                    ?? resumable.FirstOrDefault();
                Settings.run = SelectedPath(RunBox);

                WeightBox.ItemsSource = models;
                string selectedModel = string.IsNullOrWhiteSpace(Settings.checkpoint) ? null : Training.Full(project, Settings.checkpoint);
                WeightBox.SelectedItem = models.FirstOrDefault(choice => string.Equals(choice.Path, selectedModel, StringComparison.OrdinalIgnoreCase))
                    ?? models.FirstOrDefault();
                Settings.checkpoint = SelectedPath(WeightBox);
                SetChoices(ImitationSourceBox, Training.ImitationSources(project, runs).ToArray(), Settings.imitationSource);
                SetChoices(EvaluationModelBox, models, Settings.evaluationModel);
                var opponents = new[] { new TrainingChoice("兵种行为树", null) }.Concat(models).ToArray();
                SetChoices(EvaluationOpponentBox, opponents, Settings.evaluationOpponent);
                ReadAuxChoices();
            }
            finally { loading = wasLoading; }
        }

        private static void SetChoices(ComboBox box, TrainingChoice[] choices, string selected)
        {
            box.ItemsSource = choices;
            box.SelectedItem = choices.FirstOrDefault(choice => string.Equals(choice.Path, selected, StringComparison.OrdinalIgnoreCase))
                ?? choices.FirstOrDefault();
        }

        private void ModeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loading || Busy) return;
            bool resume = ModeBox.SelectedIndex == 0;
            if (resume == Settings.resume) return;
            try
            {
                ReadPaths();
                try { ReadNumbers(); } catch (FormatException) { }
                Settings.resume = resume;
                RefreshChoices();
                Settings.player = Training.PreferredPlayer(project, resume ? Settings.run : null);
                Notice.Text = "";
                ModeBox.SelectedIndex = resume ? 0 : 1;
                PlayerBox.Text = Settings.player;
                DeviceBox.SelectedIndex = Settings.device;
                ReadHistory();
                UpdateControls();
            }
            catch (Exception error) { Notice.Text = error.Message; }
        }

        private void ChoicesOpened(object sender, EventArgs e)
        {
            string previousRun = Settings.run;
            RefreshChoices();
            if (Settings.resume && previousRun != Settings.run)
            {
                PlayerBox.Text = Settings.player = Training.PreferredPlayer(project, Settings.run);
                ReadHistory();
            }
            if (!Settings.resume) ShowModelHint();
            UpdateControls();
        }

        private void ChoiceChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loading || Busy) return;
            ReadPaths();
            if (sender == RunBox && Settings.resume)
            {
                PlayerBox.Text = Settings.player = Training.PreferredPlayer(project, Settings.run);
                ReadHistory();
            }
            if (sender == WeightBox && !Settings.resume) ShowModelHint();
            UpdateControls();
        }

        private void AuxChoiceChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loading || Busy) return;
            ReadAuxChoices();
            UpdateControls();
        }

        private void TabChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loading && e.Source == SettingsTabs) UpdateControls();
        }

        private string SelectedWorkflow()
        {
            if (SettingsTabs.SelectedItem == ImitationTab) return "imitation";
            if (SettingsTabs.SelectedItem == EvaluationTab) return "evaluation";
            return "ppo";
        }

        private void Browse(object sender, RoutedEventArgs e)
        {
            var box = (TextBox)FindName((string)((Button)sender).Tag);
            try
            {
                string path = Training.Full(project, box.Text.Trim());
                string parent = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                var dialog = new OpenFileDialog { InitialDirectory = Directory.Exists(parent) ? parent : project,
                    Filter = "可执行文件 (*.exe)|*.exe" };
                if (dialog.ShowDialog(this) == true) box.Text = dialog.FileName;
            }
            catch (Exception error) { Notice.Text = error.Message; }
        }

        private void StartTraining(object sender, RoutedEventArgs e)
        {
            if (Busy) return;
            try
            {
                ReadPaths();
                string kind = SelectedWorkflow();
                if (kind == "ppo")
                {
                    ReadNumbers();
                    if (!Settings.resume) Settings.output = Training.NewOutput(project);
                    state.job = TrainingJob.Start(project, Settings);
                }
                else
                {
                    ReadAuxNumbers(kind);
                    string output = Training.NewOutput(project, kind);
                    string[] args = kind == "imitation" ? Settings.ImitationArguments(output) : Settings.EvaluationArguments(project, output);
                    state.job = TrainingJob.Start(project, Settings, kind, args, output);
                }
                status = null;
                Notice.Text = ScoreText.Text = LogText.Text = "";
                CountText.Text = "";
                Progress.Value = 0;
                StagePanel.Visibility = Visibility.Collapsed;
                Save();
                UpdateControls();
                Poll();
            }
            catch (Exception error) { Notice.Text = error.Message; }
        }

        private void StopTraining(object sender, RoutedEventArgs e)
        {
            if (!Busy || state.job.kind == "evaluation") return;
            try
            {
                File.WriteAllText(Path.Combine(state.job.folder, "stop"), "", JsonFile.Utf8);
                UpdateControls();
            }
            catch (Exception error) { Notice.Text = error.Message; }
        }

        private void UpdateControls()
        {
            ResumePanel.Visibility = Settings.resume ? Visibility.Visible : Visibility.Collapsed;
            NewPanel.Visibility = Settings.resume ? Visibility.Collapsed : Visibility.Visible;
            string workflow = SelectedWorkflow();
            bool imitation = workflow == "imitation", evaluation = workflow == "evaluation";
            StartButton.Content = imitation ? "开始模仿训练" : evaluation ? "开始模拟验收" :
                Settings.resume ? "开始续训" : "从选定模型开始";
            ExperimentPanel.IsEnabled = EnvironmentPanel.IsEnabled = ImitationPanel.IsEnabled = EvaluationPanel.IsEnabled = !Busy;
            StartButton.IsEnabled = !Busy && (imitation ? Settings.imitationSource != null :
                evaluation ? Settings.evaluationModel != null : Settings.resume ? Settings.run != null : Settings.checkpoint != null);
            ImitationHint.Text = Settings.imitationSource == null ? "暂无已核验的教师对局或样本缓存。" :
                "新模型采用指定结构。维度必须能被注意力头数整除。";
            TeacherArchiveButton.IsEnabled = !Busy && !archiving && Training.IsTeacherSource(Settings.imitationSource) &&
                !Directory.Exists(Path.Combine(Training.TeacherArchives(project), Path.GetFileName(Settings.imitationSource)));
            PpoGrid.IsEnabled = !Busy && !Settings.resume;
            bool stopping = Busy && File.Exists(Path.Combine(state.job.folder, "stop"));
            bool imitationJob = Busy && state.job.kind == "imitation";
            StopButton.Content = stopping ? "已请求停止" : imitationJob ? "当前阶段结束后停止" : "本代保存后停止";
            StopButton.Visibility = Busy && state.job.kind == "evaluation" ? Visibility.Collapsed : Visibility.Visible;
            StopButton.IsEnabled = Busy && !stopping && state.job.kind != "evaluation";
            LogButton.IsEnabled = state.job != null && File.Exists(Path.Combine(state.job.folder, "console.log"));
            string output = OutputPath();
            OutputButton.IsEnabled = output != null && Directory.Exists(output);
            string archiveRun = ArchiveRun();
            ArchiveButton.ToolTip = archiveRun;
            bool hasModel = Busy ? status != null && status.savedGeneration > 0 : Training.HasPublishedModel(archiveRun);
            ArchiveButton.IsEnabled = VersionBox.IsEnabled = !archiving && hasModel;
            if (output != null && !string.Equals(JobName.ToolTip as string, output, StringComparison.Ordinal))
            {
                JobName.Text = Path.GetFileName(output.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                JobName.ToolTip = output;
            }
            if (output == null) { JobName.Text = ""; JobName.ToolTip = null; }
        }

        private async void ArchiveTeacher(object sender, RoutedEventArgs e)
        {
            string source = Settings.imitationSource;
            archiving = true;
            TeacherArchiveStatus.Text = "";
            Notice.Text = "";
            UpdateControls();
            try
            {
                string destination = await Task.Run(() => Training.ArchiveTeacher(project, source));
                Settings.imitationSource = destination;
                RefreshChoices();
                TeacherArchiveStatus.Text = "已归档";
                TeacherArchiveStatus.ToolTip = destination;
            }
            catch (Exception error) { Notice.Text = error.Message; }
            finally
            {
                archiving = false;
                UpdateControls();
            }
        }

        private string ArchiveRun()
        {
            if (!Busy && Settings.resume && !string.IsNullOrWhiteSpace(Settings.run))
            {
                try { return Training.Full(project, Settings.run); }
                catch (ArgumentException) { return null; }
            }
            return OutputPath();
        }

        private async void ArchiveModel(object sender, RoutedEventArgs e)
        {
            string run = ArchiveRun();
            string version = VersionBox.Text.Trim();
            archiving = true;
            ArchiveStatus.Text = "";
            Notice.Text = "";
            UpdateControls();
            try
            {
                string model = await Task.Run(() => Training.Archive(project, run, version));
                ArchiveStatus.Text = "已归档 " + version;
                ArchiveStatus.ToolTip = model;
                VersionBox.Clear();
                RefreshChoices();
            }
            catch (Exception error) { Notice.Text = error.Message; }
            finally
            {
                archiving = false;
                UpdateControls();
            }
        }

        private string OutputPath()
        {
            if (state.job != null) return state.job.output;
            string path = Settings.resume ? Settings.run : Settings.output;
            try { return string.IsNullOrWhiteSpace(path) ? null : Training.Full(project, path); }
            catch (ArgumentException) { return null; }
        }

        internal void Poll()
        {
            if (!Busy) return;
            try
            {
                JobStatus current = state.job.Poll();
                bool saved = status == null || status.savedGeneration != current.savedGeneration;
                status = current;
                if (state.job.IsPpo && !Settings.resume && status.targetGames > 0 && !string.IsNullOrWhiteSpace(Settings.output) &&
                    string.Equals(Training.Full(project, Settings.output), state.job.output, StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(Path.Combine(state.job.output, "config.json")))
                {
                    Settings.resume = true;
                    Settings.run = state.job.output;
                    RefreshChoices();
                    string archived = Path.Combine(Settings.run, "runtime/CrownSimulatorForecast/CrownSimulator.exe");
                    if (File.Exists(archived)) Settings.player = PlayerBox.Text = archived;
                    ModeBox.SelectedIndex = 0;
                    Save();
                    saved = true;
                }
                if (state.job.IsPpo && saved && Settings.resume) ReadHistory();
                PhaseText.Text = Phase(status);
                ShowTrainingStage();
                if (state.job.IsPpo)
                {
                    int target = Math.Max(0, status.targetGames - status.startGames);
                    Progress.Maximum = Math.Max(1, target);
                    Progress.Value = Math.Min(target, status.Played);
                    CountText.Text = target == 0 ? "" : string.Format("本次已对弈 {0} / {1} 局\n已保存第 {2} 代，累计 {3} 局",
                        status.Played, target, status.savedGeneration, status.savedGames);
                    if (status.wins.HasValue) ScoreText.Text = Score(status.wins.Value, status.losses ?? 0, status.truncated ?? 0, status.meanScore);
                }
                else
                {
                    ShowAuxStatus();
                    if (status.Terminal) RefreshChoices();
                }
                if (!string.IsNullOrEmpty(status.error)) Notice.Text = status.error;
                string log = state.job.Tail();
                if (LogText.Text != log) { LogText.Text = log; LogText.ScrollToEnd(); }
                UpdateControls();
            }
            catch (Exception e) { Notice.Text = "读取任务状态失败。" + e.Message; }
        }

        private void ShowTrainingStage()
        {
            bool playing = status.phase == "playing" && status.gameDecisions.HasValue;
            bool counted = (status.phase == "optimizing" || status.phase == "imitation-baseline" ||
                            status.phase == "imitating" || status.phase == "imitation-validating") && status.stageTotal > 0;
            StagePanel.Visibility = playing || counted ? Visibility.Visible : Visibility.Collapsed;
            StageProgress.IsIndeterminate = playing;
            if (playing)
            {
                StageText.Text = string.Format(status.roundCompleted.HasValue ? "本代学习方已作出 {0:N0} 次决策" :
                                               "本局学习方已作出 {0:N0} 次决策", status.gameDecisions.Value);
            }
            else if (counted)
            {
                StageProgress.Maximum = status.stageTotal;
                StageProgress.Value = Math.Min(status.stageDone, status.stageTotal);
                string progress = string.Format("{0:N0} / {1:N0}", status.stageDone, status.stageTotal);
                if (status.stageUnit == "replay-batches")
                    StageText.Text = "复算采样概率 · " + progress + " 批";
                else if (status.stageUnit == "optimizer-batches")
                    StageText.Text = string.Format("第 {0} 遍（最多 {1} 遍）· {2} 批",
                                                  status.stageEpoch, status.stageEpochs, progress);
                else
                    StageText.Text = (status.stageEpoch > 0 ? "第 " + status.stageEpoch + " 遍 · " : "") + progress + " 条决策";
            }
        }

        private void ShowAuxStatus()
        {
            Progress.Maximum = Math.Max(1, status.workTotal);
            Progress.Value = Math.Min(status.workDone, Progress.Maximum);
            bool imitation = state.job.kind == "imitation";
            string unit = status.workUnit == "shards" || status.phase == "preparing-imitation" ? "样本分片" : "训练遍";
            string countFormat = imitation ? "{0:N0} / {1:N0} {2}" : "已完成 {0:N0} / {1:N0} 局";
            CountText.Text = status.workTotal == 0 ? "" : string.Format(countFormat, status.workDone, status.workTotal, unit);
            if (imitation && status.accuracy.HasValue)
            {
                ScoreText.Text = string.Format("开发集预测准确率 {0:P2}  ·  损失 {1:F4}", status.accuracy, status.devLoss);
                if (status.bestAccuracy.HasValue)
                    ScoreText.Text += string.Format("\n完整命令 · {0} 条决策  ·  最佳 {1:P2}（第 {2} 遍）\n单位选择 {3}  ·  动作类型 {4}",
                        status.devSamples, status.bestAccuracy, status.bestEpoch, Percent(status.unitAccuracy), Percent(status.actionKindAccuracy));
            }
            if (!imitation && status.games > 0)
                ScoreText.Text = string.Format("胜率 {0}（{1} 局完赛）\n{2} 胜  {3} 负  {4} 平  {5} 截断\n平均 {6:F1} 回合  ·  均分 {7}",
                    Percent(status.winRate), status.completed,
                    status.wins, status.losses, status.draws, status.truncated, status.meanRounds,
                    status.meanScore.HasValue ? status.meanScore.Value.ToString("F3") : "—");
        }

        private static string Percent(double? value) { return value.HasValue ? value.Value.ToString("P2") : "—"; }

        private static string Score(int wins, int losses, int truncated, double? average)
        {
            return string.Format("最近一代  {0} 胜  {1} 负  {2} 截断  ·  均分 {3}",
                wins, losses, truncated, average.HasValue ? average.Value.ToString("F3", CultureInfo.CurrentCulture) : "—");
        }

        private static string Phase(JobStatus s)
        {
            switch (s.phase)
            {
                case "ready": return "已核对训练配置";
                case "playing": return s.roundCompleted.HasValue ?
                    string.Format("第 {0} 代自对弈 · 已完成 {1} / {2} 局 · {3} 局进行中", s.generation, s.roundCompleted, s.roundGames, s.activeGames) :
                    string.Format("第 {0} 代自对弈 · 第 {1} / {2} 局", s.generation, s.game, s.roundGames);
                case "assembling": return "正在整理第 " + s.generation + " 代训练样本";
                case "verifying": return "正在核验第 " + s.generation + " 代回放";
                case "optimizing": return "正在更新第 " + s.generation + " 代模型";
                case "saved": return "已保存本代模型";
                case "preparing-imitation": return "正在核验并编码教师对局";
                case "imitation-baseline": return "正在计算模仿训练的初始指标";
                case "imitating": return "正在进行模仿训练";
                case "imitation-validating": return "正在评估模仿模型";
                case "imitation-saved": return "已保存模仿训练权重";
                case "evaluating": return "正在运行换边验收";
                case "evaluation-verifying": return "正在核验验收回放";
                case "evaluation-saved": return "已计算验收结果";
                case "finished": return "任务完成";
                case "stopped": return "已按请求停止";
                case "failed": return "训练失败";
                case "interrupted": return "训练中断";
                default: return "正在启动并校验实验";
            }
        }

        private void OpenLog(object sender, RoutedEventArgs e) { if (state.job != null) Open(Path.Combine(state.job.folder, "console.log")); }
        private void OpenOutput(object sender, RoutedEventArgs e) { Open(OutputPath()); }

        private void Open(string path)
        {
            try
            {
                if (path == null) return;
                using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })) { }
            }
            catch (Exception error) { Notice.Text = error.Message; }
        }
    }
}
