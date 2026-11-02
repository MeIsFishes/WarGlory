using System.Text.RegularExpressions;
using BbxEditor.Domain;

namespace BbxEditor.Infrastructure;

public sealed record GoalEntry(string Label, string? Path, IReadOnlyList<GoalEntry> Children)
{
    public bool IsExpanded { get; set; } = true;
    public string? State { get; init; }
    public bool IsDocument => Path is not null;
    public string Key => Path ?? Label;
}

public static class GoalIndexService
{
    public static string ResolveDirectory(string projectPath) =>
        System.IO.Path.Combine(System.IO.Path.GetFullPath(projectPath), "AutoDoc", "FinalGoal");

    public static IReadOnlyList<GoalEntry> Scan(string projectPath)
    {
        var root = ResolveDirectory(projectPath);
        var paths = Directory.Exists(root)
            ? Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories)
                .Select(path => System.IO.Path.GetRelativePath(root, path).Replace('\\', '/'))
                .Order(StringComparer.OrdinalIgnoreCase).ToArray()
            : [];
        var goals = paths.Where(path => !new[] { "Milestone", "Review", "media" }
            .Contains(path.Split('/')[0], StringComparer.OrdinalIgnoreCase))
            .ToArray();
        var milestones = paths.Select(path => (Path: path, Match: MatchMilestone(path)))
            .Where(item => item.Match.Success)
            .GroupBy(item => item.Match.Groups["goal"].Value, StringComparer.OrdinalIgnoreCase)
            .Select(batch => new GoalEntry(batch.Key, null, batch
                .GroupBy(item => item.Match.Groups["id"].Value, StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => group.Key.Length).ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                .Select(group => CreateEntry(root, System.IO.Path.Combine(root,
                    group.OrderBy(item => item.Path.StartsWith("Milestone/", StringComparison.OrdinalIgnoreCase) ? 0 : 1).First().Path)))
                .ToArray())).ToArray();
        return [new("Current Goal", null, BuildDirectoryTree(root, goals)), new("Milestones", null, milestones)];
    }

    private static IReadOnlyList<GoalEntry> BuildDirectoryTree(string root, IEnumerable<string> paths) =>
        paths.GroupBy(path => path.Split('/')[0], StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.First().Contains('/') ? 0 : 1)
            .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First().Contains('/')
                ? new GoalEntry(group.Key, null, BuildDirectoryTree(System.IO.Path.Combine(root, group.Key),
                    group.Select(path => path[(path.IndexOf('/') + 1)..])))
                : new GoalEntry(ReadTitle(ReadOptional(System.IO.Path.Combine(root, group.Key)), group.Key),
                    System.IO.Path.Combine(root, group.Key), []))
            .ToArray();

    private static GoalEntry CreateEntry(string root, string path)
    {
        var document = Load(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(root))!, path);
        return new GoalEntry(document.Title, path, []) { State = document.State };
    }

    public static string ReadTitle(string markdown, string fallback)
    {
        char? fence = null;
        foreach (var line in markdown.Split('\n'))
        {
            var text = line.Trim().TrimStart('\uFEFF');
            if (text.StartsWith("```") || text.StartsWith("~~~"))
            {
                if (fence is null) fence = text[0];
                else if (fence == text[0]) fence = null;
                continue;
            }
            if (fence is not null) continue;
            if (text.StartsWith("# ") && text[2..].Trim().TrimEnd('#').Trim() is { Length: > 0 } title)
                return title;
        }
        return fallback;
    }

    private static string ReadOptional(string path)
    {
        try { return File.ReadAllText(path); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return string.Empty; }
    }

    public static string ReadMilestoneState(string definition, string review)
    {
        var header = ReadMilestoneHeader(definition);
        if (header is not null)
            return header.State == "Completed" ? "Completed" : "Incomplete";
        // Markdown emphasis and inline code change presentation, not metadata values.
        definition = NormalizeStateMarkdown(definition);
        review = NormalizeStateMarkdown(review);
        var state = Regex.Match(definition,
            @"(?m)^\s*[-*]?\s*(?:里程碑编号\s*/\s*修订\s*/\s*日期\s*/\s*状态|状态|Status)\s*[:：](?<value>[^\r\n]*)",
            RegexOptions.IgnoreCase).Groups["value"].Value.Split('/').Last().Trim().TrimEnd('。', '.', '；', ';');
        var conclusion = Regex.Match(review,
            @"(?m)^\s*[-*]?\s*(?:总体结论与进入下一里程碑判断|总体结论|Overall conclusion)\s*[:：](?<value>[^\r\n]*)",
            RegexOptions.IgnoreCase).Groups["value"].Value.Trim();
        var passedDefinition = state.Equals("通过", StringComparison.Ordinal) || state.Equals("Completed", StringComparison.OrdinalIgnoreCase);
        var passedReview = conclusion.StartsWith("通过", StringComparison.Ordinal) ||
            Regex.IsMatch(conclusion, @"^(Passed|Completed)\b", RegexOptions.IgnoreCase);
        return passedDefinition && passedReview ? "Completed" : "Incomplete";
    }

    private static string NormalizeStateMarkdown(string markdown) =>
        markdown.Replace("*", "").Replace("_", "").Replace("`", "");

    private sealed record MilestoneHeader(string Title, string State, string Version, string Review, string Body);

    private static MilestoneHeader? ReadMilestoneHeader(string markdown)
    {
        var match = Regex.Match(markdown,
            @"\Atitle: (?<title>[^\r\n]+)\r?\nstate: (?<state>[^\r\n]+)\r?\nversion: (?<version>[^\r\n]+)\r?\nreview: (?<review>[^\r\n]+)\r?\n\r?\n");
        return match.Success ? new(match.Groups["title"].Value, match.Groups["state"].Value,
            match.Groups["version"].Value, match.Groups["review"].Value, markdown[match.Length..]) : null;
    }

    private static string? ResolveReviewPath(string projectPath, string value)
    {
        if (value == "Not Created" || System.IO.Path.IsPathRooted(value)) return null;
        try
        {
            var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(projectPath, value));
            return Contains(projectPath, path) ? path : null;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or IOException)
        {
            return null;
        }
    }

    public static int CountDocuments(IEnumerable<GoalEntry> entries) =>
        entries.Sum(entry => (entry.Path is null ? 0 : 1) + CountDocuments(entry.Children));

    private static Match MatchMilestone(string path) => Regex.Match(path,
        @"^(?:(?:Milestone/(?<goal>[^/]+)/(?<id>M\d+)-Milestone)|(?:Review/(?<goal>[^/]+)/(?<id>M\d+)-Review))\.md$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool Contains(string projectPath, string path) =>
        System.IO.Path.GetFullPath(path).StartsWith(ResolveDirectory(projectPath) + System.IO.Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase) && System.IO.Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase);

    public static DesignPlanDocument Load(string projectPath, string path)
    {
        var root = ResolveDirectory(projectPath);
        var fullPath = System.IO.Path.GetFullPath(path);
        var relative = System.IO.Path.GetRelativePath(root, fullPath).Replace('\\', '/');
        var match = MatchMilestone(relative);
        var goal = match.Groups["goal"].Value;
        var id = match.Groups["id"].Value;
        var markdown = File.ReadAllText(fullPath);
        var planPath = match.Success ? System.IO.Path.Combine(root, "Milestone", goal, $"{id}-Milestone.md") : null;
        var reviewPath = match.Success ? System.IO.Path.Combine(root, "Review", goal, $"{id}-Review.md") : null;
        // Review documents share the defining milestone's metadata, including explicit associations.
        if (!relative.StartsWith("Milestone/", StringComparison.OrdinalIgnoreCase) && Directory.Exists(System.IO.Path.Combine(root, "Milestone")))
            foreach (var candidate in Directory.EnumerateFiles(System.IO.Path.Combine(root, "Milestone"), "*-Milestone.md", SearchOption.AllDirectories))
                if (ReadMilestoneHeader(ReadOptional(candidate)) is { } candidateHeader &&
                    string.Equals(ResolveReviewPath(projectPath, candidateHeader.Review), fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    planPath = candidate;
                    break;
                }
        var definition = planPath is null ? string.Empty : ReadOptional(planPath);
        var header = ReadMilestoneHeader(definition);
        if (header is not null) reviewPath = ResolveReviewPath(projectPath, header.Review);
        var isDefinition = string.Equals(fullPath, planPath, StringComparison.OrdinalIgnoreCase);
        return new DesignPlanDocument
        {
            FilePath = fullPath,
            Title = isDefinition && header is not null ? header.Title : ReadTitle(markdown, System.IO.Path.GetFileName(fullPath)),
            State = planPath is not null ? ReadMilestoneState(definition, reviewPath is null ? string.Empty : ReadOptional(reviewPath)) : null,
            Version = isDefinition ? header?.Version : null,
            Markdown = isDefinition && header is not null ? header.Body : markdown, IsGoal = true,
            GoalProjectPath = System.IO.Path.GetFullPath(projectPath),
            PlanPath = planPath,
            ReviewPath = reviewPath,
        };
    }
}
