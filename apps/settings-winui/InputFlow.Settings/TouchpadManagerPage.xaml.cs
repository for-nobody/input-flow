using InputFlow.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace InputFlow_Settings;

public sealed partial class TouchpadManagerPage : UserControl
{
    private MainPage? _host;
    private Action? _activate;
    private string _page = "overview";
    private bool _refreshingTouchpad;
    private bool _localDialogOpen;
    private bool _closingCanvases;
    private DraftSession _draft => _host!.SharedDraft;
    private AgentConnectionCoordinator? _coordinator => _host?.Agent;
    private bool _busy => _host is null || _draft.OperationInProgress || _host.IsCapturing || !_host.Connected;
    private bool Supports(string capability) => _host?.Supports(capability) == true;
    private static Visibility Visible(bool value) => MainPage.Visible(value);
    internal InfoBar CaptureFeedback => CaptureBar;
    internal bool HasLocalEdits => _presentationEdit is not null || _presentationBinding is not null ||
        _localDialogOpen || _panelEditors.Values.Any(editor => editor.HasLocalEdits);
    internal string LocalizationSmokeTouchClickOff => TouchClickEnabled.OffContent?.ToString() ?? "";
    internal string LocalizationSmokeTouchClickRisk => TouchClickRisk.Text;
    internal string LocalizationSmokePresentationName => Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(PresentationEnabled);
    internal string LocalizationSmokeNavigationName => Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(Navigation);

    public TouchpadManagerPage()
    {
        InitializeComponent();
        Language = AppResources.CurrentLanguageTag;
        InitializeBindingEditor();
    }

    internal TouchpadManagerPage(MainPage host, Action activate) : this()
    {
        _host = host;
        _activate = activate;
        Refresh();
    }

    internal void Refresh()
    {
        if (_host is null) return;
        ConfigDocument? formal = _coordinator?.LatestConfig;
        ConfigDocument? draft = _draft.IsLoaded ? _draft.Draft : null;
        AgentStatus? status = _coordinator?.LatestStatus;
        bool connected = _host.Connected;
        bool enabled = formal?.Touchpad.ExperimentalEnabled == true && draft?.Touchpad.ExperimentalEnabled == true;
        bool click = enabled && Supports("touch_click") && draft!.SchemaVersion >= 5 && formal!.SchemaVersion >= 5;
        bool pointer = enabled && Supports("presentation_pointer") && draft!.SchemaVersion >= 6 && formal!.SchemaVersion >= 6;
        bool panel = enabled && Supports("touchpad_numpad") && draft!.SchemaVersion >= 7 && formal!.SchemaVersion >= 7;
        bool virtualPanel = panel && Supports("touchpad_virtual_panel") && draft!.SchemaVersion >= 8 && formal!.SchemaVersion >= 8;

        ApplyButton.IsEnabled = connected && !_draft.OperationInProgress && _draft.IsDirty;
        RetryButton.Visibility = Visible(!connected);
        RetryButton.IsEnabled = !_draft.OperationInProgress && !_host.IsCapturing;
        string connection = !connected
            ? AppResources.Get(formal is null ? "Connection_OfflineMessage" : "Manager_LastKnownStatus")
            : !enabled
                ? AppResources.Get("Manager_Unavailable")
                : AppResources.Get(status?.Suspended == true ? "Touchpad_Paused" : "Manager_ExperimentOn");
        SharedState.Text = _draft.OperationInProgress
            ? AppResources.Get("Manager_OperationInProgress")
            : _draft.IsDirty ? $"{AppResources.Get("Touchpad_Pending")} {connection}" : connection;
        ClickNavigation.Visibility = ClickOverview.Visibility = Visible(click);
        PointerNavigation.Visibility = PointerOverview.Visibility = Visible(pointer);
        PanelNavigation.Visibility = PanelOverview.Visibility = Visible(panel);
        if ((_page == "click" && !click) || (_page == "pointer" && !pointer) || (_page == "panel" && !panel))
            Navigate("overview");
        EditSurface.IsEnabled = !_busy;
        RefreshPageVisibility();

        if (click)
        {
            _refreshingTouchpad = true;
            TouchClickEnabled.IsOn = draft!.Touchpad.ClickEnabled;
            TouchShort.Value = draft.Touchpad.ShortMilliseconds;
            TouchHold.Value = draft.Touchpad.HoldMilliseconds;
            TouchMovement.Value = draft.Touchpad.MovementMillimeters;
            _refreshingTouchpad = false;
            ClickOverviewText.Text = TouchpadStateText.Summary(
                formal!.Touchpad.ClickEnabled, status, TouchpadStateText.Click(status?.Touchpad), connected);
            TouchClickStatus.Text = TouchpadStateText.Summary(
                formal.Touchpad.ClickEnabled, status, TouchpadStateText.ClickDetails(status?.Touchpad), connected);
        }
        if (pointer) RefreshPresentationControls(formal!, draft!);
        if (panel) RefreshNumpadControls(formal!, draft!, virtualPanel);
    }

