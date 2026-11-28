using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Crown.Transformer
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                string project;
                if (args.Length == 2 && args[0] == "--project")
                {
                    project = Path.GetFullPath(args[1]);
                    if (!File.Exists(Training.Worker(project))) throw new IOException("指定的目录中找不到训练工程。");
                }
                else if (args.Length == 0)
                {
                    project = FindProject(AppDomain.CurrentDomain.BaseDirectory) ?? FindProject(Environment.CurrentDirectory);
                    if (project == null)
                    {
                        using (var dialog = new Forms.FolderBrowserDialog { Description = "选择包含模拟训练工程的 Unity 工程根目录" })
                        {
                            if (dialog.ShowDialog() != Forms.DialogResult.OK) return 0;
                            project = dialog.SelectedPath;
                            if (!File.Exists(Training.Worker(project))) throw new IOException("所选目录中找不到训练工程。");
                        }
                    }
                }
                else throw new ArgumentException("用法：CrownTransformerConsole.exe [--project 工程目录]");

                project = new DirectoryInfo(project).FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string key;
                using (var sha = SHA256.Create())
                    key = @"Local\Crown.TransformerForecast." + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(project.ToUpperInvariant()))).Replace("-", "");
                // Create the signal first so a second launch can always wake the original window.
                using (var activate = new EventWaitHandle(false, EventResetMode.AutoReset, key + ".open"))
                using (var instance = new Mutex(false, key))
                {
                    bool acquired;
                    try { acquired = instance.WaitOne(0); }
                    catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) { activate.Set(); return 0; }
                    try
                    {
                        var app = new Application();
                        var window = new MainWindow(project);
                        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                        timer.Tick += delegate
                        {
                            if (activate.WaitOne(0))
                            {
                                if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
                                window.Activate();
                            }
                            window.Poll();
                        };
                        timer.Start();
                        try { return app.Run(window); }
                        finally { timer.Stop(); }
                    }
                    finally { instance.ReleaseMutex(); }
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, "Transformer 训练控制台", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        private static string FindProject(string path)
        {
            for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
                if (File.Exists(Training.Worker(dir.FullName))) return dir.FullName;
            return null;
        }
    }
}
