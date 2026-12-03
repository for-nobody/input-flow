using InputFlow.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace InputFlow_Settings;

public sealed partial class MainPage
{
    private TouchpadManagerWindow? _manager;
    private bool _managerActivationPending;
    internal DraftSession SharedDraft => _draft;
    internal AgentConnectionCoordinator? Agent => _coordinator;
    internal CancellationToken PageToken => _pageLifetime.Token;
    internal bool IsCapturing => _captureIntent.IsInProgress;
    private InfoBar ActiveCaptureBar => _captureFromManager && _manager is { } manager
        ? manager.Page.CaptureFeedback : CaptureBar;
    internal bool Connected => _coordinator?.Connection.ControlConnected == true;
    private bool CanConfigure => Connected && _coordinator?.Connection.EventStreamConnected == true
        && _coordinator.AgentExitedAbnormally == false && _coordinator.LatestStatus?.Tray?.CanConfigure != false;

    internal bool Supports(string capability) =>
        _coordinator?.Handshake?.Capabilities.Contains(capability, StringComparer.Ordinal) == true;

    private void RefreshTouchpadControls()
    {
        DoubleTapChoice.Visibility = Visible(Supports("key_double_tap"));
        ConfigDocument? confirmed = Agent?.LatestConfig;
        ConfigDocument? draft = _draft.IsLoaded ? _draft.Draft : null;
        bool supported = Supports("touch_click") && confirmed?.SchemaVersion >= 5 && draft?.SchemaVersion >= 5;
        bool draftEnabled = supported && draft!.Touchpad.ExperimentalEnabled;
        bool enabled = draftEnabled && confirmed!.Touchpad.ExperimentalEnabled;
        bool pending = supported && _draft.IsDirty;

        _refreshingTouchpad = true;
        InputRulesEnabled.IsOn = draft?.InputRulesEnabled ?? true;
        InputRulesEnabled.IsEnabled = draft?.SchemaVersion >= 9 && CanConfigure && !_busy;
        bool? rulesPreference = ConfirmedRulePreference;
        InputRulesStatus.Text = AppResources.Get(rulesPreference switch
        {
            true => "RulesMaster_ConfirmedOn",
            false => "RulesMaster_ConfirmedOff",
            null => "InputRules_AwaitingAuthority",
        });
        if (rulesPreference.HasValue && draft is not null && draft.InputRulesEnabled != rulesPreference.Value)
            InputRulesStatus.Text += " " + AppResources.Get("RulesMaster_DraftPending");
        InputRulesStatus.Visibility = Visible(confirmed?.SchemaVersion >= 9);
        TouchpadExperimentEnabled.IsOn = draftEnabled;
        TouchpadExperimentEnabled.IsEnabled = supported && CanConfigure && !_busy;
        _refreshingTouchpad = false;
        RefreshRuleControl();
        TouchpadPending.Visibility = Visible(pending);
        TouchpadSaveButton.IsEnabled = CanConfigure && !_busy && pending;
        TouchpadOverview.Visibility = Visible(enabled);
        OpenTouchpadManager.IsEnabled = enabled && CanConfigure && !_busy && !IsCapturing;
        TouchpadExperimentStatus.Text = !Connected
            ? AppResources.Get(confirmed is null ? "Connection_OfflineMessage" : "Manager_LastKnownStatus")
            : !supported
                ? AppResources.Get("Manager_Unsupported")
                : confirmed!.Touchpad.ExperimentalEnabled != draftEnabled
                    ? AppResources.Get("Touchpad_Pending")
                    : AppResources.Get(enabled ? "Manager_ExperimentOn" : "Touchpad_Disabled");

        if (enabled)
        {
            AgentStatus? status = Agent?.LatestStatus;
            TouchClickSummary.Text = TouchpadStateText.Summary(confirmed!.Touchpad.ClickEnabled, status, TouchpadStateText.Click(status?.Touchpad), Connected);
            bool pointer = Supports("presentation_pointer") && confirmed.SchemaVersion >= 6;
            bool panel = Supports("touchpad_numpad") && confirmed.SchemaVersion >= 7;
            PointerSummaryGroup.Visibility = Visible(pointer);
            PanelSummaryGroup.Visibility = Visible(panel);
            if (pointer)
                PointerSummary.Text = TouchpadStateText.Summary(confirmed.Presentation.Enabled, status, TouchpadStateText.Pointer(status?.Presentation), Connected);
            if (panel)
            {
                bool virtualPanel = Supports("touchpad_virtual_panel") && confirmed.SchemaVersion >= 8;
                PanelSummaryTitle.Text = AppResources.Get(virtualPanel ? "Panel_Title" : "Panel_LegacyTitle");
                PanelSummary.Text = TouchpadStateText.Summary(confirmed.Numpad.Enabled, status, TouchpadStateText.Panel(status?.Numpad, virtualPanel), Connected);
            }
        }

        if (Connected && enabled) _touchpadStatusTimer.Start();
        else _touchpadStatusTimer.Stop();
        _manager?.Page.Refresh();
        if (_managerActivationPending && Agent?.Connection.Kind == AgentConnectionKind.Online &&
            confirmed is not null && !_busy && !IsCapturing)
        {
            _managerActivationPending = false;
            if (CanConfigure && confirmed.Touchpad.ExperimentalEnabled)
            {
                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    if (_busy || IsCapturing)
                    {
                        _managerActivationPending = true;
                    }
                    else if (CanConfigure && Agent?.LatestConfig?.Touchpad.ExperimentalEnabled == true)
                    {
                        OpenManagerWindow();
                    }
                });
            }
        }
    }

    private void InputRulesEnabled_Toggled(object sender, RoutedEventArgs e)
    {
        if (_refreshingTouchpad || !_draft.IsLoaded || _busy || !CanConfigure) return;
        _draft.SetInputRulesEnabled(InputRulesEnabled.IsOn);
    }

    private async void TouchpadExperimentEnabled_Toggled(object sender, RoutedEventArgs e)
    {
        if (_refreshingTouchpad || !_draft.IsLoaded || _busy || !CanConfigure) return;
        bool enable = TouchpadExperimentEnabled.IsOn;
        if (enable == _draft.Draft.Touchpad.ExperimentalEnabled) return;
        if (enable)
        {
            _draft.SetTouchpad(_draft.Draft.Touchpad with { ExperimentalEnabled = true });
            RefreshTouchpadControls();
            return;
        }

        if (!TryBeginOperation()) return;
        try
        {
            if (!await SettleCaptureAsync()) return;
            if (_manager is { } manager && !await TryCloseManagerAsync(manager)) return;
            _draft.SetTouchpad(_draft.Draft.Touchpad with { ExperimentalEnabled = false });
        }
        finally { EndOperation(); }
    }

    private void OpenTouchpadManager_Click(object sender, RoutedEventArgs e)
    {
        if (!OpenTouchpadManager.IsEnabled) return;
        OpenManagerWindow();
    }

    internal void RequestTouchpadManager()
    {
        _managerActivationPending = true;
        RefreshTouchpadControls();
    }

    private void OpenManagerWindow()
    {
        if (_manager is null)
        {
            var window = new TouchpadManagerWindow(this);
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_manager, window)) _manager = null;
            };
            _manager = window;
        }
        _manager.BringForward();
    }

    internal async Task RequestCloseManagerAsync(TouchpadManagerWindow manager)
    {
        if (!TryBeginOperation())
        {
            manager.Page.ShowOperation(AppResources.Get("ApplyAll_Busy"),
                AppResources.Get("Manager_CloseBusy"), InfoBarSeverity.Warning);
            return;
        }
        bool closed;
        try { closed = await SettleCaptureAsync() && await TryCloseManagerAsync(manager); }
        finally { EndOperation(); }
        if (closed)
        {
            App.ActivateMainWindow();
            OpenTouchpadManager.Focus(FocusState.Programmatic);
        }
    }

    private async Task<bool> TryCloseManagerAsync(TouchpadManagerWindow manager)
    {
        TouchpadManagerPage.ClosePlan? plan = await manager.Page.PrepareCloseAsync();
        if (plan is null || !manager.Page.StageClosePlan(plan)) return false;
        manager.ClosePrepared();
        return true;
    }

    private async Task<bool> SettleCaptureAsync()
    {
        await CancelCaptureBestEffortAsync();
        if (_captureIntent.IsInProgress && _startingCapture is { } start) await start;
        return !_captureIntent.IsInProgress;
    }

    public async Task<bool> PrepareToCloseAsync()
    {
        if (!TryBeginOperation())
        {
            ShowMessage(AppResources.Get("ApplyAll_Busy"), AppResources.Get("Manager_CloseBusy"), InfoBarSeverity.Warning);
            return false;
        }
        try
        {
            if (!await SettleCaptureAsync()) return false;
            TouchpadManagerWindow? manager = _manager;
            TouchpadManagerPage.ClosePlan? plan = manager is null ? null : await manager.Page.PrepareCloseAsync();
            if (manager is not null && plan is null) return false;
            if (HasUnsavedChanges || plan?.HasChanges == true)
            {
                App.ActivateMainWindow();
                var dialog = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    Title = AppResources.Get("CloseDialog_Title"),
                    Content = AppResources.Get("CloseDialog_Message"),
                    PrimaryButtonText = AppResources.Get("CloseDialog_SaveAndExit"),
                    IsPrimaryButtonEnabled = Connected,
                    SecondaryButtonText = AppResources.Get("CloseDialog_ExitWithoutSaving"),
                    CloseButtonText = AppResources.Get("Common_Back"),
                    DefaultButton = ContentDialogButton.Primary,
                };
                ContentDialogResult choice = await dialog.ShowAsync();
                if (choice == ContentDialogResult.None) return false;
                if (choice == ContentDialogResult.Primary)
                {
                    bool editingRule = RuleEditor.Visibility == Visibility.Visible;
                    RuleDocument? rule = null;
                    if (editingRule && !TryBuildEditedRule(out rule, out string? error))
                    {
                        RootNavigation.SelectedItem = RulesNavigation;
                        ShowEditorError(error ?? AppResources.Get("RuleEditor_CannotCommit"));
                        return false;
                    }
                    if (manager is not null && !manager.Page.StageClosePlan(plan!)) return false;
                    if (editingRule)
                    {
                        _draft.UpsertRule(rule!, _editingOriginalId);
                        RuleEditor.Visibility = Visibility.Collapsed;
                        UpdateResponsiveEditor();
                    }
                    if (_draft.IsDirty && (await ApplyDraftAsync(XamlRoot))?.IsApplied != true) return false;
                }
            }
            manager?.ClosePrepared();
            return true;
        }
        finally { EndOperation(); }
    }

    internal static Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;
}
