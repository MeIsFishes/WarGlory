using System.Collections.Concurrent;
using System.Reflection;
using BbxEditor.Infrastructure;

internal static class ProjectFileIndexLifetimeTests
{
    public static async Task RunAsync(string temporaryRoot)
    {
        var directory = Path.Combine(temporaryRoot, "IndexLifetime");
        Directory.CreateDirectory(Path.Combine(directory, "Assets", "Resources"));
        using var index = new ProjectFileIndexService();
        await index.StartAsync(directory, ["Assets/Resources"], _ => new(ProjectFileKind.Csv));
        // Drive the actual callback scheduler concurrently without relying on OS watcher timing.
        var schedule = typeof(ProjectFileIndexService).GetMethod("ScheduleRefresh", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var failures = new ConcurrentQueue<Exception>();
        Parallel.For(0, 20000, new ParallelOptions { MaxDegreeOfParallelism = 8 }, _ =>
        {
            try { schedule.Invoke(index, null); }
            catch (TargetInvocationException exception) { failures.Enqueue(exception.InnerException ?? exception); }
        });
        index.Stop();
        await Task.Delay(300);
        if (failures.TryPeek(out var failure))
            throw new InvalidOperationException($"Concurrent index callbacks failed {failures.Count} times.", failure);
        await index.StartAsync(directory, ["Assets/Resources"], _ => new(ProjectFileKind.Csv));
        Console.WriteLine("PASS concurrent project index debounce cancellation, stop, and restart");
    }
}
