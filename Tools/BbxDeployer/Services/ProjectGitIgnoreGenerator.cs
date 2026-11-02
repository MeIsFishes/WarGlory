using System.Text;
using BbxDeployer.Core;

namespace BbxDeployer.Services;

public sealed class ProjectGitIgnoreGenerator
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    public static string CreateContent(ProjectContext target)
    {
        var repositoryRoot = PathService.NormalizeAbsolute(target.RepositoryRoot);
        var unityProjectRoot = PathService.NormalizeAbsolute(target.UnityProjectRoot);
        var relativeProjectPath = PathService.ToPortableRelativePath(
            repositoryRoot,
            unityProjectRoot);
        if (string.IsNullOrWhiteSpace(relativeProjectPath)
            || relativeProjectPath.Contains('/'))
        {
            throw new InvalidOperationException(
                "The Game Project folder must be a direct child of the repository root.");
        }

        var gameDirectory = EscapePathSegment(relativeProjectPath);
        return $$"""
            # BbxDeployer machine-local project list
            /Tools/BbxDeployer/BbxDeployer.projects.json
            /Tools/BbxDeployer/BbxDeployer.projects.json.*.tmp

            # Unity-generated project data
            /{{gameDirectory}}/[Ll]ibrary/
            /{{gameDirectory}}/[Tt]emp/
            /{{gameDirectory}}/[Oo]bj/
            /{{gameDirectory}}/[Ll]ogs/
            /{{gameDirectory}}/[Uu]serSettings/
            /{{gameDirectory}}/[Bb]uild/
            /{{gameDirectory}}/[Bb]uilds/
            /{{gameDirectory}}/[Mm]emoryCaptures/
            /{{gameDirectory}}/tmp/

            # Codex task scratch files and generated verification artifacts
            **/AutoDoc/Temp/

            # Language and tool caches
            **/__pycache__/
            *.py[cod]
            *.tmp
            *.tmp.*

            # IDE-generated files
            /{{gameDirectory}}/.vs/
            /{{gameDirectory}}/.vscode/
            /{{gameDirectory}}/*.csproj
            /{{gameDirectory}}/*.sln
            /{{gameDirectory}}/*.user
            /{{gameDirectory}}/*.suo

            # OS-generated files
            .DS_Store
            Thumbs.db
            Desktop.ini
            """ + Environment.NewLine;
    }

    public static long GetContentLength(ProjectContext target)
    {
        return Utf8WithoutBom.GetByteCount(CreateContent(target));
    }

    public async Task<bool> CreateIfMissingAsync(
        ProjectContext target,
        CancellationToken cancellationToken)
    {
        var repositoryRoot = PathService.NormalizeAbsolute(target.RepositoryRoot);
        var gitIgnorePath = PathService.ResolveInside(repositoryRoot, ".gitignore");
        if (File.Exists(gitIgnorePath))
        {
            return false;
        }

        Directory.CreateDirectory(repositoryRoot);
        var temporaryPath = gitIgnorePath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllTextAsync(
                temporaryPath,
                CreateContent(target),
                Utf8WithoutBom,
                cancellationToken);
            try
            {
                File.Move(temporaryPath, gitIgnorePath, overwrite: false);
                return true;
            }
            catch (IOException) when (File.Exists(gitIgnorePath))
            {
                return false;
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static string EscapePathSegment(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is '\\' or '!' or '#' or '[' or ']' or '*' or '?')
            {
                builder.Append('\\');
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
