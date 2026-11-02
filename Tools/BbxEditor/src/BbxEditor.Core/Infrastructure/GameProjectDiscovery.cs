namespace BbxEditor.Infrastructure;

public static class GameProjectDiscovery
{
    public static string? FindNearbyProject(string editorDirectory)
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var directory = new DirectoryInfo(Path.GetFullPath(editorDirectory));
        for (var level = 0; level <= 2 && directory is not null; level++, directory = directory.Parent)
        {
            if (directory.Parent is null) break;
            try
            {
                foreach (var path in new[] { directory.FullName }.Concat(Directory.EnumerateDirectories(directory.FullName)))
                    if (Directory.Exists(Path.Combine(path, "Assets")) &&
                        File.Exists(Path.Combine(path, "ProjectSettings", "ProjectVersion.txt")))
                        candidates.Add(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
        return candidates.Count == 1 ? candidates.Single() : null;
    }
}
