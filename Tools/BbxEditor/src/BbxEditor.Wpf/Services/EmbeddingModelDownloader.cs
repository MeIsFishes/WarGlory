using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using BbxEditor.Infrastructure;

namespace BbxEditor.Wpf.Services;

internal sealed record ModelDownloadFile(string Name, Uri Source, long Bytes, string Sha256);
internal sealed record ModelDownloadProgress(string Stage, long CompletedBytes, long TotalBytes)
{
    public double Percent => TotalBytes == 0 ? 0 : Math.Clamp(100.0 * CompletedBytes / TotalBytes, 0, 100);
}

internal sealed class EmbeddingModelDownloader
{
    internal const string Revision = "4328cf26390c98c5e3c738b4460a05b95f4911f5";
    private const string SourceRoot = "https://huggingface.co/sentence-transformers/paraphrase-multilingual-mpnet-base-v2/resolve/" + Revision + "/";
    private static readonly HttpClient SharedClient = new(new SocketsHttpHandler
    {
        MaxConnectionsPerServer = 2,
        PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
    }) { Timeout = Timeout.InfiniteTimeSpan };
    internal static IReadOnlyList<ModelDownloadFile> OfficialFiles { get; } =
    [
        new(EmbeddingModelLayout.ModelFileName, new Uri(SourceRoot + "onnx/model_quint8_avx2.onnx"),
            278802503, "82f6b58b509e6f87a3c181fd08a94376499faa6c344eea0b36214d47d3943e61"),
        new(EmbeddingModelLayout.TokenizerFileName, new Uri(SourceRoot + "tokenizer.json"),
            9081518, "2c3387be76557bd40970cec13153b3bbf80407865484b209e655e5e4729076b8"),
    ];

    private readonly HttpClient _client;
    private readonly IReadOnlyList<ModelDownloadFile> _files;
    private readonly TimeSpan _stallTimeout;

    internal EmbeddingModelDownloader(HttpClient? client = null, IReadOnlyList<ModelDownloadFile>? files = null,
        TimeSpan? stallTimeout = null)
    {
        _client = client ?? SharedClient;
        _files = files ?? OfficialFiles;
        _stallTimeout = stallTimeout ?? TimeSpan.FromSeconds(60);
        if (_files.Count != 2 || _files.Any(file => Path.GetFileName(file.Name) != file.Name ||
                file.Bytes <= 0 || file.Sha256.Length != 64))
            throw new ArgumentException("The model download manifest is invalid.");
    }

    internal static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BbxCommon", "Models");

    internal static string ResolveDownloadDirectory(string configuredDirectory)
    {
        var root = Path.GetFullPath(Environment.ExpandEnvironmentVariables(
            string.IsNullOrWhiteSpace(configuredDirectory) ? DefaultDirectory : configuredDirectory.Trim()));
        return Path.GetFileName(Path.TrimEndingDirectorySeparator(root)).Equals(
            EmbeddingModelLayout.ModelFolderName, StringComparison.OrdinalIgnoreCase)
            ? root : Path.Combine(root, EmbeddingModelLayout.ModelFolderName);
    }

    internal async Task<string> EnsureAvailableAsync(string configuredDirectory,
        IProgress<ModelDownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existing = EmbeddingModelLayout.ResolveModelDirectory(configuredDirectory);
        if (existing is not null) return existing;
        var directory = ResolveDownloadDirectory(configuredDirectory);
        Directory.CreateDirectory(directory);
        var total = _files.Sum(file => file.Bytes);
        // The OS releases this lock (and deletes the lock file) even if the editor exits unexpectedly.
        await using var installationLock = await AcquireLockAsync(Path.Combine(directory, ".bbx-download.lock"),
            progress, total, cancellationToken).ConfigureAwait(false);
        existing = EmbeddingModelLayout.ResolveModelDirectory(directory);
        if (existing is not null) return existing;

        var cache = Path.Combine(directory, ".download");
        Directory.CreateDirectory(cache);
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        long completed = 0;
        foreach (var file in _files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new("Verifying", completed, total));
            var destination = Path.Combine(directory, file.Name);
            var cached = Path.Combine(cache, file.Name);
            if (await IsValidAsync(destination, file, cancellationToken).ConfigureAwait(false))
                sources[file.Name] = destination;
            else if (await IsValidAsync(cached, file, cancellationToken).ConfigureAwait(false))
                sources[file.Name] = cached;
            else
            {
                await DownloadFileAsync(file, cached, completed, total, progress, cancellationToken).ConfigureAwait(false);
                sources[file.Name] = cached;
            }
            completed += file.Bytes;
            progress?.Report(new("Verified", completed, total));
        }

