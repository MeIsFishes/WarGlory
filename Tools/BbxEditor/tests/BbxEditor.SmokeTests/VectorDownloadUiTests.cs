using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using BbxEditor.Infrastructure;
using BbxEditor.Wpf.Services;
using BbxEditor.Wpf.ViewModels;
using BbxEditor.Wpf.Views;

internal static class VectorDownloadUiTests
{
    internal static Task RunAsync(string root)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/BbxEditor;component/Themes/GrayTheme.xaml", UriKind.Relative),
            });
            app.Startup += async (_, _) =>
            {
                try { await RunOnDispatcherAsync(root); completion.SetResult(); }
                catch (Exception exception) { completion.SetException(exception); }
                finally { app.Shutdown(); }
            };
            app.Run();
        }) { IsBackground = true, Name = "Vector download UI regression" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task.WaitAsync(TimeSpan.FromMinutes(5));
    }

    private static async Task RunOnDispatcherAsync(string root)
    {
        var fixture = EmbeddingModelLayout.ResolveModelDirectory(Environment.GetEnvironmentVariable("BBX_MODEL_DIRECTORY") ?? "");
        if (fixture is null) throw new InvalidOperationException("Vector download UI tests require BBX_MODEL_DIRECTORY.");
        var testRoot = Path.Combine(root, "VectorDownloadUi");
        Directory.CreateDirectory(testRoot);
        var settings = Path.Combine(testRoot, "settings.json");
        var shared = Path.Combine(testRoot, "common.json");
        File.WriteAllText(settings, "{\"vectorSearchEnabled\":false,\"gameProjectPath\":\"unused-game-project\"}");
        var downloadRoot = Path.Combine(testRoot, "models");
        new BbxCommonSettingsService(shared).Save(new BbxCommonSettings { ModelDirectory = downloadRoot });
        var stalled = true;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new FixtureHandler(async (request, token) =>
        {
            if (stalled)
            {
                entered.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
            }
            var file = request.RequestUri!.AbsolutePath.EndsWith("tokenizer.json", StringComparison.Ordinal)
                ? EmbeddingModelLayout.TokenizerFileName : EmbeddingModelLayout.ModelFileName;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(File.OpenRead(Path.Combine(fixture, file))) };
        });
        using var client = new HttpClient(handler);
        var vm = new MainViewModel(new DialogService(), settings, shared, new EmbeddingModelDownloader(client),
            Environment.GetEnvironmentVariable("BBX_WORKER_EXECUTABLE"));
        var window = new SettingsWindow
        {
            DataContext = vm, Left = -15000, Top = -15000, WindowStartupLocation = WindowStartupLocation.Manual,
            ShowActivated = false, ShowInTaskbar = false,
        };
        try
        {
            window.Show();
            vm.VectorSearchEnabled = true;
            vm.ApplyVectorSearchSettingsCommand.Execute(null);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(vm.IsVectorConfigurationBusy && !((Button)window.FindName("ApplyVectorSearchButton")).IsEnabled,
                "Apply is disabled during download.");
            Check(((Button)window.FindName("CancelVectorDownloadButton")).IsVisible &&
                ((ProgressBar)window.FindName("ModelDownloadProgressBar")).IsVisible, "Cancel and progress are visible.");
            vm.CancelVectorDownloadCommand.Execute(null);
            await UntilAsync(() => !vm.IsVectorConfigurationBusy);
            Check(vm.VectorSearchStatusText.Contains("canceled", StringComparison.OrdinalIgnoreCase), "Canceled status is shown.");
            Check(EmbeddingModelLayout.ResolveModelDirectory(downloadRoot) is null, "Cancel does not expose partial model files.");
            stalled = false;
            vm.ApplyVectorSearchSettingsCommand.Execute(null);
            await UntilAsync(() => !vm.IsVectorConfigurationBusy);
            Check(EmbeddingModelLayout.ResolveModelDirectory(downloadRoot) is not null, "Apply retry installs verified production model files.");
            Check(vm.VectorSearchStatusText.Contains("loaded", StringComparison.OrdinalIgnoreCase) ||
                vm.VectorSearchStatusText.Contains("ready", StringComparison.OrdinalIgnoreCase),
                "The real worker loads the automatically installed model: " + vm.VectorSearchStatusText);
            Check(vm.ApplyVectorSearchSettingsCommand.CanExecute(null), "Apply is available after completion.");
        }
        finally { window.Close(); vm.Dispose(); }

        // Closing the app while a request is stalled must promptly cancel the request and release its lock.
        new BbxCommonSettingsService(shared).Save(new BbxCommonSettings { ModelDirectory = Path.Combine(testRoot, "close-models") });
        File.WriteAllText(settings, "{\"vectorSearchEnabled\":false,\"gameProjectPath\":\"unused-game-project\"}");
        entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        stalled = true;
        var closingVm = new MainViewModel(new DialogService(), settings, shared, new EmbeddingModelDownloader(client));
        closingVm.VectorSearchEnabled = true;
        closingVm.ApplyVectorSearchSettingsCommand.Execute(null);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        closingVm.Dispose();
        Check(watch.Elapsed < TimeSpan.FromSeconds(5), "Dispose remains responsive during a stalled download.");
        var lockFile = Path.Combine(EmbeddingModelDownloader.ResolveDownloadDirectory(Path.Combine(testRoot, "close-models")), ".bbx-download.lock");
        await UntilAsync(() => !File.Exists(lockFile));
        Console.WriteLine("PASS vector settings UI progress, cancel, Apply retry, real model worker, and close-time request/lock cleanup");
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        while (!condition()) await Task.Delay(30, timeout.Token);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class FixtureHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => send(request, token);
    }
}
