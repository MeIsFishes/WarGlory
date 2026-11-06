using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using BbxEditor.Wpf.Services;
using BbxEditor.Wpf.ViewModels;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace BbxEditor.Wpf.Views;

public partial class DesignPlanViewerControl : UserControl
{
    private WebView2? _browser;
    private CoreWebView2? _core;
    private MarkdownPreviewDocument? _previewDocument;
    private int _lifetime;
    private ulong _navigationId;
    private string? _renderedMarkdown;
    private string? _renderedDocumentPath;

    public DesignPlanViewerControl()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DataContextChanged += OnDataContextChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs args) => _ = ShowDocumentAsync();

    private void OnUnloaded(object sender, RoutedEventArgs args) => ReleaseBrowser();

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is not DesignPlanDocumentViewModel viewModel)
        {
            UpdateAssociatedDocumentButtons(null);
            ReleaseBrowser();
            ShowStatus("Select a Markdown document to preview.", false);
            return;
        }

        UpdateAssociatedDocumentButtons(viewModel);
        _ = ShowDocumentAsync();
    }

    private async Task ShowDocumentAsync()
    {
        if (!IsLoaded || DataContext is not DesignPlanDocumentViewModel) return;
        if (_browser is not null)
        {
            if (_core is not null) RenderCurrentDocument();
            return;
        }

        var browser = new WebView2
        {
            DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 35, 37, 40),
        };
        var lifetime = ++_lifetime;
        _browser = browser;
        BrowserHost.Children.Add(browser);
        ShowStatus("Loading preview...", false);
        try
        {
            var environment = await MarkdownPreviewEnvironment.GetAsync();
            if (!IsCurrent(browser, lifetime)) return;
            await browser.EnsureCoreWebView2Async(environment);
            if (!IsCurrent(browser, lifetime)) return;

            _core = browser.CoreWebView2;
            _core.Settings.IsStatusBarEnabled = false;
            _core.NavigationStarting += Browser_NavigationStarting;
            _core.NavigationCompleted += Browser_NavigationCompleted;
            _core.NewWindowRequested += Browser_NewWindowRequested;
            _core.ProcessFailed += Browser_ProcessFailed;
            RenderCurrentDocument();
        }
        catch (Exception exception)
        {
            // A detached control must not update or dispose a newer browser after awaiting initialization.
            if (!IsCurrent(browser, lifetime)) return;
            Debug.WriteLine("Markdown preview initialization failed: " + exception);
            ReleaseBrowser();
            ShowStatus(exception is WebView2RuntimeNotFoundException
                ? "Microsoft Edge WebView2 Runtime is required to display Markdown. Install it, then select Retry."
                : "Could not initialize the Markdown preview. Check the available disk space and local folder permissions, then select Retry.", true);
        }
    }

    private bool IsCurrent(WebView2 browser, int lifetime) =>
        IsLoaded && lifetime == _lifetime && ReferenceEquals(browser, _browser);

    private void RenderCurrentDocument()
    {
        if (_core is null || DataContext is not DesignPlanDocumentViewModel viewModel) return;
        var documentPath = viewModel.DesignPlan.FilePath ?? Path.Combine(AppContext.BaseDirectory, "preview.md");
        var markdown = viewModel.DesignPlan.Markdown;
        if (string.Equals(_renderedMarkdown, markdown, StringComparison.Ordinal) &&
            string.Equals(_renderedDocumentPath, documentPath, StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            _previewDocument ??= new MarkdownPreviewDocument();
            var contentUri = _previewDocument.Update(markdown, documentPath);
            ShowStatus("Loading preview...", false);
            _core.Navigate(contentUri.AbsoluteUri);
            _renderedMarkdown = markdown;
            _renderedDocumentPath = documentPath;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Markdown preview rendering failed: " + exception);
            ReleaseBrowser();
            ShowStatus("Could not render the Markdown preview. Check the available disk space and local folder permissions, then select Retry.", true);
        }
    }

    private void ShowStatus(string message, bool retry)
    {
        PreviewStatusText.Text = message;
        RetryButton.Visibility = retry ? Visibility.Visible : Visibility.Collapsed;
        LoadingOverlay.Visibility = Visibility.Visible;
        // WebView2 is an HWND host, so a WPF overlay alone cannot cover its native child window.
        if (_browser is not null) _browser.Visibility = Visibility.Hidden;
    }

    private void RetryButton_Click(object sender, RoutedEventArgs args)
    {
        ReleaseBrowser();
        _ = ShowDocumentAsync();
    }

    private void ReleaseBrowser()
    {
        ++_lifetime;
        var browser = _browser;
        var core = _core;
        _browser = null;
        _core = null;
        _navigationId = 0;
        _renderedMarkdown = null;
        _renderedDocumentPath = null;
        if (core is not null)
        {
            core.NavigationStarting -= Browser_NavigationStarting;
            core.NavigationCompleted -= Browser_NavigationCompleted;
            core.NewWindowRequested -= Browser_NewWindowRequested;
            core.ProcessFailed -= Browser_ProcessFailed;
        }
        BrowserHost.Children.Clear();
        if (browser is not null)
        {
            try { browser.Dispose(); }
            catch (Exception exception) when (exception is COMException or InvalidOperationException)
            {
                Debug.WriteLine("Markdown preview browser disposal failed: " + exception);
            }
        }
        _previewDocument?.Dispose();
        _previewDocument = null;
    }

    private void UpdateAssociatedDocumentButtons(DesignPlanDocumentViewModel? viewModel)
    {
        var hasPlan = !string.IsNullOrWhiteSpace(viewModel?.DesignPlan.PlanPath);
        var hasReview = !string.IsNullOrWhiteSpace(viewModel?.DesignPlan.ReviewPath);
        var isGoal = viewModel?.DesignPlan.IsGoal == true;
        PlanButton.Content = isGoal ? "Milestone" : "Open Plan";
        ReviewButton.Content = isGoal ? "Review" : "Open Review";
        PlanButton.IsEnabled = !isGoal || (System.IO.File.Exists(viewModel?.DesignPlan.PlanPath) &&
            !string.Equals(viewModel?.DesignPlan.FilePath, viewModel?.DesignPlan.PlanPath, StringComparison.OrdinalIgnoreCase));
        ReviewButton.IsEnabled = !isGoal || (System.IO.File.Exists(viewModel?.DesignPlan.ReviewPath) &&
            !string.Equals(viewModel?.DesignPlan.FilePath, viewModel?.DesignPlan.ReviewPath, StringComparison.OrdinalIgnoreCase));
        PlanButton.ToolTip = isGoal && !System.IO.File.Exists(viewModel?.DesignPlan.PlanPath) ? "Milestone document is not available yet." : null;
        ReviewButton.ToolTip = isGoal && !System.IO.File.Exists(viewModel?.DesignPlan.ReviewPath) ? "Review document is not available yet." : null;
        PlanButton.Visibility = hasPlan ? Visibility.Visible : Visibility.Collapsed;
        ReviewButton.Visibility = hasReview ? Visibility.Visible : Visibility.Collapsed;
        AssociatedDocumentsBar.Visibility = hasPlan || hasReview ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PlanButton_Click(object sender, RoutedEventArgs args) =>
        OpenAssociatedDocument("Plan", (DataContext as DesignPlanDocumentViewModel)?.DesignPlan.PlanPath);

    private void ReviewButton_Click(object sender, RoutedEventArgs args) =>
        OpenAssociatedDocument("Review", (DataContext as DesignPlanDocumentViewModel)?.DesignPlan.ReviewPath);

    private void OpenAssociatedDocument(string documentType, string? path)
    {
        if (DataContext is not DesignPlanDocumentViewModel viewModel || string.IsNullOrWhiteSpace(path)) return;
        if (viewModel.DesignPlan.IsGoal)
        {
            viewModel.Owner.SwitchGoalDocument(viewModel, path);
            return;
        }
        viewModel.Owner.OpenAssociatedDesignPlan(path, $"{documentType}: {viewModel.DesignPlan.Title}");
    }

    private void Browser_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs args)
    {
        if (!ReferenceEquals(sender, _core)) { args.Cancel = true; return; }
        var navigation = ClassifyNavigation(args.Uri);
        if (navigation.Kind == MarkdownPreviewNavigationKind.PreviewDocument)
        {
            _navigationId = Math.Max(_navigationId, args.NavigationId);
            return;
        }
        args.Cancel = true;
        QueueNavigation(navigation);
    }

    private void Browser_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs args)
    {
        if (!ReferenceEquals(sender, _core) || args.NavigationId != _navigationId) return;
        if (args.IsSuccess)
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
            if (_browser is not null) _browser.Visibility = Visibility.Visible;
        }
        else if (args.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
        {
            ShowStatus("Could not load the Markdown preview. Select Retry to reload it.", true);
        }
    }

    private void Browser_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs args)
    {
        args.Handled = true;
        if (ReferenceEquals(sender, _core)) QueueNavigation(ClassifyNavigation(args.Uri));
    }

    private void Browser_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs args)
    {
        if (!ReferenceEquals(sender, _core)) return;
        ShowStatus("The Markdown preview stopped unexpectedly. Select Retry to reopen it.", true);
    }

    private MarkdownPreviewNavigationResult ClassifyNavigation(string uri) =>
        MarkdownPreviewNavigation.Classify(_previewDocument?.ContentUri, uri,
            (DataContext as DesignPlanDocumentViewModel)?.DesignPlan.FilePath);

    private void QueueNavigation(MarkdownPreviewNavigationResult navigation)
    {
        var lifetime = _lifetime;
        // Changing editor tabs or showing dialogs from inside a WebView2 callback causes reentrancy.
        _ = Dispatcher.BeginInvoke(new Action(() => _ = RouteNavigationAsync(navigation, lifetime)));
    }

    private async Task RouteNavigationAsync(MarkdownPreviewNavigationResult navigation, int lifetime)
    {
        if (!IsLoaded || lifetime != _lifetime || navigation.TargetUri is not { } targetUri) return;

        try
        {
            if (navigation.Kind == MarkdownPreviewNavigationKind.Anchor)
            {
                if (_core is not null)
                    await _core.ExecuteScriptAsync("window.location.hash = " + JsonSerializer.Serialize(Uri.UnescapeDataString(targetUri.Fragment[1..])) + ";");
                return;
            }
            if (navigation.Kind == MarkdownPreviewNavigationKind.PreviewDocument)
            {
                _core?.Navigate(targetUri.AbsoluteUri);
                return;
            }
            if (navigation.Kind is not (MarkdownPreviewNavigationKind.DocumentLink or MarkdownPreviewNavigationKind.External)) return;
            if (navigation.Kind == MarkdownPreviewNavigationKind.DocumentLink && DataContext is DesignPlanDocumentViewModel viewModel &&
                viewModel.Owner is not null && viewModel.Owner.TryOpenDesignPlanLink(targetUri)) return;
            _ = Process.Start(new ProcessStartInfo(targetUri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Could not open a Markdown document link: " + exception);
            if (!IsLoaded || lifetime != _lifetime) return;
            if (DataContext is DesignPlanDocumentViewModel currentViewModel)
                currentViewModel.Owner?.SetStatus("Could not open the document link.", true);
        }
    }
}
