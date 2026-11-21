using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using BbxEditor.Infrastructure;
using BbxEditor.Wpf.Services;

internal static class ModelDownloadTests
{
    internal static async Task RunAsync(string root)
    {
        var model = Encoding.UTF8.GetBytes("Synthetic ONNX fixture bytes for download validation.");
        var tokenizer = Encoding.UTF8.GetBytes("{\"synthetic\":true}");
        var files = new[] { Manifest(EmbeddingModelLayout.ModelFileName, model), Manifest(EmbeddingModelLayout.TokenizerFileName, tokenizer) };
        string Folder(string name) => Path.Combine(root, "ModelDownloads", name);
        HttpResponseMessage Good(HttpRequestMessage request) => Response(
            request.RequestUri!.AbsolutePath.EndsWith(files[0].Name, StringComparison.Ordinal) ? model : tokenizer);

        using (var handler = new Handler((request, _) => Task.FromResult(Good(request))))
        using (var client = new HttpClient(handler))
        {
            var downloader = new EmbeddingModelDownloader(client, files);
            var progress = new CollectedProgress();
            var directory = await downloader.EnsureAvailableAsync(Folder("success"), progress);
            Check(EmbeddingModelLayout.ResolveModelDirectory(Folder("success")) == directory, "Installed model is discoverable.");
            Check(File.ReadAllBytes(Path.Combine(directory, files[0].Name)).SequenceEqual(model), "Downloaded model bytes match.");
            Check(File.ReadAllBytes(Path.Combine(directory, files[1].Name)).SequenceEqual(tokenizer), "Downloaded tokenizer bytes match.");
            Check(progress.Values.Any(value => value.Stage == "Downloading") && progress.Values.Last().Percent == 100,
                "Download progress reaches the verified completion state.");
            await downloader.EnsureAvailableAsync(Folder("success"));
            Check(handler.Requests == 2, "Complete local models are reused without network access.");
            Check(!Directory.Exists(Path.Combine(directory, ".download")) && !File.Exists(Path.Combine(directory, ".bbx-download.lock")),
                "Successful installation releases the lock and removes its empty staging directory.");
        }

        var failTokenizer = true;
        var modelRequests = 0;
        using (var handler = new Handler((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith(files[0].Name, StringComparison.Ordinal)) Interlocked.Increment(ref modelRequests);
            if (failTokenizer && request.RequestUri.AbsolutePath.EndsWith(files[1].Name, StringComparison.Ordinal))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            return Task.FromResult(Good(request));
        }))
        using (var client = new HttpClient(handler))
        {
            var downloader = new EmbeddingModelDownloader(client, files);
            await ThrowsAsync<HttpRequestException>(() => downloader.EnsureAvailableAsync(Folder("retry")));
            Check(EmbeddingModelLayout.ResolveModelDirectory(Folder("retry")) is null, "A failed pair is never exposed as an installed model.");
            failTokenizer = false;
            await downloader.EnsureAvailableAsync(Folder("retry"));
            Check(modelRequests == 1, "Retry reuses the already verified large model instead of downloading it again.");
        }

        foreach (var invalid in new[] { "checksum", "truncated", "size" })
        {
            using var handler = new Handler((request, _) =>
            {
                if (!request.RequestUri!.AbsolutePath.EndsWith(files[0].Name, StringComparison.Ordinal)) return Task.FromResult(Good(request));
                var bytes = invalid == "checksum" ? Enumerable.Repeat((byte)0, model.Length).ToArray() : model[..3];
                var response = Response(bytes);
                if (invalid == "truncated") response.Content.Headers.ContentLength = model.Length;
                return Task.FromResult(response);
            });
            using var client = new HttpClient(handler);
            await ThrowsAsync<InvalidDataException>(() => new EmbeddingModelDownloader(client, files).EnsureAvailableAsync(Folder(invalid)));
            Check(EmbeddingModelLayout.ResolveModelDirectory(Folder(invalid)) is null, "Invalid downloads cannot become active models.");
            Check(!Directory.GetFiles(Folder(invalid), "*.part", SearchOption.AllDirectories).Any(), "Invalid partial files are removed after streams close.");
        }

