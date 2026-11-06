using System.IO;
using Microsoft.Web.WebView2.Core;

namespace BbxEditor.Wpf.Services;

internal static class MarkdownPreviewEnvironment
{
    private static readonly object Gate = new();
    private static string? _directory;
    private static Task<CoreWebView2Environment>? _environment;

    internal static Task<CoreWebView2Environment> GetAsync()
    {
        var configuredDirectory = AppContext.GetData("BbxEditor.Preview.UserDataFolder") as string;
        var directory = Path.GetFullPath(string.IsNullOrWhiteSpace(configuredDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BbxEditor", "WebView2")
            : configuredDirectory);
        lock (Gate)
        {
            if (!string.Equals(directory, _directory, StringComparison.OrdinalIgnoreCase) ||
                _environment is null || _environment.IsFaulted || _environment.IsCanceled)
            {
                Directory.CreateDirectory(directory);
                _environment = CoreWebView2Environment.CreateAsync(userDataFolder: directory,
                    options: new CoreWebView2EnvironmentOptions { Language = "en-US" });
                _directory = directory;
            }
            return _environment;
        }
    }
}
