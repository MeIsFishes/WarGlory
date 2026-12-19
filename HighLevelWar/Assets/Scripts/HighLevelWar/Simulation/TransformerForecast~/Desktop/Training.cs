using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Crown.Transformer
{
    internal static class JsonFile
    {
        internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        internal static T Read<T>(string path)
        {
            string json;
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(file, Utf8))
                json = reader.ReadToEnd();
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<T>(json);
        }

        internal static void Write(string path, object value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, new JavaScriptSerializer().Serialize(value), Utf8);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    internal sealed class DesktopState
    {
        public TrainingSettings settings { get; set; }
        public TrainingJob job { get; set; }
    }

    internal sealed class RunConfig
    {
        public int format { get; set; }
        public int pairs { get; set; }
        public int firstSeed { get; set; }
        public int randomSeed { get; set; }
        public int trainingRewardVersion { get; set; }
        public string inputLayout { get; set; }
        public Dictionary<string, string> build { get; set; }
        public Dictionary<string, double> ppo { get; set; }
        internal const int RewardVersion = 3;
        internal const string InputLayout = "board-selection-local10-shared-forecasts-v3";
        internal bool CanResume { get { return format == 2 && inputLayout == InputLayout && trainingRewardVersion == RewardVersion; } }
    }

    internal sealed class Generation
    {
        public int generation { get; set; }
        public string checkpointSha256 { get; set; }
        public int pairs { get; set; }
        public int wins { get; set; }
        public int losses { get; set; }
        public int truncated { get; set; }
        public double? meanScore { get; set; }
    }

    internal sealed class RunSummary
    {
        public Generation[] rounds { get; set; }
    }

    internal sealed class TrainingChoice
    {
        public string Name { get; private set; }
        public string Path { get; private set; }

        internal TrainingChoice(string name, string path)
        {
            Name = name;
            Path = path;
        }
    }

    internal static class Training
    {
        internal static string Worker(string root)
        {
            return Path.Combine(root, "Assets/Scripts/HighLevelWar/Simulation/TransformerForecast~/console_job.py");
        }

        internal static string Runs(string root) { return Path.Combine(root, "AutoDoc/Temp/ai-training"); }
        internal static string Archives(string root) { return Path.Combine(root, "Models", "Transformer"); }
        internal static string TeacherArchives(string root) { return Path.Combine(Archives(root), "Teachers"); }
        internal static string NewOutput(string root, string kind = "ppo")
        {
            return Path.Combine(Runs(root), "point-" + kind + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        }
        internal static string StatePath(string root) { return Path.Combine(root, "UserSettings/TransformerForecastConsole.json"); }
        internal static string Full(string root, string path) { return Path.GetFullPath(Path.Combine(root, path)); }

        internal static string PreferredPlayer(string root, string run)
        {
            if (!string.IsNullOrWhiteSpace(run))
            {
                string archived = Path.Combine(Full(root, run), "runtime/CrownSimulatorForecast/CrownSimulator.exe");
                if (File.Exists(archived)) return archived;
            }
            return Full(root, "Builds/CrownSimulatorForecast/CrownSimulator.exe");
        }

        internal static string[] RunDirectories(string root, params string[] remembered)
        {
            string folder = Runs(root);
            var runs = Directory.Exists(folder) ? Directory.EnumerateDirectories(folder) : Enumerable.Empty<string>();
            return runs.Concat(remembered.Where(path => !string.IsNullOrWhiteSpace(path))
                                         .Select(path => Path.Combine(root, path)).Where(Directory.Exists).Select(Path.GetFullPath))
                       .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal static bool CanResume(string run)
        {
            if (!File.Exists(Path.Combine(run, "initial.pt")) || !File.Exists(Path.Combine(run, "config.json"))) return false;
            try
            {
                if (!Config(run, run).CanResume) return false;
                string latest = LatestRound(run);
                return latest == null || (File.Exists(Path.Combine(latest, "policy.pt")) &&
                                          File.Exists(Path.Combine(latest, "optimizer.pt")));
            }
            catch (IOException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (ArgumentException) { return false; }
        }

        internal static IEnumerable<TrainingChoice> ModelChoices(string root, IEnumerable<string> runs)
        {
            string archives = Archives(root);
            if (Directory.Exists(archives))
            {
                foreach (string directory in Directory.EnumerateDirectories(archives, "version-*").OrderByDescending(Directory.GetLastWriteTimeUtc))
                {
                    string model = Path.Combine(directory, "policy.pt");
                    string version = Path.GetFileName(directory).Substring("version-".Length);
                    if (version.Length > 0 && File.Exists(model) && File.Exists(Path.Combine(directory, "version.json")))
                        yield return new TrainingChoice("归档 · " + version, model);
                }
                foreach (string model in Directory.EnumerateFiles(archives, "*.pt").OrderBy(Path.GetFileName))
                    yield return new TrainingChoice("模型 · " + Path.GetFileNameWithoutExtension(model), model);
            }
            foreach (string run in runs.OrderByDescending(Path.GetFileName))
            {
                string name = Path.GetFileName(run);
                string latest = LatestRound(run);
                string policy = latest == null ? null : Path.Combine(latest, "policy.pt");
                if (File.Exists(policy))
                    yield return new TrainingChoice(name + " · " + Path.GetFileName(latest), policy);
                string best = Path.Combine(run, "best.pt");
                if (File.Exists(best) && IsStagedImitation(run))
                    yield return new TrainingChoice("模仿训练 · " + name, best);
            }
        }

        internal static IEnumerable<TrainingChoice> ImitationSources(string root, IEnumerable<string> runs)
        {
            string teachers = TeacherArchives(root);
            if (Directory.Exists(teachers))
                foreach (string folder in Directory.EnumerateDirectories(teachers).OrderBy(Path.GetFileName))
                    if (!Path.GetFileName(folder).StartsWith(".archive-", StringComparison.Ordinal) && IsTeacherSource(folder))
                        yield return new TrainingChoice("教师归档 · " + Path.GetFileName(folder), folder);
            string caches = Path.Combine(root, "Temp");
            var cacheFolders = Directory.Exists(caches) ? Directory.EnumerateDirectories(caches) : Enumerable.Empty<string>();
            foreach (string folder in runs.Concat(cacheFolders).OrderBy(Path.GetFileName))
            {
                if (File.Exists(Path.Combine(folder, "manifest.json")))
                {
                    var manifest = ReadCatalog(Path.Combine(folder, "manifest.json"));
                    object layout, rewardVersion;
                    if (manifest != null && manifest.TryGetValue("inputLayout", out layout) && (layout as string) == RunConfig.InputLayout &&
                        manifest.TryGetValue("trainingRewardVersion", out rewardVersion) && Equals(rewardVersion, RunConfig.RewardVersion))
                        yield return new TrainingChoice("样本缓存 · " + Path.GetFileName(folder), folder);
                }
                else if (IsTeacherSource(folder))
                    yield return new TrainingChoice(Path.GetFileName(folder), folder);
            }
        }

        internal static bool IsTeacherSource(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !File.Exists(Path.Combine(folder, "audit/simulation-build.json")) ||
                !Directory.Exists(Path.Combine(folder, "episodes"))) return false;
            string index = Path.Combine(folder, "audit/episodes-index.jsonl");
            if (!File.Exists(index)) return false;
            try
            {
                string first = File.ReadLines(index, JsonFile.Utf8).FirstOrDefault();
                if (string.IsNullOrEmpty(first)) return false;
                var row = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(first);
                object schema;
                // Match TRAINING_REPLAY_SCHEMAS in replay.py.
                return row != null && row.TryGetValue("schema", out schema) &&
                    (Equals(schema, 10) || Equals(schema, 11) || Equals(schema, 12));
            }
            catch (IOException) { return false; }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        internal static string ArchiveTeacher(string root, string source)
        {
            if (!IsTeacherSource(source)) throw new IOException("请选择包含原始回放的教师对局。");
            string archives = TeacherArchives(root);
            string destination = Path.Combine(archives, Path.GetFileName(source));
            if (Directory.Exists(destination)) throw new IOException("同名教师对局已归档。");
            string staging = Path.Combine(archives, ".archive-" + Guid.NewGuid().ToString("N"));
            // Publish only complete data and keep the original source usable.
            string[] folders = { "audit", "episodes" };
            try
            {
                string audit = Path.Combine(staging, "audit");
                Directory.CreateDirectory(audit);
                foreach (string file in Directory.EnumerateFiles(Path.Combine(source, "audit")))
                    File.Copy(file, Path.Combine(audit, Path.GetFileName(file)));

                string episodes = Path.Combine(staging, "episodes");
                Directory.CreateDirectory(episodes);
                var serializer = new JavaScriptSerializer();
                int count = 0;
                foreach (string line in File.ReadLines(Path.Combine(audit, "episodes-index.jsonl"), JsonFile.Utf8))
                {
                    var row = serializer.Deserialize<Dictionary<string, object>>(line);
                    string name = row["file"] as string;
                    if (string.IsNullOrEmpty(name) || name != Path.GetFileName(name) ||
                        !name.EndsWith(".jsonl.gz", StringComparison.Ordinal))
                        throw new InvalidDataException("教师对局索引含有无效的回放名称。");
                    File.Copy(Path.Combine(source, "episodes", name), Path.Combine(episodes, name));
                    count++;
                }
                if (count == 0) throw new InvalidDataException("教师对局索引为空。");
                Directory.Move(staging, destination);
                return destination;
            }
            finally
            {
                if (Directory.Exists(staging))
                {
                    foreach (string folder in folders)
                    {
                        string target = Path.Combine(staging, folder);
                        if (!Directory.Exists(target)) continue;
                        foreach (string file in Directory.EnumerateFiles(target)) File.Delete(file);
                        Directory.Delete(target);
                    }
                    Directory.Delete(staging);
                }
            }
        }

        private static bool IsStagedImitation(string run)
        {
            var metrics = ReadCatalog(Path.Combine(run, "metrics.json"));
            object decoder;
            return metrics != null && metrics.TryGetValue("decoder", out decoder) && (decoder as string) == "staged";
        }

        private static Dictionary<string, object> ReadCatalog(string path)
        {
            try
            {
                return JsonFile.Read<Dictionary<string, object>>(path);
            }
            catch (IOException) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (ArgumentException) { return null; }
        }

        private static string LatestRound(string run)
        {
            return Directory.EnumerateDirectories(run, "round-*").Select(directory =>
            {
                int generation;
                return new { directory, generation = int.TryParse(Path.GetFileName(directory).Substring(6), out generation) ? generation : 0 };
            }).Where(round => round.generation > 0 && File.Exists(Path.Combine(round.directory, "metrics.json")))
              .OrderByDescending(round => round.generation).Select(round => round.directory).FirstOrDefault();
        }

        internal static bool HasPublishedModel(string run)
        {
            if (!Directory.Exists(run)) return false;
            string latest = LatestRound(run);
            return latest != null && File.Exists(Path.Combine(latest, "policy.pt"));
        }

        internal static string Archive(string root, string run, string version)
        {
            if (!Regex.IsMatch(version, @"\A[A-Za-z0-9](?:[A-Za-z0-9._-]{0,62}[A-Za-z0-9])?\z"))
                throw new FormatException("版本号须为 1 到 64 个字符，以英文字母或数字开头和结尾，可使用点、连字符和下划线。");
            if (string.IsNullOrWhiteSpace(run) || !Directory.Exists(run))
                throw new IOException("请选择包含已完成模型的实验。");
            string round = LatestRound(run);
            if (round == null) throw new IOException("还没有可归档的已完成模型。");
            var metrics = JsonFile.Read<Generation>(Path.Combine(round, "metrics.json"));
            string archives = Archives(root);
            string destination = Path.Combine(archives, "version-" + version);
            if (Directory.Exists(destination) || File.Exists(destination))
                throw new IOException("这个版本号已存在，请填写不同的版本号。");
            string staging = Path.Combine(archives, ".archive-" + Guid.NewGuid().ToString("N"));
            string model = Path.Combine(staging, "policy.pt");
            string metadata = Path.Combine(staging, "version.json");
            try
            {
                using (var source = new FileStream(Path.Combine(round, "policy.pt"), FileMode.Open, FileAccess.Read,
                                                   FileShare.Read | FileShare.Delete))
                {
                    Directory.CreateDirectory(staging);
                    using (var target = File.Create(model)) source.CopyTo(target);
                }
                string hash;
                using (var file = File.OpenRead(model))
                using (var sha = SHA256.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
                if (metrics.generation <= 0 || hash != metrics.checkpointSha256)
                    throw new InvalidDataException("权重与该代训练记录不匹配。");
                JsonFile.Write(metadata, new { version, generation = metrics.generation, checkpointSha256 = hash,
                                               sourceExperiment = Path.GetFileName(run.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) });
                Directory.Move(staging, destination);
                return Path.Combine(destination, "policy.pt");
            }
            catch (FileNotFoundException)
            {
                throw new IOException("模型可能刚完成换代，请重新归档。");
            }
            finally
            {
                if (Directory.Exists(staging))
                {
                    File.Delete(model);
                    File.Delete(metadata);
                    Directory.Delete(staging);
                }
            }
        }

        internal static RunConfig Config(string root, string run)
        {
            string path = Path.Combine(Full(root, run), "config.json");
            var config = JsonFile.Read<RunConfig>(path);
            if (config == null || config.pairs <= 0 || config.ppo == null || config.build == null)
                throw new InvalidDataException("这个目录没有有效的 PPO 实验配置。");
            return config;
        }
    }

    internal sealed class TrainingSettings
    {
        internal const int DefaultImitationBatchSize = 512;
        // The field names also accept preferences saved by the original Unity window.
        public bool resume;
        public string run, output, checkpoint, player, python, node;
        public int games = 24, pairs = 12, firstSeed = 20281000, randomSeed = 31415, openingFloor;
        public int epochs = 2, batchSize = 128, device;
        public double learningRate = 0.000015, clip = 0.2, valueWeight = 0.5, targetKl = 0.025, gaeLambda = 0.97;
        public double actionNoise = 0.05;
        public string imitationSource, evaluationModel, evaluationOpponent;
        public int imitationEpochs = 2, imitationBatchSize = DefaultImitationBatchSize, imitationDevice;
        public int imitationBatchDefault = 128; // Older preferences saved this default without a separate field.
        public int width = 128, heads = 4, layers = 4;
        public double imitationRate = 0.00035;
        public int evaluationPairs = 12, evaluationSeed = 22000000;
        public bool mirrorEvaluation;

        internal static TrainingSettings Defaults(string root)
        {
            var s = new TrainingSettings();
            s.run = Training.RunDirectories(root).Where(Training.CanResume)
                .OrderByDescending(d => File.GetLastWriteTimeUtc(Path.Combine(d, "summary.json"))).FirstOrDefault();
            s.resume = s.run != null;
            string venv = Environment.GetEnvironmentVariable("VIRTUAL_ENV");
            if (string.IsNullOrEmpty(venv) || !File.Exists(Path.Combine(venv, "Scripts/python.exe")))
                venv = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache/highlevelwar-point-ai/venv");
            s.python = Path.Combine(venv, "Scripts/python.exe");
            s.node = Environment.GetEnvironmentVariable("CROWN_VERIFY_NODE");
            if (string.IsNullOrEmpty(s.node) || !File.Exists(s.node))
            {
                string paths = Environment.GetEnvironmentVariable("PATH") + Path.PathSeparator +
                               Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User);
                s.node = paths.Split(Path.PathSeparator).Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => Path.Combine(Environment.ExpandEnvironmentVariables(p.Trim().Trim('"')), "node.exe")).FirstOrDefault(File.Exists);
            }
            s.output = Training.NewOutput(root);
            s.player = Training.PreferredPlayer(root, s.run);
            return s;
        }

        internal string[] Arguments(string root)
        {
            string selected = resume ? run : output;
            if (string.IsNullOrWhiteSpace(selected)) throw new IOException("请选择实验输出目录。");
            string destination = Training.Full(root, selected).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string assets = Training.Full(root, "Assets");
            if (destination.Equals(assets, StringComparison.OrdinalIgnoreCase) ||
                destination.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("训练输出目录必须位于 Assets 之外。");
            string weights = RequiredFile(root, resume ? Path.Combine(destination, "initial.pt") : checkpoint, "起始模型");
            string simulator = RequiredFile(root, player, "模拟器");
            string manifest = RequiredFile(root, Path.Combine(Path.GetDirectoryName(simulator), "simulation-build.json"), "模拟器构建清单");
            if (games < 2 || games % 2 != 0) throw new ArgumentException("追加局数必须是正偶数，每个开局换边对弈两次。");
            if (openingFloor < 0) throw new ArgumentException("开局种子下限必须大于或等于零。");
            var args = new List<string> { weights, simulator, destination };
            Add(args, "--additional-games", games);
            Add(args, "--opening-floor", openingFloor);
            AddDevice(args, device);
            if (resume)
            {
                var config = Training.Config(root, destination);
                if (!config.CanResume) throw new IOException("这个实验使用旧输入或旧奖励，请从其分步权重新建实验。");
                var build = JsonFile.Read<Dictionary<string, string>>(manifest);
                if (build == null || build.Count != config.build.Count || config.build.Except(build).Any())
                    throw new IOException("所选模拟器与实验的构建指纹不同，请选择该实验归档的模拟器。");
                args.Add("--resume");
            }
            else
            {
                if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any(p => Path.GetFileName(p) != ".training.lock"))
                    throw new IOException("新实验需要一个空目录。");
                if (pairs < 1 || firstSeed < 0 || randomSeed < 0 || epochs < 1 || batchSize < 1 ||
                    !(learningRate > 0 && clip > 0 && clip < 1 && valueWeight >= 0 && targetKl > 0 && gaeLambda >= 0 && gaeLambda <= 1))
                    throw new ArgumentException("请检查开局数、种子和 PPO 参数范围。");
                if (!(actionNoise >= 0 && actionNoise < 1))
                    throw new ArgumentException("动作噪声必须大于等于 0% 且小于 100%。");
                Add(args, "--pairs", pairs); Add(args, "--seed", firstSeed); Add(args, "--random-seed", randomSeed);
                Add(args, "--epochs", epochs); Add(args, "--batch-size", batchSize); Add(args, "--lr", learningRate);
                Add(args, "--clip", clip); Add(args, "--value-weight", valueWeight); Add(args, "--target-kl", targetKl); Add(args, "--gae-lambda", gaeLambda);
                Add(args, "--action-noise", actionNoise);
            }
            return args.ToArray();
        }

        internal string[] ImitationArguments(string destination)
        {
            if (!Directory.Exists(imitationSource)) throw new IOException("请选择有效的示范数据。");
            if (Math.Min(Math.Min(width, heads), layers) < 1 || width % heads != 0)
                throw new ArgumentException("维度、头数和层数必须为正整数，且维度必须能被头数整除。");
            if (imitationEpochs < 1 || imitationBatchSize < 1 || !(imitationRate > 0) || double.IsInfinity(imitationRate))
                throw new ArgumentException("请检查模仿训练遍数、批大小和学习率。");
            var args = new List<string> { imitationSource, destination, "--decoder", "staged" };
            Add(args, "--epochs", imitationEpochs);
            Add(args, "--batch-size", imitationBatchSize);
            Add(args, "--lr", imitationRate);
            Add(args, "--width", width);
            Add(args, "--heads", heads);
            Add(args, "--layers", layers);
            AddDevice(args, imitationDevice);
            return args.ToArray();
        }

        internal string[] EvaluationArguments(string root, string destination)
        {
            if (evaluationPairs < 1 || evaluationPairs > int.MaxValue / 2 || evaluationSeed < 0 ||
                (long)evaluationSeed + evaluationPairs > (long)int.MaxValue + 1)
                throw new ArgumentException("请检查验收开局数与种子范围。");
            var args = new List<string> { RequiredFile(root, evaluationModel, "验收模型"), "play",
                                          RequiredFile(root, player, "模拟器"), destination, "--discard-replays" };
            Add(args, "--seed", evaluationSeed);
            Add(args, "--pairs", evaluationPairs);
            if (!string.IsNullOrWhiteSpace(evaluationOpponent))
                args.AddRange(new[] { "--opponent", RequiredFile(root, evaluationOpponent, "对手模型") });
            if (mirrorEvaluation) args.Add("--mirror-opening");
            return args.ToArray();
        }

        private static void AddDevice(List<string> args, int device)
        {
            if (device == 1 || device == 2) args.AddRange(new[] { "--device", device == 1 ? "cuda" : "cpu" });
        }

        private static void Add(List<string> args, string key, IFormattable value)
        {
            args.Add(key);
            args.Add(value.ToString(null, CultureInfo.InvariantCulture));
        }

        internal static string RequiredFile(string root, string path, string label)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(Training.Full(root, path)))
                throw new FileNotFoundException("请选择有效的" + label + "文件。", path);
            return Training.Full(root, path);
        }
    }
}