        using (var cancellation = new CancellationTokenSource())
        {
            var stalled = new StallingStream();
            using var handler = new Handler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(stalled) { Headers = { ContentLength = model.Length } },
            }));
            using var client = new HttpClient(handler);
            var operation = new EmbeddingModelDownloader(client, files).EnsureAvailableAsync(Folder("cancel"), cancellationToken: cancellation.Token);
            await stalled.Blocked.Task.WaitAsync(TimeSpan.FromSeconds(3));
            cancellation.Cancel();
            await ThrowsAsync<OperationCanceledException>(async () => await operation);
            Check(stalled.WasDisposed && EmbeddingModelLayout.ResolveModelDirectory(Folder("cancel")) is null,
                "Cancel closes the response stream without activating partial content.");
            Check(!Directory.GetFiles(Folder("cancel"), "*.part", SearchOption.AllDirectories).Any(), "Cancel removes the interrupted partial file.");
            using var retryHandler = new Handler((request, _) => Task.FromResult(Good(request)));
            using var retryClient = new HttpClient(retryHandler);
            await new EmbeddingModelDownloader(retryClient, files).EnsureAvailableAsync(Folder("cancel"));
        }

        {
            var stalled = new StallingStream();
            using var handler = new Handler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(stalled) { Headers = { ContentLength = model.Length } },
            }));
            using var client = new HttpClient(handler);
            await ThrowsAsync<IOException>(() => new EmbeddingModelDownloader(client, files, TimeSpan.FromMilliseconds(100))
                .EnsureAvailableAsync(Folder("timeout")));
            Check(stalled.WasDisposed, "A stalled transfer releases the HTTP stream.");
        }

        using (var handler = new Handler(async (request, token) =>
        {
            await Task.Delay(150, token);
            return Good(request);
        }))
        using (var client = new HttpClient(handler))
        {
            var first = new EmbeddingModelDownloader(client, files).EnsureAvailableAsync(Folder("concurrent"));
            var second = new EmbeddingModelDownloader(client, files).EnsureAvailableAsync(Folder("concurrent"));
            var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
            Check(results[0] == results[1] && handler.Requests == 2, "Concurrent applications share one installation and release their filesystem lock.");
        }
        Check(EmbeddingModelDownloader.ResolveDownloadDirectory(Path.Combine(root, EmbeddingModelLayout.ModelFolderName)) ==
              Path.Combine(root, EmbeddingModelLayout.ModelFolderName), "Selecting the model folder does not create another nested model folder.");
        Console.WriteLine("PASS automatic model download, progress, local reuse, integrity, cancellation, timeout, cached retry, and concurrent installation");
    }

    private static ModelDownloadFile Manifest(string name, byte[] data) => new(name, new Uri("https://fixture.invalid/" + name),
        data.Length, Convert.ToHexString(SHA256.HashData(data)));
    private static HttpResponseMessage Response(byte[] data) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(data) };
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static async Task ThrowsAsync<T>(Func<Task> operation) where T : Exception
    {
        try { await operation().WaitAsync(TimeSpan.FromSeconds(5)); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name + " from the model download.");
    }

    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> reply) : HttpMessageHandler
    {
        internal int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Requests);
            return reply(request, cancellationToken);
        }
    }

    private sealed class CollectedProgress : IProgress<ModelDownloadProgress>
    {
        internal readonly List<ModelDownloadProgress> Values = [];
        public void Report(ModelDownloadProgress value) { lock (Values) Values.Add(value); }
    }

    private sealed class StallingStream : Stream
    {
        private bool _sent;
        internal readonly TaskCompletionSource Blocked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool WasDisposed;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_sent) { _sent = true; buffer.Span[0] = 1; return 1; }
            Blocked.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }
        protected override void Dispose(bool disposing) { WasDisposed = true; base.Dispose(disposing); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
