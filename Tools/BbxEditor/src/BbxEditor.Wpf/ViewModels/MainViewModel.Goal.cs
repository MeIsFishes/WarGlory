using System.Collections.ObjectModel;
using System.IO;
using BbxEditor.Infrastructure;
using BbxEditor.Wpf.Services;

namespace BbxEditor.Wpf.ViewModels;

public sealed partial class MainViewModel
{
    private DesignPlanDirectoryWatch? _goalDirectoryWatch;
    private string _goalStatusText = "Select a game project directory to browse goals.";
    public ObservableCollection<GoalEntry> GoalGroups { get; } = [];
    public string GoalStatusText
    {
        get => _goalStatusText;
        private set => SetProperty(ref _goalStatusText, value);
    }

    private bool IsGoalPath(string path) => GoalIndexService.Contains(ResolveConfiguredPath(GameProjectPath), path);

    private void RestartGoalIndex()
    {
        _goalDirectoryWatch?.Dispose();
        _goalDirectoryWatch = null;
        var project = ResolveConfiguredPath(GameProjectPath);
        ReloadGoalIndex();
        if (Directory.Exists(project))
            _goalDirectoryWatch = new DesignPlanDirectoryWatch(project, () =>
            {
                var dispatcher = System.Windows.Application.Current?.Dispatcher;
                if (dispatcher is not null) _ = dispatcher.InvokeAsync(ReloadGoalIndex);
            }, GoalIndexService.ResolveDirectory(project));
    }

    internal void ReloadGoalIndex()
    {
        if (_disposed) return;
        try
        {
            var project = ResolveConfiguredPath(GameProjectPath);
            if (!Directory.Exists(project))
            {
                GoalGroups.Clear();
                GoalStatusText = "Select a valid game project directory to browse goals.";
                return;
            }
            var groups = GoalIndexService.Scan(project);
            RestoreExpansion(groups, GoalGroups);
            GoalGroups.Clear();
            foreach (var group in groups) GoalGroups.Add(group);
            var count = groups[1].Children.Sum(batch => batch.Children.Count);
            var goalCount = GoalIndexService.CountDocuments(groups[0].Children);
            GoalStatusText = goalCount == 0 && count == 0
                ? "No Goal documents found in AutoDoc/FinalGoal."
                : $"{goalCount} goal documents, {count} milestones.";
            // Refresh associations when a review is created or removed, including for an open milestone.
            foreach (var document in Documents.OfType<DesignPlanDocumentViewModel>()
                         .Where(document => document.DesignPlan.IsGoal).ToArray())
                if (File.Exists(document.Document.FilePath)) SwitchGoalDocument(document, document.Document.FilePath!);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GoalStatusText = "Could not scan Goal documents: " + exception.Message;
            SetStatus(GoalStatusText, true);
        }
    }

    private static void RestoreExpansion(IEnumerable<GoalEntry> updated, IEnumerable<GoalEntry> previous)
    {
        var oldEntries = previous.ToDictionary(entry => entry.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var entry in updated)
            if (oldEntries.TryGetValue(entry.Key, out var old))
            {
                entry.IsExpanded = old.IsExpanded;
                RestoreExpansion(entry.Children, old.Children);
            }
    }

    internal void OpenGoal(string path, bool preview = false)
    {
        var fullPath = Path.GetFullPath(path);
        var existing = Documents.FirstOrDefault(document =>
            string.Equals(document.Document.FilePath, fullPath, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            if (!preview) PinDocument(existing);
            CurrentDocument = existing;
            return;
        }
        try
        {
            var document = GoalIndexService.Load(ResolveConfiguredPath(GameProjectPath), fullPath);
            if (preview) ReplacePreviewDocument();
            AddDocument(document, preview);
            SetStatus($"Opened Goal document: {fullPath}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SetStatus("Could not read the Goal document: " + exception.Message, true);
        }
    }

    internal void SwitchGoalDocument(DocumentViewModel current, string path)
    {
        try
        {
            var existing = Documents.FirstOrDefault(document => !ReferenceEquals(document, current) &&
                string.Equals(document.Document.FilePath, path, StringComparison.OrdinalIgnoreCase));
            if (existing is not null) { CurrentDocument = existing; return; }
            var project = (current as DesignPlanDocumentViewModel)?.DesignPlan.GoalProjectPath
                ?? ResolveConfiguredPath(GameProjectPath);
            ReplaceReloadedDocument(current, GoalIndexService.Load(project, path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            SetStatus("Could not read the Goal document: " + exception.Message, true);
        }
    }
}
