using System.Diagnostics;
using System.IO;
using System.Text;

namespace BbxEditor.Wpf.Services;

internal sealed class MarkdownPreviewDocument : IDisposable
{
    private bool _disposed;
    private int _revision;

    internal MarkdownPreviewDocument(string? directory = null)
    {
        directory ??= AppContext.GetData("BbxEditor.Preview.TempDirectory") as string;
        directory = Path.GetFullPath(string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(Path.GetTempPath(), "BbxEditor", "Preview")
            : directory);
        Directory.CreateDirectory(directory);
        FilePath = Path.Combine(directory, $"preview-{Environment.ProcessId}-{Guid.NewGuid():N}.html");
    }

    internal string FilePath { get; }
    internal Uri? ContentUri { get; private set; }

    internal Uri Update(string markdown, string documentPath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var contentUri = new UriBuilder(new Uri(FilePath)) { Query = "revision=" + ++_revision }.Uri;
        var html = MarkdownRenderService.RenderDocument(markdown, documentPath, contentUri);
        File.WriteAllText(FilePath, html, new UTF8Encoding(false));
        ContentUri = contentUri;
        return contentUri;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ContentUri = null;
        try { File.Delete(FilePath); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine("Could not remove a temporary Markdown preview file: " + exception);
        }
    }
}