    private void RefreshPageVisibility()
    {
        bool binding = _presentationBinding is not null;
        OverviewPage.Visibility = Visible(!binding && _page == "overview");
        ClickPage.Visibility = Visible(!binding && _page == "click");
        PointerPage.Visibility = Visible(!binding && _page == "pointer");
        PanelPage.Visibility = Visible(!binding && _page == "panel");
        BindingEditor.Visibility = Visible(binding);
    }

    private void Navigation_DisplayModeChanged(NavigationView sender, NavigationViewDisplayModeChangedEventArgs args)
    {
        if (ManagerActions is not null)
        {
            ManagerActions.Margin = new Thickness(args.DisplayMode == NavigationViewDisplayMode.Minimal ? 32 : 0, 0, 0, 0);
        }
    }

    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (PageScroll is null) return;
        _page = args.SelectedItemContainer?.Tag as string ?? "overview";
        RefreshPageVisibility();
        PageScroll?.ChangeView(null, 0, null, disableAnimation: true);
    }

    private void Navigate(string page)
    {
        Navigation.SelectedItem = page switch
        {
            "click" => ClickNavigation,
            "pointer" => PointerNavigation,
            "panel" => PanelNavigation,
            _ => OverviewNavigation,
        };
    }

    private void Navigate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string page }) Navigate(page);
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_host is not null) await _host.ApplyAllAsync(XamlRoot);
    }

    private async void Retry_Click(object sender, RoutedEventArgs e)
    {
        if (_host is not null) await _host.RetryConnectionAsync();
    }

    private async void CancelCapture_Click(object sender, RoutedEventArgs e)
    {
        if (_host is not null) await _host.CancelCaptureBestEffortAsync();
    }

    private async void CancelCapture_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_host?.IsCapturing != true) return;
        args.Handled = true;
        await _host.CancelCaptureBestEffortAsync();
    }

    internal void SetRecording(bool active)
    {
        foreach (PanelCanvasWindow canvas in _panelEditors.Values) canvas.SetRecording(active);
    }

    internal void ShowOperation(string title, string message, InfoBarSeverity severity)
    {
        OperationBar.Title = title;
        OperationBar.Message = message;
        OperationBar.Severity = severity;
        OperationBar.IsOpen = true;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(OperationBar, $"{title}. {message}");
    }

    private void TouchClickEnabled_Toggled(object sender, RoutedEventArgs e)
    {
        if (_refreshingTouchpad || _busy) return;
        _draft.SetTouchpad(_draft.Draft.Touchpad with { ClickEnabled = TouchClickEnabled.IsOn });
    }

    private void TouchParameter_Changed(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_refreshingTouchpad || _busy || !double.IsFinite(args.NewValue)) return;
        TouchpadDocument current = _draft.Draft.Touchpad;
        _draft.SetTouchpad(sender == TouchShort
            ? current with { ShortMilliseconds = (ulong)Math.Round(args.NewValue) }
            : sender == TouchHold
                ? current with { HoldMilliseconds = (ulong)Math.Round(args.NewValue) }
                : current with { MovementMillimeters = args.NewValue });
    }

    private async Task<ContentDialogResult> ShowLocalDialogAsync(ContentDialog dialog)
    {
        if (_localDialogOpen) return ContentDialogResult.None;
        _localDialogOpen = true;
        try { return await dialog.ShowAsync(); }
        finally { _localDialogOpen = false; }
    }

    internal sealed record ClosePlan(IReadOnlyList<PanelCanvasWindow> SaveCanvases, bool SaveBinding, bool SavePresentation)
    {
        public bool HasChanges => SaveCanvases.Count > 0 || SaveBinding || SavePresentation;
    }

    internal async Task<ClosePlan?> PrepareCloseAsync()
    {
        if (_localDialogOpen)
        {
            _activate?.Invoke();
            ShowOperation(AppResources.Get("Manager_CloseTitle"),
                AppResources.Get("Manager_FinishDialog"), InfoBarSeverity.Warning);
            return null;
        }

        bool saveBinding = false;
        bool savePresentation = false;
        if (_presentationBinding is not null || _presentationEdit is not null)
        {
            _activate?.Invoke();
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = AppResources.Get("Manager_CloseTitle"),
                Content = AppResources.Get("Manager_CloseMessage"),
                PrimaryButtonText = AppResources.Get("Manager_SaveAndContinue"),
                SecondaryButtonText = AppResources.Get("Manager_DiscardAndContinue"),
                CloseButtonText = AppResources.Get("Manager_CancelClose"),
                DefaultButton = ContentDialogButton.Close,
            };
            ContentDialogResult choice = await ShowLocalDialogAsync(dialog);
            if (choice == ContentDialogResult.None) return null;
            saveBinding = choice == ContentDialogResult.Primary && _presentationBinding is not null;
            savePresentation = choice == ContentDialogResult.Primary && _presentationEdit is not null;
        }
        foreach (PanelCanvasWindow canvas in _panelEditors.Values) canvas.SetClosePlanning(true);
        var save = new List<PanelCanvasWindow>();
        foreach (PanelCanvasWindow canvas in _panelEditors.Values.ToArray())
        {
            PanelCanvasWindow.CloseChoice choice = await canvas.AskCloseAsync();
            if (choice == PanelCanvasWindow.CloseChoice.Cancel) return null;
            if (choice == PanelCanvasWindow.CloseChoice.Save) save.Add(canvas);
        }
        return new(save, saveBinding, savePresentation);
    }

    internal bool StageClosePlan(ClosePlan plan)
    {
        RuleTrigger? binding = null;
        if (plan.SaveBinding && !TryReadBinding(out binding)) return false;
        if (plan.SavePresentation && !TryReadPresentationFields()) return false;

        string? error = _draft.SavePanelCanvases(plan.SaveCanvases.Select(canvas => canvas.PendingDraft).ToArray(),
            isBusy: false, out string? layout);
        if (error is not null)
        {
            if (layout is not null && _panelEditors.TryGetValue(layout, out PanelCanvasWindow? canvas))
                canvas.ShowSaveError(error);
            return false;
        }
        foreach (PanelCanvasWindow canvas in plan.SaveCanvases) canvas.MarkStaged();
        if (plan.SaveBinding)
        {
            SavePresentationBinding(binding);
            FinishBinding();
        }
        if (plan.SavePresentation) CommitPresentationEdit();
        return true;
    }

    internal void ResumeCanvases()
    {
        foreach (PanelCanvasWindow canvas in _panelEditors.Values) canvas.SetClosePlanning(false);
    }

    internal void CloseCanvases()
    {
        _closingCanvases = true;
        foreach (PanelCanvasWindow canvas in _panelEditors.Values.ToArray()) canvas.ClosePrepared();
    }
}
