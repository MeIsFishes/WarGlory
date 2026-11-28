using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Crown.Transformer
{
    internal sealed class JobStatus
    {
        public string phase { get; set; }
        public string error { get; set; }
        public int generation { get; set; }
        public int game { get; set; }
        public int roundGames { get; set; }
        public int? roundCompleted { get; set; }
        public int activeGames { get; set; }
        public int savedGames { get; set; }
        public int savedGeneration { get; set; }
        public int startGames { get; set; }
        public int targetGames { get; set; }
        public int? wins { get; set; }
        public int? losses { get; set; }
        public int? truncated { get; set; }
        public double? meanScore { get; set; }
        public int workDone { get; set; }
        public int workTotal { get; set; }
        public string workUnit { get; set; }
        public int stageDone { get; set; }
        public int stageTotal { get; set; }
        public string stageUnit { get; set; }
        public int stageEpoch { get; set; }
        public int stageEpochs { get; set; }
        public int? gameDecisions { get; set; }
        public int games { get; set; }
        public int completed { get; set; }
        public int draws { get; set; }
        public double? winRate { get; set; }
        public double? meanRounds { get; set; }
        public double? accuracy { get; set; }
        public int devSamples { get; set; }
        public double? devLoss { get; set; }
        public double? unitAccuracy { get; set; }
        public double? actionKindAccuracy { get; set; }
        public double? bestAccuracy { get; set; }
        public int bestEpoch { get; set; }
        internal bool Terminal { get { return phase == "finished" || phase == "stopped" || phase == "failed" || phase == "interrupted"; } }
        internal int Played
        {
            get
            {
                int current = phase == "playing" ? (roundCompleted ?? Math.Max(0, game - 1)) :
                    phase == "assembling" || phase == "verifying" || phase == "optimizing" ? roundGames : 0;
                return Math.Max(0, savedGames - startGames + current);
            }
        }
    }

    internal sealed class TrainingJob
    {
        public string folder, output, kind;
        public int pid;
        public long started;
        internal bool IsPpo { get { return string.IsNullOrEmpty(kind) || kind == "ppo"; } }

        internal static TrainingJob Start(string root, TrainingSettings settings)
        {
            string[] args = settings.Arguments(root);
            return Start(root, settings, "ppo", args, args[2]);
        }

        internal static TrainingJob Start(string root, TrainingSettings settings, string kind, string[] args, string output)
        {
            string python = TrainingSettings.RequiredFile(root, settings.python, "Python 解释器");
            string worker = TrainingSettings.RequiredFile(root, Training.Worker(root), "训练入口");
            var job = new TrainingJob {
                folder = Path.Combine(root, "Library/TransformerForecastConsole", Guid.NewGuid().ToString("N")), output = output, kind = kind
            };
            var info = new ProcessStartInfo(python, "-u \"" + worker + "\" \"" + job.folder + "\"") {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = root
            };
            if (kind != "ppo" && !string.IsNullOrWhiteSpace(settings.node))
                info.EnvironmentVariables["CROWN_VERIFY_NODE"] = TrainingSettings.RequiredFile(root, settings.node, "Node.js");
            // Preserve the PPO request format for older running consoles.
            object request = job.IsPpo ? (object)args : new { kind, args };
            JsonFile.Write(Path.Combine(job.folder, "arguments.json"), request);
            using (var process = Process.Start(info))
            {
                job.pid = process.Id;
                job.started = process.StartTime.ToUniversalTime().Ticks;
            }
            return job;
        }

        private bool Alive()
        {
            try
            {
                using (var process = Process.GetProcessById(pid))
                    return !process.HasExited && process.StartTime.ToUniversalTime().Ticks == started;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (Win32Exception) { return false; }
        }

        internal JobStatus Poll()
        {
            string file = Path.Combine(folder, "status.json");
            string terminal = Path.Combine(folder, "status-terminal.json");
            if (File.Exists(terminal)) return JsonFile.Read<JobStatus>(terminal);
            var status = File.Exists(file) ? JsonFile.Read<JobStatus>(file) : new JobStatus { phase = "starting" };
            if (status.Terminal || Alive()) return status;
            // The worker may have atomically published its final status between the read and exit.
            if (File.Exists(terminal)) return JsonFile.Read<JobStatus>(terminal);
            if (File.Exists(file)) status = JsonFile.Read<JobStatus>(file);
            if (!status.Terminal)
            {
                status.phase = "interrupted";
                status.error = IsPpo ? "后台进程已退出。可以查看日志，从最近保存的一代继续。" :
                    "后台进程已退出，请查看完整日志。";
            }
            return status;
        }

        internal string Tail()
        {
            string path = Path.Combine(folder, "console.log");
            if (!File.Exists(path)) return "";
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                bool tail = file.Length > 8192;
                if (tail) file.Seek(-8192, SeekOrigin.End);
                using (var reader = new StreamReader(file, JsonFile.Utf8))
                {
                    if (tail) reader.ReadLine();
                    string[] lines = reader.ReadToEnd().TrimEnd('\r', '\n').Split('\n');
                    return string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 12)));
                }
            }
        }
    }
}
