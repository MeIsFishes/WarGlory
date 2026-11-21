using System.Diagnostics;
using System.IO;
using System.Net.Http;
using BbxEditor.Infrastructure;
using BbxEditor.Wpf.Services;

namespace BbxEditor.Wpf.ViewModels;

public sealed partial class MainViewModel
{
    private readonly EmbeddingModelDownloader _modelDownloader;
    private CancellationTokenSource? _vectorConfigurationCancellation;
    private bool _isVectorConfigurationBusy;
    private bool _isModelDownloading;
    private double _modelDownloadProgress;

    public bool IsVectorConfigurationBusy
    {
        get => _isVectorConfigurationBusy;
        private set
        {
            if (!SetProperty(ref _isVectorConfigurationBusy, value)) return;
            RaisePropertyChanged(nameof(CanEditVectorConfiguration));
            ApplyVectorSearchSettingsCommand.RaiseCanExecuteChanged();
            BrowseModelDirectoryCommand.RaiseCanExecuteChanged();
            CancelVectorDownloadCommand.RaiseCanExecuteChanged();
        }
    }

    public bool CanEditVectorConfiguration => !IsVectorConfigurationBusy;
    public bool IsVectorDownloadIndeterminate => !IsModelDownloading;
    public bool IsModelDownloading
    {
        get => _isModelDownloading;
        private set
        {
            if (SetProperty(ref _isModelDownloading, value)) RaisePropertyChanged(nameof(IsVectorDownloadIndeterminate));
        }
    }
    public double ModelDownloadProgress { get => _modelDownloadProgress; private set => SetProperty(ref _modelDownloadProgress, value); }

    private void CancelVectorDownload()
    {
        _vectorConfigurationCancellation?.Cancel();
        VectorSearchStatusText = "Canceling vector setup...";
    }

    private async Task ApplyVectorSearchConfigurationAsync()
    {
        // Startup and Settings Apply can overlap. One UI-owned operation configures the worker.
        if (_disposed || IsVectorConfigurationBusy) return;
        IsVectorConfigurationBusy = true;
        ModelDownloadProgress = 0;
        using var cancellation = new CancellationTokenSource();
        _vectorConfigurationCancellation = cancellation;
        var enabled = _settings.VectorSearchEnabled;
        var directory = _commonSettings.ModelDirectory;
        try
        {
            if (enabled && string.IsNullOrWhiteSpace(directory))
            {
                directory = EmbeddingModelDownloader.DefaultDirectory;
                ModelDirectory = directory;
                _commonSettings.ModelDirectory = directory;
                _commonSettingsService.Save(_commonSettings);
            }

            if (enabled && EmbeddingModelLayout.ResolveModelDirectory(directory) is null)
            {
                await Task.Run(() => _vectorSearch.ApplyConfigurationAsync(false, directory, cancellation.Token));
                cancellation.Token.ThrowIfCancellationRequested();
                IsModelDownloading = true;
                VectorSearchStatusText = "Downloading the vector model...";
                SetStatus("The vector model is missing. Downloading the supported model.");
                var progress = new Progress<ModelDownloadProgress>(value =>
                {
                    if (_disposed || cancellation.IsCancellationRequested || !IsModelDownloading) return;
                    ModelDownloadProgress = value.Percent;
                    VectorSearchStatusText = value.Stage switch
                    {
                        "Waiting" => "Waiting for another model download. You can cancel at any time.",
                        "Verifying" => "Verifying vector model files...",
                        "Verified" => $"Verified vector model files ({value.Percent:F0}%).",
                        "Ready" => "Vector model downloaded and verified. Loading...",
                        _ => $"Downloading vector model: {value.Percent:F0}% ({value.CompletedBytes / 1048576.0:F1} / {value.TotalBytes / 1048576.0:F1} MiB).",
                    };
                });
                directory = await _modelDownloader.EnsureAvailableAsync(directory, progress, cancellation.Token);
                IsModelDownloading = false;
                cancellation.Token.ThrowIfCancellationRequested();
            }

            await Task.Run(() => _vectorSearch.ApplyConfigurationAsync(enabled, directory, cancellation.Token));
            cancellation.Token.ThrowIfCancellationRequested();
            if (_disposed) return;
            foreach (var document in Documents.OfType<BehaviorTreeDocumentViewModel>().Where(document => !document.IsPreview))
                document.RebuildNodeSearchIndex();
            SynchronizeVectorCorpus();
        }
        catch (OperationCanceledException)
        {
            if (!_disposed)
            {
                VectorSearchStatusText = "Vector setup canceled. Select Apply to retry.";
                SetStatus(VectorSearchStatusText);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Vector model setup failed: " + exception);
            if (!_disposed)
            {
                VectorSearchStatusText = exception switch
                {
                    InvalidDataException => "Model integrity verification failed. Select Apply to download again.",
                    HttpRequestException => "Could not download the vector model. Check the internet connection, then select Apply to retry.",
                    UnauthorizedAccessException => "The model directory is not writable. Choose another directory, then select Apply.",
                    IOException => "Vector setup could not finish. Check the connection, disk space and model directory, then select Apply to retry.",
                    _ => "Vector setup failed. Select Apply to retry, or choose another model directory.",
                };
                SetStatus(VectorSearchStatusText, true);
            }
        }
        finally
        {
            _vectorConfigurationCancellation = null;
            if (!_disposed)
            {
                IsModelDownloading = false;
                IsVectorConfigurationBusy = false;
            }
        }
    }
}