        cancellationToken.ThrowIfCancellationRequested();
        // Replace pre-existing incomplete files first. The final missing filename appears only once
        // both supported files have passed validation; readers never see a partially downloaded pair.
        foreach (var file in _files.OrderByDescending(file => File.Exists(Path.Combine(directory, file.Name))))
        {
            var destination = Path.Combine(directory, file.Name);
            if (!string.Equals(sources[file.Name], destination, StringComparison.OrdinalIgnoreCase))
                File.Move(sources[file.Name], destination, overwrite: true);
        }
        if (!Directory.EnumerateFileSystemEntries(cache).Any()) Directory.Delete(cache);
        progress?.Report(new("Ready", total, total));
        return directory;
    }

    private static async Task<FileStream> AcquireLockAsync(string path, IProgress<ModelDownloadProgress>? progress,
        long total, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1,
                    FileOptions.DeleteOnClose);
            }
            catch (IOException exception) when ((exception.HResult & 0xffff) is 32 or 33)
            {
                progress?.Report(new("Waiting", 0, total));
                await Task.Delay(200, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task DownloadFileAsync(ModelDownloadFile file, string cached, long completed, long total,
        IProgress<ModelDownloadProgress>? progress, CancellationToken cancellationToken)
    {
        var partial = cached + ".part";
        try
        {
            using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            requestCancellation.CancelAfter(_stallTimeout);
            using var request = new HttpRequestMessage(HttpMethod.Get, file.Source);
            request.Headers.UserAgent.ParseAdd("BbxEditor/1.0");
            using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                requestCancellation.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is { } length && length != file.Bytes)
                throw new InvalidDataException("The model server returned an unexpected file size.");
            await using (var input = await response.Content.ReadAsStreamAsync(requestCancellation.Token).ConfigureAwait(false))
            await using (var output = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None,
                128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[128 * 1024];
                long downloaded = 0;
                var lastReport = Stopwatch.StartNew();
                progress?.Report(new("Downloading", completed, total));
                while (true)
                {
                    requestCancellation.CancelAfter(_stallTimeout);
                    var count = await input.ReadAsync(buffer, requestCancellation.Token).ConfigureAwait(false);
                    if (count == 0) break;
                    downloaded += count;
                    if (downloaded > file.Bytes) throw new InvalidDataException("The model download exceeded its expected size.");
                    await output.WriteAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
                    if (lastReport.ElapsedMilliseconds >= 100)
                    {
                        progress?.Report(new("Downloading", completed + downloaded, total));
                        lastReport.Restart();
                    }
                }
                if (downloaded != file.Bytes) throw new InvalidDataException("The model download was incomplete.");
            }
            requestCancellation.CancelAfter(Timeout.InfiniteTimeSpan);
            progress?.Report(new("Verifying", completed + file.Bytes, total));
            if (!await IsValidAsync(partial, file, cancellationToken).ConfigureAwait(false))
                throw new InvalidDataException("The model download did not pass its SHA256 integrity check.");
            File.Move(partial, cached, overwrite: true);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IOException("The model download timed out while waiting for the server.");
        }
        finally
        {
            try { File.Delete(partial); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine("Could not remove a partial model download: " + exception);
            }
        }
    }

    private static async Task<bool> IsValidAsync(string path, ModelDownloadFile file, CancellationToken cancellationToken)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != file.Bytes) return false;
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase);
    }
}
