using System.IO;

namespace BbxEditor.Wpf.Services;

internal enum MarkdownPreviewNavigationKind
{
    PreviewDocument,
    Anchor,
    DocumentLink,
    External,
    Invalid,
}

internal readonly record struct MarkdownPreviewNavigationResult(MarkdownPreviewNavigationKind Kind, Uri? TargetUri);

internal static class MarkdownPreviewNavigation
{
    internal static MarkdownPreviewNavigationResult Classify(Uri? previewDocumentUri, string? requestedUri, string? documentPath = null)
    {
        try { return ClassifyCore(previewDocumentUri, requestedUri, documentPath); }
        catch (Exception exception) when (exception is ArgumentException or UriFormatException or NotSupportedException or PathTooLongException)
        {
            return new(MarkdownPreviewNavigationKind.Invalid, null);
        }
    }

    private static MarkdownPreviewNavigationResult ClassifyCore(Uri? previewDocumentUri, string? requestedUri, string? documentPath)
    {
        if (!Uri.TryCreate(requestedUri, UriKind.Absolute, out var target))
            return new(MarkdownPreviewNavigationKind.Invalid, null);
        if (target.IsFile) _ = Path.GetFullPath(target.LocalPath);

        if (previewDocumentUri is not null && SameFile(previewDocumentUri, target))
        {
            if (!string.Equals(previewDocumentUri.Query, target.Query, StringComparison.Ordinal))
                return new(MarkdownPreviewNavigationKind.Invalid, null);
            return new(string.IsNullOrEmpty(target.Fragment) ? MarkdownPreviewNavigationKind.PreviewDocument : MarkdownPreviewNavigationKind.Anchor, target);
        }

        if (!string.IsNullOrEmpty(target.Fragment) && target.IsFile && previewDocumentUri is not null && !string.IsNullOrWhiteSpace(documentPath))
        {
            var fullDocumentPath = Path.GetFullPath(documentPath);
            var directory = Path.GetDirectoryName(fullDocumentPath);
            if (SamePath(target.LocalPath, fullDocumentPath) || (directory is not null && SamePath(target.LocalPath, directory)))
                return new(MarkdownPreviewNavigationKind.Anchor, new UriBuilder(previewDocumentUri) { Fragment = target.Fragment[1..] }.Uri);
        }

        if (MarkdownRenderService.TryDecodeDesignPlanLink(target, out var documentUri))
            return new(MarkdownPreviewNavigationKind.DocumentLink, documentUri);
        if (target.IsFile && Path.GetExtension(target.LocalPath).Equals(".md", StringComparison.OrdinalIgnoreCase))
            return new(MarkdownPreviewNavigationKind.DocumentLink, target);
        // Registered application protocols retain the previous system-shell routing behavior.
        if (target.Scheme is not ("javascript" or "data" or "about" or "blob"))
            return new(MarkdownPreviewNavigationKind.External, target);
        return new(MarkdownPreviewNavigationKind.Invalid, null);
    }

    private static bool SameFile(Uri left, Uri right) => left.IsFile && right.IsFile && SamePath(left.LocalPath, right.LocalPath);

    private static bool SamePath(string left, string right) =>
        string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
}
