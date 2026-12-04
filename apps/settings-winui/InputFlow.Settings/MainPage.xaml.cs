using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using InputFlow.Protocol;
using InputFlow.Settings.Core;
using InputFlow_Settings.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace InputFlow_Settings;

public sealed partial class MainPage : Page
{
    private readonly DraftSession _draft = new();
    private readonly RuleTriggerFields _triggerFields;
    private readonly List<KeyPicker> _actionPickers = [];
    private readonly CancellationTokenSource _pageLifetime = new();
    private readonly CaptureUiIntentTracker _captureIntent = new();
    private AgentConnectionCoordinator? _coordinator;
    private ConfigSaveService? _saveService;
    private string _connectionMessage = string.Empty;
    private string? _editingOriginalId;
    private bool _refreshingRules;
    private bool _busy => _draft.OperationInProgress;
    private KeyPicker? _captureKeyTarget;
    private Action<string>? _captureMouseTarget;
    private bool _captureFromManager;
    private Task? _startingCapture;
    private CancellationTokenSource? _captureCountdown;
    private DispatcherTimer? _directionPreviewTimer;
    private Stopwatch? _directionPreviewClock;
    private CursorPoint _directionPreviewOrigin;
    private bool _initializingLanguage = true;
    private bool _refreshingTouchpad;
    private bool _readingTouchpadStatus;
    private readonly DispatcherTimer _touchpadStatusTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out CursorPoint point);

    public MainPage()
    {
        InitializeComponent();
        _triggerFields = new(TriggerTypeCombo, PrimaryKeyPicker, SecondaryKeyPicker, MouseButtonCombo,
            TimeoutBox, DirectionCombo, DirectionDistanceBox, DirectionDurationBox, DirectionToleranceBox);
        Language = AppResources.CurrentLanguageTag;
        MouseButtonCombo.ItemsSource = InputCatalog.MouseButtons
            .Select(value => new LocalizedChoice<string>(value, MouseButtonLabel(value)))
            .ToList();
        SelectChoice(MouseButtonCombo, "Right");
        DirectionCombo.ItemsSource = InputCatalog.MouseDirections
            .Select(value => new LocalizedChoice<MouseDirection>(value, DirectionLabel(value)))
            .ToList();
        SelectChoice(DirectionCombo, MouseDirection.Right);
        TriggerTypeCombo.SelectedIndex = 0;
        LanguageCombo.SelectedItem = LanguageCombo.Items
            .OfType<ComboBoxItem>()
            .First(item => string.Equals(item.Tag as string, App.LanguagePreference, StringComparison.Ordinal));
        _initializingLanguage = false;
        Assembly assembly = typeof(MainPage).Assembly;
        VersionText.Text = AppResources.Format("About_VersionFormat",
            assembly.GetName().Version!.ToString(3), RuntimeInformation.ProcessArchitecture);
        AboutCopyrightText.Text = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;
        _draft.Changed += Draft_Changed;
        _touchpadStatusTimer.Tick += TouchpadStatusTimer_Tick;
        SizeChanged += MainPage_SizeChanged;
    }

    public bool HasUnsavedChanges => _draft.IsDirty || RuleEditor.Visibility == Visibility.Visible;

    internal string LocalizationSmokeRulesText => RulesNavigation.Content?.ToString() ?? string.Empty;

    internal string LocalizationSmokeTouchpadName =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(TouchpadExperimentEnabled);

    internal string LocalizationSmokeNavigationName =>
        Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(RootNavigation);

    internal bool LocalizationSmokeRuleControl(string unavailableLabel)
    {
        RefreshRuleControl();
        return !InputRulesButton.IsEnabled && InputRulesButton.Label == unavailableLabel &&
            AutomationProperties.GetName(InputRulesButton) == unavailableLabel;
    }

    internal bool LocalizationSmokeAbout(
        string title, string version, string license, string notices, string project, string issues) =>
        AboutTitle.Text == title &&
        VersionText.Text == version &&
        AboutCopyrightText.Text == "Copyright (c) 2026 for-nobody" &&
        Equals(AboutLicenseButton.Content, license) &&
        Equals(AboutNoticesButton.Content, notices) &&
        Equals(AboutProjectLink.Content, project) &&
        Equals(AboutIssuesLink.Content, issues) &&
        AboutProjectLink.NavigateUri?.AbsoluteUri == "https://github.com/for-nobody/input-flow" &&
        AboutIssuesLink.NavigateUri?.AbsoluteUri == "https://github.com/for-nobody/input-flow/issues";

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _coordinator = (AgentConnectionCoordinator)e.Parameter;
        _saveService = new ConfigSaveService(_coordinator);
        _coordinator.ConnectionChanged += Coordinator_ConnectionChanged;
        _coordinator.AuthorityChanged += Coordinator_AuthorityChanged;
        _coordinator.CaptureCompleted += Coordinator_CaptureCompleted;
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        if (_coordinator is null)
        {
            return;
        }

        try
        {
            await _coordinator.ConnectAsync(_pageLifetime.Token);
        }
        catch (Exception error)
        {
            ShowMessage(AppResources.Get("Connection_NotConnectedTitle"), FriendlyError(error), InfoBarSeverity.Error);
        }
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        _touchpadStatusTimer.Stop();
        StopDirectionPreview(AppResources.Get("Preview_Stopped"), resetProgress: false);
        _pageLifetime.Cancel();
        _captureCountdown?.Cancel();
        if (_coordinator is not null)
        {
            _coordinator.ConnectionChanged -= Coordinator_ConnectionChanged;
            _coordinator.AuthorityChanged -= Coordinator_AuthorityChanged;
            _coordinator.CaptureCompleted -= Coordinator_CaptureCompleted;
        }
    }

    private void Coordinator_ConnectionChanged(object? sender, AgentConnectionSnapshot snapshot) =>
        DispatcherQueue.TryEnqueue(() =>
        {
            if (_coordinator is { } coordinator) UpdateConnection(coordinator.Connection);
        });

    private void Coordinator_AuthorityChanged(object? sender, EventArgs e) =>
        DispatcherQueue.TryEnqueue(ApplyAuthoritySnapshot);

    private void Coordinator_CaptureCompleted(object? sender, CaptureTerminal terminal) =>
        DispatcherQueue.TryEnqueue(() => HandleCaptureTerminal(terminal));

    private void UpdateConnection(AgentConnectionSnapshot snapshot)
    {
        if (!snapshot.ControlConnected && _directionPreviewTimer is not null)
        {
            StopDirectionPreview(AppResources.Get("Preview_ConnectionLost"), resetProgress: false);
        }
        ConnectionBar.IsOpen = true;
        ConnectionBar.Title = snapshot.Kind == AgentConnectionKind.Online
            ? AppResources.Get("Connection_OnlineTitle")
            : AppResources.Get("Connection_StatusTitle");
        _connectionMessage = ConnectionMessage(snapshot.Kind);
        RefreshBrandStatus();
        UpdateShortWindowLayout();
        RefreshTouchpadControls();
    }

    private void ApplyAuthoritySnapshot()
    {
        if (!_busy && _coordinator?.LatestConfig is ConfigDocument formal)
        {
            if (!_draft.IsLoaded)
            {
                _draft.Load(formal);
                EmergencyKeyPicker.SetIdentity(formal.EmergencyBypassKey);
            }
            else if (!_draft.IsDirty && RuleEditor.Visibility != Visibility.Visible && _manager?.Page.HasLocalEdits != true
                && !ConfigCodec.DeepEquals(_draft.FormalSnapshot, formal))
            {
                _draft.Load(formal);
                EmergencyKeyPicker.SetIdentity(formal.EmergencyBypassKey);
            }
            else if (!ConfigCodec.DeepEquals(_draft.FormalSnapshot, formal) &&
                !_draft.TryRebaseInputRulesPreference(formal))
            {
                ShowMessage(
                    AppResources.Get("Authority_ChangedTitle"),
                    AppResources.Get("Authority_ChangedMessage"),
                    InfoBarSeverity.Warning);
            }
        }

        if (_coordinator?.LatestStatus is AgentStatus status)
        {
            string suspension = status.Suspended
                ? AppResources.Get("Status_Suspended")
                : AppResources.Get("Status_Running");
            string statusSummary = AppResources.Format(
                "Status_SummaryFormat",
                status.Phase,
                suspension,
                status.RuleCount,
                status.ApplyReconciliation);
            AgentStatusText.Text = statusSummary;
            AgentErrorText.Text = status.LastError ?? string.Empty;
            if (_coordinator.Connection.Kind == AgentConnectionKind.Online)
            {
                ConnectionBar.IsOpen = true;
                ConnectionBar.Title = AppResources.Get("Connection_OnlineTitle");
                _connectionMessage = status.LastError is null
                    ? statusSummary
                    : AppResources.Format("Status_WithLastErrorFormat", statusSummary, status.LastError);
                ConnectionBar.Severity = status.ApplyReconciliation == "recovery_required" || status.LastError is not null
                    ? InfoBarSeverity.Warning
                    : InfoBarSeverity.Success;
                UpdateShortWindowLayout();
            }
        }
        RefreshBrandStatus();
        RefreshTouchpadControls();
    }

    private void RefreshBrandStatus()
    {
        InputFlowIcon icon = WindowBranding.IconFor(_coordinator);
        string title = AppResources.Get($"TrayStatus_{icon}");
        string? reason = icon switch
        {
            InputFlowIcon.Error => _coordinator?.AgentExitedAbnormally == true
                ? "TrayReason_Exited" : "TrayReason_Hook",
            InputFlowIcon.Warning when _coordinator?.Connection.Kind != AgentConnectionKind.Online
                => _coordinator?.LatestStatus is null ? "TrayReason_Connection" : "TrayReason_LastKnown",
            InputFlowIcon.Warning => _coordinator?.LatestStatus?.Tray?.Health switch
            {
                "touchpad_unavailable" => "TrayReason_Touchpad",
                "touchpad_output_fault" => "TrayReason_Output",
                "config_unavailable" => "TrayReason_Config",
                _ => "TrayReason_Connection",
            },
            InputFlowIcon.Paused => _coordinator?.LatestStatus?.Suspended == true
                ? "TrayReason_Pause" : "TrayReason_BothOff",
            _ => null,
        };
        TrayStatusText.Text = reason is null ? title : $"{title} ({AppResources.Get(reason)})";
        if (icon is InputFlowIcon.Warning or InputFlowIcon.Error)
        {
            ConnectionBar.Severity = icon == InputFlowIcon.Error ? InfoBarSeverity.Error : InfoBarSeverity.Warning;
            if (_coordinator?.Connection.Kind != AgentConnectionKind.Online)
            {
                _connectionMessage = TrayStatusText.Text;
                UpdateShortWindowLayout();
            }
        }
        else
        {
            ConnectionBar.Severity = _coordinator?.LatestStatus?.LastError is null
                ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        }
        SaveButton.IsEnabled = SettingsApplyButton.IsEnabled = CanConfigure && !_busy;
        AgentStatus? status = _coordinator?.LatestStatus;
        bool paused = status?.Suspended == true;
        string globalLabel = AppResources.Get(paused ? "AgentPause_ResumeAll" : "AgentPause_PauseAll");
        AgentPauseLabel.Text = globalLabel;
        AgentPauseIcon.Symbol = paused ? Symbol.Play : Symbol.Pause;
        AutomationProperties.SetName(AgentPauseButton, globalLabel);
        ToolTipService.SetToolTip(AgentPauseButton, globalLabel);
        AgentPauseButton.IsEnabled = status is not null && Connected && icon != InputFlowIcon.Error && !_busy;
        RulesGlobalPause.Visibility = Visible(Connected && paused);
    }

    private bool? ConfirmedRulePreference => Connected && Supports("config_v9")
        ? _coordinator?.LatestStatus?.ConfirmedInputRulesEnabled(_coordinator.LatestConfig) : null;

    private void RefreshRuleControl()
    {
        bool? enabled = ConfirmedRulePreference;
        string label = AppResources.Get(enabled switch
        {
            true => "InputRules_Pause",
            false => "InputRules_Resume",
            null => "InputRules_Unavailable",
        });
        InputRulesButton.Label = label;
        InputRulesIcon.Symbol = enabled == false ? Symbol.Play : Symbol.Pause;
        InputRulesIcon.Visibility = Visible(enabled.HasValue);
        InputRulesButton.IsEnabled = enabled.HasValue && CanConfigure && !_busy && !IsCapturing &&
            _coordinator?.LatestStatus is { Phase: "ready", CaptureActive: false,
                ApplyReconciliation: not ("pending" or "recovery_required") };
        string description = InputRulesButton.IsEnabled ? label : AppResources.Get("InputRules_AwaitingAuthority");
        AutomationProperties.SetName(InputRulesButton, label);
        AutomationProperties.SetHelpText(InputRulesButton, description);
        ToolTipService.SetToolTip(InputRulesButton, description);
    }

    private async void AboutLegal_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        if (button.Tag is not string file) return;
        string contents;
        try
        {
            contents = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            contents = AppResources.Format("About_LegalUnavailable", file);
        }

        var text = new TextBlock { Text = contents, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true };
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = button.Content,
            Content = new ScrollViewer { Content = text, MaxHeight = 340 },
            CloseButtonText = AppResources.Get("About_Close"),
            DefaultButton = ContentDialogButton.Close,
        };
        await dialog.ShowAsync();
    }

    private void Draft_Changed(object? sender, EventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            DirtyText.Visibility = SettingsDraftStatus.Visibility = Visible(_draft.IsDirty);
            RefreshRuleList();
            if (_draft.IsLoaded)
            {
                EmergencyKeyPicker.SetIdentity(_draft.Draft.EmergencyBypassKey);
            }
            RefreshTouchpadControls();
        });
    }

    private async void TouchpadStatusTimer_Tick(object? sender, object e)
    {
        if (_readingTouchpadStatus || _busy || _coordinator?.Connection.ControlConnected != true) return;
        _readingTouchpadStatus = true;
        try
        {
            await _coordinator.GetStatusAsync(_pageLifetime.Token);
        }
        catch (Exception) when (!_coordinator.Connection.ControlConnected || _pageLifetime.IsCancellationRequested)
        {
            RefreshTouchpadControls();
        }
        catch (Exception error)
        {
            _touchpadStatusTimer.Stop();
            ShowMessage(AppResources.Get("Touchpad_StatusUnknown"), FriendlyError(error), InfoBarSeverity.Warning);
        }
        finally
        {
            _readingTouchpadStatus = false;
        }
    }

    private async void RetryConnection_Click(object sender, RoutedEventArgs e) => await RetryConnectionAsync();

    internal async Task RetryConnectionAsync()
    {
        if (_coordinator is null || _busy) return;
        if (!TryBeginOperation()) return;
        try
        {
            await _coordinator.ReconnectAsync(_pageLifetime.Token);
        }
        catch (Exception error)
        {
            ShowMessage(AppResources.Get("Reconnect_FailedTitle"), FriendlyError(error), InfoBarSeverity.Error);
        }
        finally
        {
            EndOperation();
        }
    }

    private async void Reload_Click(object sender, RoutedEventArgs e)
    {
        if (_coordinator is null || _busy) return;
        if (RuleEditor.Visibility == Visibility.Visible || _manager?.Page.HasLocalEdits == true || IsCapturing)
        {
            ShowMessage(AppResources.Get("ApplyAll_LocalTitle"), AppResources.Get("ApplyAll_LocalEdits"), InfoBarSeverity.Warning);
            return;
        }
        if (!TryBeginOperation()) return;
        try
        {
            if (_draft.IsDirty)
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    Title = AppResources.Get("ReloadDialog_Title"),
                    Content = AppResources.Get("ReloadDialog_Message"),
                    PrimaryButtonText = AppResources.Get("ReloadDialog_DiscardAndReload"),
                    CloseButtonText = AppResources.Get("Common_Cancel"),
                    DefaultButton = ContentDialogButton.Close,
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            }

            ConfigDocument formal = await _coordinator.GetConfigAsync(_pageLifetime.Token);
            await _coordinator.GetStatusAsync(_pageLifetime.Token);
            _draft.Load(formal);
            ShowMessage(
                AppResources.Get("Reload_CompleteTitle"),
                AppResources.Get("Reload_CompleteMessage"),
                InfoBarSeverity.Success);
        }
        catch (Exception error)
        {
            ShowMessage(AppResources.Get("Reload_FailedTitle"), FriendlyError(error), InfoBarSeverity.Error);
        }
        finally
        {
            EndOperation();
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e) => await ApplyAllAsync(XamlRoot);

    internal async Task ApplyAllAsync(XamlRoot owner)
    {
        if (_saveService is null || !_draft.IsLoaded || _coordinator?.Connection.ControlConnected != true) return;
        if (_captureIntent.IsInProgress)
        {
            ShowMessage(AppResources.Get("ApplyAll_Busy"), AppResources.Get("ApplyAll_FinishCapture"), InfoBarSeverity.Warning);
            return;
        }
        if (RuleEditor.Visibility == Visibility.Visible || _manager?.Page.HasLocalEdits == true)
        {
            ShowMessage(AppResources.Get("ApplyAll_LocalTitle"), AppResources.Get("ApplyAll_LocalEdits"), InfoBarSeverity.Warning);
            return;
        }
        if (!TryBeginOperation()) return;
        try { await ApplyDraftAsync(owner); }
        finally { EndOperation(); }
    }

    private async Task<SaveResult?> ApplyDraftAsync(XamlRoot owner)
    {
        ShowMessage(AppResources.Get("ApplyAll_Busy"), AppResources.Get("ApplyAll_Saving"), InfoBarSeverity.Informational);
        try
        {
            ConfigDocument draft = _draft.Draft;
            ConfigDocument baseline = _draft.FormalSnapshot;
            SaveResult result = await _saveService!.SaveAsync(draft, baseline, _pageLifetime.Token);
            if (result is { Kind: SaveResultKind.ExternalChangeDetected, ConfirmedFormal: { } shownFormal })
            {
                ShowMessage(AppResources.Get("Save_ExternalChangeTitle"),
                    AppResources.Get("Save_ExternalChangeMessage"), InfoBarSeverity.Warning);
                var dialog = new ContentDialog
                {
                    XamlRoot = owner,
                    Title = AppResources.Get("Save_ExternalChangeTitle"),
                    Content = AppResources.Get("Save_ExternalChangeMessage"),
                    PrimaryButtonText = AppResources.Get("Save_ConfirmOverwrite"),
                    SecondaryButtonText = AppResources.Get("Common_Reload"),
                    CloseButtonText = AppResources.Get("Save_KeepDraft"),
                    DefaultButton = ContentDialogButton.Close,
                };
                ContentDialogResult decision = await dialog.ShowAsync();
                if (decision == ContentDialogResult.Primary)
                {
                    result = await _saveService.SaveAsync(draft, shownFormal, _pageLifetime.Token);
                }
                else
                {
                    if (decision == ContentDialogResult.Secondary)
                    {
                        ConfigDocument formal = await _coordinator!.GetConfigAsync(_pageLifetime.Token);
                        _draft.Load(formal);
                        ShowMessage(AppResources.Get("Reload_CompleteTitle"),
                            AppResources.Get("Reload_CompleteMessage"), InfoBarSeverity.Success);
                    }
                    return result;
                }
            }

            if (result.IsApplied && result.ConfirmedFormal is not null) _draft.AcceptSaved(result.ConfirmedFormal);

            string details = SaveMessage(result.Kind, result.CleanupWarnings.Count > 0);
            if (result.ValidationErrors.Count > 0)
                details += $"\n• {string.Join("\n• ", result.ValidationErrors)}";
            if (result.CleanupWarnings.Count > 0)
                details += AppResources.Format("Save_CleanupWarningsFormat",
                    string.Join(AppResources.Get("Common_ListSeparator"), result.CleanupWarnings));
            ShowMessage(
                result.IsApplied ? AppResources.Get("Save_CompleteTitle") : SaveTitle(result.Kind),
                details, result.IsApplied ? InfoBarSeverity.Success : SaveSeverity(result.Kind));
            return result;
        }
        catch (Exception error)
        {
            ShowMessage(
                AppResources.Get("Save_IncompleteTitle"),
                AppResources.Format("Save_IncompleteMessageFormat", FriendlyError(error)),
                InfoBarSeverity.Error);
            return null;
        }
    }

    private async void InputRulesButton_Click(object sender, RoutedEventArgs e)
    {
        if (_saveService is null || _coordinator?.LatestConfig is not { } formal ||
            _coordinator.LatestStatus?.ConfirmedInputRulesEnabled(formal) is not bool enabled ||
            !InputRulesButton.IsEnabled || !TryBeginOperation()) return;

        string title;
        string message;
        InfoBarSeverity severity;
        try
        {
            SaveResult result = await _saveService.SetInputRulesEnabledAsync(formal, !enabled, _pageLifetime.Token);
            title = result.IsApplied ? AppResources.Get("InputRules_Updated") : SaveTitle(result.Kind);
            message = result.Kind switch
            {
                SaveResultKind.Applied => AppResources.Get(enabled ? "RulesMaster_ConfirmedOff" : "RulesMaster_ConfirmedOn"),
                SaveResultKind.ExternalChangeDetected => AppResources.Get("InputRules_ChangedElsewhere"),
                _ => SaveMessage(result.Kind, result.CleanupWarnings.Count > 0),
            };
            severity = result.IsApplied ? InfoBarSeverity.Success : SaveSeverity(result.Kind);
            if (result.CleanupWarnings.Count > 0)
                message += AppResources.Format("Save_CleanupWarningsFormat",
                    string.Join(AppResources.Get("Common_ListSeparator"), result.CleanupWarnings));
        }
        catch (Exception error)
        {
            title = AppResources.Get("Save_IncompleteTitle");
            message = AppResources.Format("Save_IncompleteMessageFormat", FriendlyError(error));
            severity = InfoBarSeverity.Error;
        }
        finally
        {
            EndOperation();
        }

        if (InputRulesButton.IsEnabled) InputRulesButton.Focus(FocusState.Programmatic);
        ShowMessage(title, message, severity);
    }

    private async void PauseResume_Click(object sender, RoutedEventArgs e)
    {
        if (_coordinator?.LatestStatus is not AgentStatus status || _busy) return;
        string title;
        string message;
        InfoBarSeverity severity;
        if (!TryBeginOperation()) return;
        try
        {
            AgentStatus confirmed = status.Suspended
                ? await _coordinator.ResumeAsync(_pageLifetime.Token)
                : await _coordinator.PauseAsync(_pageLifetime.Token);
            title = confirmed.Suspended
                ? AppResources.Get("Runtime_PausedTitle")
                : AppResources.Get("Runtime_ResumedTitle");
            message = AppResources.Get("Runtime_ControlConfirmedMessage");
            severity = InfoBarSeverity.Success;
        }
        catch (Exception error)
        {
            title = AppResources.Get("Runtime_ControlFailedTitle");
            message = FriendlyError(error);
            severity = InfoBarSeverity.Error;
        }
        finally
        {
            EndOperation();
        }

        if (sender is Control invokingControl)
        {
            invokingControl.Focus(FocusState.Programmatic);
        }
        ShowMessage(title, message, severity);
    }

    private async void RefreshStats_Click(object sender, RoutedEventArgs e)
    {
        if (_coordinator is null || _busy) return;
        if (!TryBeginOperation()) return;
        try
        {
            AgentStats stats = await _coordinator.GetStatsAsync(_pageLifetime.Token);
            StatsText.Text = AppResources.Format(
                "Diagnostics_StatsFormat",
                stats.ObservedEvents,
                stats.OutputBatchesSent,
                stats.OutputBatchesFailed,
                stats.OutputBatchesDropped,
                FormatPercentiles(stats.CallbackLatencyMicroseconds),
                FormatPercentiles(stats.HoldDelayMicroseconds));
        }
        catch (Exception error)
        {
            StatsText.Text = AppResources.Format("Diagnostics_QueryFailedFormat", FriendlyError(error));
        }
        finally
        {
            EndOperation();
        }
    }

    private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializingLanguage || LanguageCombo.SelectedItem is not ComboBoxItem item ||
            item.Tag is not string language || !UiLanguagePreference.IsSupported(language))
        {
            return;
        }

        try
        {
            App.LanguagePreferenceStore.Save(language);
            string title = AppResources.Get("Language_RestartTitle");
            string message = AppResources.Get("Language_RestartMessage");
            LanguageRestartBar.Title = title;
            LanguageRestartBar.Message = message;
            LanguageRestartBar.IsOpen = true;
            AnnounceLiveRegion(LanguageRestartBar, $"{title}. {message}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            LanguageRestartBar.IsOpen = false;
            ShowMessage(
                AppResources.Get("Language_SaveFailedTitle"),
                AppResources.Get("Language_SaveFailedMessage"),
                InfoBarSeverity.Error);
        }
    }

    private void RootNavigation_DisplayModeChanged(NavigationView sender, NavigationViewDisplayModeChangedEventArgs args)
    {
        if (ConnectionBar is not null)
        {
            // Minimal mode places the pane toggle over the leading edge of the content.
            ConnectionBar.Margin = new Thickness(args.DisplayMode == NavigationViewDisplayMode.Minimal ? 32 : 0, 0, 0, 0);
        }
    }

    private void RootNavigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        string tag = (args.SelectedItemContainer?.Tag as string) ?? "rules";
        RulesHost.Visibility = tag == "rules" ? Visibility.Visible : Visibility.Collapsed;
        TouchpadPage.Visibility = tag == "touchpad" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
        AboutPage.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AddRule_Click(object sender, RoutedEventArgs e)
    {
        if (!_draft.IsLoaded) return;
        _editingOriginalId = null;
        EditorTitle.Text = AppResources.Get("RuleEditor_NewTitle");
        RuleIdBox.Text = $"rule-{Guid.NewGuid():N}"[..13];
        EditorEnabled.IsOn = true;
        TriggerTypeCombo.SelectedIndex = 0;
        PrimaryKeyPicker.SetIdentity(KeyIdentity.Logical("A"));
        SecondaryKeyPicker.SetIdentity(KeyIdentity.Logical("B"));
        SelectChoice(MouseButtonCombo, "Right");
        TimeoutBox.Value = 250;
        SelectChoice(DirectionCombo, MouseDirection.Right);
        DirectionDistanceBox.Value = 80;
        DirectionDurationBox.Value = 500;
        DirectionToleranceBox.Value = 40;
        ClearActionPickers();
        AddActionPicker(KeyIdentity.Logical("LeftCtrl"));
        AddActionPicker(KeyIdentity.Logical("C"));
        EditorInfo.IsOpen = false;
        RuleEditor.Visibility = Visibility.Visible;
        UpdateResponsiveEditor();
        RuleIdBox.Focus(FocusState.Programmatic);
    }

    private void EditRule_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string id || !_draft.IsLoaded) return;
        RuleDocument? rule = _draft.Draft.Rules.FirstOrDefault(candidate => candidate.Id == id);
        if (rule is null) return;
        _editingOriginalId = rule.Id;
        EditorTitle.Text = AppResources.Get("RuleEditor_EditTitle");
        RuleIdBox.Text = rule.Id;
        EditorEnabled.IsOn = rule.Enabled;
        _triggerFields.Populate(rule.Trigger);
        ClearActionPickers();
        foreach (KeyIdentity key in rule.Action.Keys) AddActionPicker(key);
        EditorInfo.IsOpen = false;
        RuleEditor.Visibility = Visibility.Visible;
        UpdateResponsiveEditor();
        RuleIdBox.Focus(FocusState.Programmatic);
    }

    private async void DeleteRule_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string id || !TryBeginOperation()) return;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = AppResources.Format("DeleteDialog_TitleFormat", id),
                Content = AppResources.Get("DeleteDialog_Message"),
                PrimaryButtonText = AppResources.Get("Common_Delete"),
                CloseButtonText = AppResources.Get("Common_Cancel"),
                DefaultButton = ContentDialogButton.Close,
            };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary) _draft.RemoveRule(id);
        }
        finally { EndOperation(); }
    }

    private void TriggerTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        string type = SelectedTriggerType();
        SecondKeyPanel.Visibility = type == "key_chord" ? Visibility.Visible : Visibility.Collapsed;
        MousePanel.Visibility = type is "key_mouse_button" or "hold_mouse_button" ? Visibility.Visible : Visibility.Collapsed;
        TimeoutPanel.Visibility = type is "hold" or "hold_mouse_button" ? Visibility.Visible : Visibility.Collapsed;
        DirectionPanel.Visibility = type == "mouse_direction" ? Visibility.Visible : Visibility.Collapsed;
        if (type != "mouse_direction") StopDirectionPreview(AppResources.Get("Preview_DefaultMessage"), resetProgress: true);
        TimeoutHelpText.Text = type == "hold_mouse_button"
            ? AppResources.Get("RuleEditor_HoldMouseHelp")
            : AppResources.Get("RuleEditor_HoldHelp");
    }

    private void CommitEdit_Click(object sender, RoutedEventArgs e)
    {
        if (!TryBuildEditedRule(out RuleDocument? rule, out string? error))
        {
            ShowEditorError(error ?? AppResources.Get("RuleEditor_Incomplete"));
            return;
        }

        StopDirectionPreview(AppResources.Get("Preview_Stopped"), resetProgress: false);
        _draft.UpsertRule(rule!, _editingOriginalId);
        RuleEditor.Visibility = Visibility.Collapsed;
        UpdateResponsiveEditor();
    }

    private void CancelEdit_Click(object sender, RoutedEventArgs e) => CancelRuleEdit();

    private void CancelRuleEdit()
    {
        StopDirectionPreview(AppResources.Get("Preview_CancelledShort"), resetProgress: false);
        RuleEditor.Visibility = Visibility.Collapsed;
        EditorInfo.IsOpen = false;
        _editingOriginalId = null;
        UpdateResponsiveEditor();
    }

    private bool TryBuildEditedRule(out RuleDocument? rule, out string? error)
    {
        rule = null;
        string id = RuleIdBox.Text.Trim();
        if (id.Length == 0)
        {
            error = AppResources.Get("RuleValidation_IdRequired");
            return false;
        }

        if (!_triggerFields.TryRead(out RuleTrigger? trigger, out error)) return false;
        var actionKeys = new List<KeyIdentity>();
        foreach (KeyPicker picker in _actionPickers)
        {
            if (!picker.TryGetIdentity(out KeyIdentity? key, out error)) return false;
            actionKeys.Add(key!);
        }

        if (actionKeys.Count == 0)
        {
            error = AppResources.Get("RuleValidation_ActionKeyRequired");
            return false;
        }

        rule = new RuleDocument
        {
            Id = id,
            Enabled = EditorEnabled.IsOn,
            Trigger = trigger!,
            Action = new KeyChordAction(actionKeys),
        };
        return true;
    }

    private void StartDirectionPreview_Click(object sender, RoutedEventArgs e)
    {
        if (_captureIntent.IsInProgress)
        {
            ShowEditorError(AppResources.Get("Preview_CaptureActive"));
            return;
        }
        if (DirectionCombo.SelectedItem is not LocalizedChoice<MouseDirection> expectedChoice)
        {
            ShowEditorError(AppResources.Get("RuleValidation_DirectionRequired"));
            return;
        }
        if (!_triggerFields.TryReadDirection(out uint distance, out ulong duration, out uint tolerance, out string? error))
        {
            ShowEditorError(error ?? AppResources.Get("Preview_ParametersIncomplete"));
            return;
        }
        if (!GetCursorPos(out _directionPreviewOrigin))
        {
            ShowEditorError(AppResources.Get("Preview_CursorUnavailable"));
            return;
        }

        StopDirectionPreview("", resetProgress: true);
        EditorInfo.IsOpen = false;
        _directionPreviewClock = Stopwatch.StartNew();
        _directionPreviewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _directionPreviewTimer.Tick += (_, _) => UpdateDirectionPreview(expectedChoice.Value, distance, duration, tolerance);
        _directionPreviewTimer.Start();
        StartDirectionPreviewButton.IsEnabled = false;
        CancelDirectionPreviewButton.IsEnabled = true;
        DirectionPreviewText.Text = AppResources.Format(
            "Preview_StartedFormat",
            _directionPreviewOrigin.X,
            _directionPreviewOrigin.Y,
            duration);
    }

    private void CancelDirectionPreview_Click(object sender, RoutedEventArgs e) =>
        StopDirectionPreview(AppResources.Get("Preview_Cancelled"), resetProgress: false);

    private void UpdateDirectionPreview(MouseDirection expected, uint distance, ulong duration, uint tolerance)
    {
        if (_directionPreviewClock is null || _directionPreviewClock.ElapsedMilliseconds > (long)duration)
        {
            StopDirectionPreview(AppResources.Get("Preview_TimedOut"), resetProgress: false);
            return;
        }
        if (!GetCursorPos(out CursorPoint current))
        {
            StopDirectionPreview(AppResources.Get("Preview_CursorReadFailed"), resetProgress: false);
            return;
        }

        long dx = (long)current.X - _directionPreviewOrigin.X;
        long dy = (long)current.Y - _directionPreviewOrigin.Y;
        ulong absoluteX = (ulong)Math.Abs(dx);
        ulong absoluteY = (ulong)Math.Abs(dy);
        if (absoluteX == absoluteY)
        {
            DirectionPreviewProgress.Value = Math.Min(100, absoluteX * 100.0 / distance);
            DirectionPreviewText.Text = AppResources.Format("Preview_AxisEqualFormat", dx, dy);
            return;
        }

        MouseDirection observed;
        ulong primary;
        ulong offAxis;
        if (absoluteX > absoluteY)
        {
            observed = dx < 0 ? MouseDirection.Left : MouseDirection.Right;
            primary = absoluteX;
            offAxis = absoluteY;
        }
        else
        {
            observed = dy < 0 ? MouseDirection.Up : MouseDirection.Down;
            primary = absoluteY;
            offAxis = absoluteX;
        }

        DirectionPreviewProgress.Value = Math.Min(100, primary * 100.0 / distance);
        bool matches = observed == expected && primary >= distance && offAxis <= tolerance;
        DirectionPreviewText.Text = AppResources.Format(
            "Preview_ProgressFormat",
            DirectionLabel(observed),
            dx,
            dy,
            primary,
            offAxis);
        if (matches)
        {
            StopDirectionPreview(
                AppResources.Format("Preview_MatchedFormat", DirectionLabel(observed)),
                resetProgress: false);
            DirectionPreviewProgress.Value = 100;
        }
    }

    private void StopDirectionPreview(string message, bool resetProgress)
    {
        _directionPreviewTimer?.Stop();
        _directionPreviewTimer = null;
        _directionPreviewClock?.Stop();
        _directionPreviewClock = null;
        if (resetProgress) DirectionPreviewProgress.Value = 0;
        StartDirectionPreviewButton.IsEnabled = true;
        CancelDirectionPreviewButton.IsEnabled = false;
        if (message.Length > 0) DirectionPreviewText.Text = message;
    }

    internal static string DirectionLabel(MouseDirection direction) => direction switch
    {
        MouseDirection.Left => AppResources.Get("Direction_Left"),
        MouseDirection.Right => AppResources.Get("Direction_Right"),
        MouseDirection.Up => AppResources.Get("Direction_Up"),
        MouseDirection.Down => AppResources.Get("Direction_Down"),
        _ => direction.ToString(),
    };

    private void AddActionKey_Click(object sender, RoutedEventArgs e) => AddActionPicker(KeyIdentity.Logical("A"));

    private void AddActionPicker(KeyIdentity key)
    {
        var picker = new KeyPicker();
        picker.SetIdentity(key);
        picker.CaptureRequested += KeyPicker_CaptureRequested;
        var remove = new Button
        {
            Content = AppResources.Get("Common_Remove"),
            VerticalAlignment = VerticalAlignment.Top,
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(
            remove,
            AppResources.Get("ActionKey_RemoveAutomationName"));
        var row = new Grid { ColumnSpacing = 8 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(picker);
        Grid.SetColumn(remove, 1);
        row.Children.Add(remove);
        remove.Click += (_, _) =>
        {
            picker.CaptureRequested -= KeyPicker_CaptureRequested;
            _actionPickers.Remove(picker);
            ActionKeysPanel.Children.Remove(row);
        };
        _actionPickers.Add(picker);
        ActionKeysPanel.Children.Add(row);
    }

    private void ClearActionPickers()
    {
        foreach (KeyPicker picker in _actionPickers) picker.CaptureRequested -= KeyPicker_CaptureRequested;
        _actionPickers.Clear();
        ActionKeysPanel.Children.Clear();
    }

    private async void KeyPicker_CaptureRequested(object? sender, EventArgs e)
    {
        if (sender is KeyPicker picker) await StartCaptureAsync(picker, mouseTarget: false);
    }

    private async void RecordMouseButton_Click(object sender, RoutedEventArgs e) =>
        await StartCaptureAsync(null, mouseTarget: true);

    private Task StartCaptureAsync(KeyPicker? picker, bool mouseTarget) =>
        StartCaptureAsync(picker, mouseTarget ? button => SelectChoice(MouseButtonCombo, button) : null, fromManager: false);

    internal Task StartManagerCaptureAsync(KeyPicker? picker, Action<string>? mouse = null) =>
        StartCaptureAsync(picker, mouse, fromManager: true);

    private Task StartCaptureAsync(KeyPicker? picker, Action<string>? mouse, bool fromManager)
    {
        if (_coordinator?.Connection.ControlConnected != true || _busy || !_captureIntent.TryBegin())
            return Task.CompletedTask;

        StopDirectionPreview(AppResources.Get("Preview_StoppedForCapture"), resetProgress: false);
        _captureKeyTarget = picker;
        _captureMouseTarget = mouse;
        _captureFromManager = fromManager;
        SetCaptureEditorLocked(true);
        ActiveCaptureBar.IsOpen = true;
        ActiveCaptureBar.Title = AppResources.Get("Capture_StartingTitle");
        ActiveCaptureBar.Severity = InfoBarSeverity.Informational;
        ActiveCaptureBar.Message = AppResources.Get("Capture_StartingMessage");
        return _startingCapture = BeginCaptureAsync();
    }

    private async Task BeginCaptureAsync()
    {
        CaptureStarted started;
        try
        {
            started = await _coordinator!.BeginCaptureAsync(10_000, _pageLifetime.Token);
        }
        catch (Exception error)
        {
            bool cancellationRequested = _captureIntent.FailBegin();
            FinishCaptureUi();
            ShowMessage(
                cancellationRequested
                    ? AppResources.Get("Capture_CancelledTitle")
                    : AppResources.Get("Capture_StartFailedTitle"),
                cancellationRequested
                    ? AppResources.Get("Capture_CancelledBeforeStartMessage")
                    : FriendlyError(error),
                cancellationRequested ? InfoBarSeverity.Informational : InfoBarSeverity.Error);
            return;
        }

        CaptureBeginDisposition disposition = _captureIntent.CompleteBegin(started.SessionId);
        if (disposition == CaptureBeginDisposition.CancelImmediately)
        {
            await CancelKnownCaptureAsync(started.SessionId);
            return;
        }

        StartCaptureCountdown(started.SessionId, started.TimeoutMilliseconds);
        if (started.CompletedBeforeResponse is not null) HandleCaptureTerminal(started.CompletedBeforeResponse);
    }

    private void StartCaptureCountdown(ulong sessionId, int timeoutMilliseconds)
    {
        _captureCountdown?.Cancel();
        _captureCountdown = CancellationTokenSource.CreateLinkedTokenSource(_pageLifetime.Token);
        CancellationToken token = _captureCountdown.Token;
        _ = Task.Run(async () =>
        {
            int remaining = (int)Math.Ceiling(timeoutMilliseconds / 1000d);
            while (remaining > 0 && !token.IsCancellationRequested)
            {
                int shown = remaining--;
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (_captureIntent.IsActiveSession(sessionId))
                    {
                        ActiveCaptureBar.Title = AppResources.Format("Capture_CountdownFormat", shown);
                    }
                });
                await Task.Delay(1000, token).ConfigureAwait(false);
            }
        }, token);
    }

    private void HandleCaptureTerminal(CaptureTerminal terminal)
    {
        if (!_captureIntent.TryAcceptTerminal(terminal.SessionId)) return;
        if (terminal.Kind == CaptureTerminalKind.Captured && terminal.Input is CapturedKey key && key.Logical == "Escape")
        {
            FinishCaptureUi();
            ShowMessage(
                AppResources.Get("Capture_CancelledTitle"),
                AppResources.Get("Capture_EscapeReservedMessage"),
                InfoBarSeverity.Informational);
            return;
        }

        if (terminal.Kind == CaptureTerminalKind.Captured && _captureMouseTarget is { } writeMouse && terminal.Input is CapturedMouseButton mouse)
        {
            writeMouse(mouse.Button);
            FinishCaptureUi();
            ShowMessage(
                AppResources.Get("Capture_CompleteTitle"),
                AppResources.Format("Capture_MouseCompleteFormat", MouseButtonLabel(mouse.Button)),
                InfoBarSeverity.Success);
            return;
        }

        if (terminal.Kind == CaptureTerminalKind.Captured && _captureKeyTarget is not null && terminal.Input is CapturedKey capturedKey)
        {
            _captureKeyTarget.SetCaptured(capturedKey);
            FinishCaptureUi();
            ShowMessage(
                AppResources.Get("Capture_CompleteTitle"),
                AppResources.Format("Capture_KeyCompleteFormat", capturedKey.Logical),
                InfoBarSeverity.Success);
            return;
        }

        string mismatch = terminal.Kind == CaptureTerminalKind.Captured
            ? AppResources.Get("Capture_TypeMismatchMessage")
            : CaptureTerminalMessage(terminal.Kind);
        FinishCaptureUi();
        ShowMessage(AppResources.Get("Capture_IncompleteTitle"), mismatch, InfoBarSeverity.Warning);
    }

    private async void CancelCapture_Click(object sender, RoutedEventArgs e) => await CancelCaptureBestEffortAsync();

    internal async Task CancelCaptureBestEffortAsync()
    {
        if (_coordinator is null || !_captureIntent.IsInProgress) return;

        ulong? sessionId = _captureIntent.RequestCancel();
        InvalidateCaptureTarget();
        if (sessionId is null)
        {
            ActiveCaptureBar.IsOpen = true;
            ActiveCaptureBar.Title = AppResources.Get("Capture_CancellingTitle");
            ActiveCaptureBar.Message = AppResources.Get("Capture_CancellingPendingMessage");
            return;
        }

        await CancelKnownCaptureAsync(sessionId.Value);
    }

    private async Task CancelKnownCaptureAsync(ulong sessionId)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        try
        {
            await _coordinator!.CancelCaptureAsync(sessionId, deadline.Token);
            ShowMessage(
                AppResources.Get("Capture_CancelledTitle"),
                AppResources.Get("Capture_CancelledMessage"),
                InfoBarSeverity.Informational);
        }
        catch (Exception error)
        {
            // UI intent is already invalidated. Owner connection disposal and
            // the agent timeout are the final cancellation guarantees.
            ShowMessage(
                AppResources.Get("Capture_CancelIntentTitle"),
                AppResources.Format("Capture_CancelUnconfirmedFormat", FriendlyError(error)),
                InfoBarSeverity.Warning);
        }
        finally
        {
            _captureIntent.CompleteCancellation(sessionId);
            FinishCaptureUi();
        }
    }

    private async void Page_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape && _directionPreviewTimer is not null)
        {
            e.Handled = true;
            StopDirectionPreview(AppResources.Get("Preview_EscapeCancelled"), resetProgress: false);
            return;
        }
        if (e.Key == VirtualKey.Escape && _captureIntent.IsInProgress)
        {
            e.Handled = true;
            await CancelCaptureBestEffortAsync();
        }
    }

    private async void CancelCaptureAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_directionPreviewTimer is not null)
        {
            args.Handled = true;
            StopDirectionPreview(AppResources.Get("Preview_EscapeCancelled"), resetProgress: false);
            return;
        }
        if (!_captureIntent.IsInProgress) return;
        args.Handled = true;
        await CancelCaptureBestEffortAsync();
    }

    private void FinishCaptureUi()
    {
        _captureCountdown?.Cancel();
        _captureCountdown?.Dispose();
        _captureCountdown = null;
        InvalidateCaptureTarget();
        SetCaptureEditorLocked(false);
        ActiveCaptureBar.IsOpen = false;
        ActiveCaptureBar.Title = AppResources.Get("CaptureBar_Title");
    }

    private void InvalidateCaptureTarget()
    {
        _captureKeyTarget = null;
        _captureMouseTarget = null;
    }

    private void SetCaptureEditorLocked(bool locked)
    {
        RuleEditorScroll.IsEnabled = !locked;
        PrimaryKeyPicker.CaptureEnabled = !locked;
        SecondaryKeyPicker.CaptureEnabled = !locked;
        RecordMouseButtonButton.IsEnabled = !locked;
        foreach (KeyPicker picker in _actionPickers) picker.CaptureEnabled = !locked;
        _manager?.Page.SetRecording(locked);
        RefreshTouchpadControls();
    }

    private void SetEmergencyKey_Click(object sender, RoutedEventArgs e)
    {
        if (!_draft.IsLoaded) return;
        if (!EmergencyKeyPicker.TryGetIdentity(out KeyIdentity? key, out string? error) || key?.Mode != KeyMatchMode.Logical)
        {
            ShowMessage(
                AppResources.Get("Emergency_InvalidTitle"),
                error ?? AppResources.Get("Emergency_LogicalRequiredMessage"),
                InfoBarSeverity.Error);
            return;
        }

        _draft.SetEmergencyKey(key);
        ShowMessage(
            AppResources.Get("Draft_UpdatedTitle"),
            AppResources.Get("Emergency_DraftUpdatedMessage"),
            InfoBarSeverity.Informational);
    }

    private void GroupFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingRules) RefreshRuleList();
    }

    private void RefreshRuleList()
    {
        if (!_draft.IsLoaded) return;
        string allRules = AppResources.Get("RuleGroup_All");
        string selected = GroupFilter.SelectedItem as string ?? allRules;
        List<RuleRow> all = _draft.Draft.Rules
            .Select(rule => RuleRow.From(rule, (id, enabled) => _draft.SetRuleEnabled(id, enabled)))
            .ToList();
        List<string> groups = [allRules, .. all.Select(row => row.Group).Distinct().OrderBy(value => value, StringComparer.CurrentCulture)];
        _refreshingRules = true;
        GroupFilter.ItemsSource = groups;
        GroupFilter.SelectedItem = groups.Contains(selected) ? selected : allRules;
        selected = GroupFilter.SelectedItem as string ?? allRules;
        List<RuleRow> shown = selected == allRules ? all : all.Where(row => row.Group == selected).ToList();
        RulesList.ItemsSource = shown;
        EmptyRulesText.Visibility = shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _refreshingRules = false;
    }

    private bool TryBeginOperation()
    {
        if (!_draft.TryBeginOperation()) return false;
        RefreshOperationControls();
        return true;
    }

    private void EndOperation()
    {
        _draft.EndOperation();
        _manager?.Page.ResumeCanvases();
        ApplyAuthoritySnapshot();
        RefreshOperationControls();
    }

    private void RefreshOperationControls()
    {
        RulesHost.IsEnabled = !_busy;
        SettingsPage.IsEnabled = !_busy;
        RefreshBrandStatus();
        RefreshTouchpadControls();
    }

    private void ShowMessage(string title, string message, InfoBarSeverity severity)
    {
        OperationBar.Title = title;
        OperationBar.Message = message;
        OperationBar.Severity = severity;
        OperationBar.IsOpen = true;
        AnnounceOperation($"{title}. {message}", severity);
        _manager?.Page.ShowOperation(title, message, severity);
    }

    private void AnnounceOperation(string announcement, InfoBarSeverity severity)
    {
        AutomationProperties.SetName(OperationBar, announcement);
        DispatcherQueue.TryEnqueue(() =>
        {
            AutomationProperties.SetName(OperationBar, announcement);
            AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(OperationBar)
                ?? FrameworkElementAutomationPeer.CreatePeerForElement(OperationBar);
            peer?.RaiseNotificationEvent(
                severity switch
                {
                    InfoBarSeverity.Success => AutomationNotificationKind.ActionCompleted,
                    InfoBarSeverity.Error => AutomationNotificationKind.ActionAborted,
                    _ => AutomationNotificationKind.Other,
                },
                AutomationNotificationProcessing.ImportantMostRecent,
                announcement,
                "InputFlow.Operation");
        });
    }

    private void ShowEditorError(string message)
    {
        string title = AppResources.Get("RuleEditor_ErrorTitle");
        EditorInfo.Title = title;
        EditorInfo.Message = message;
        EditorInfo.IsOpen = true;
        AnnounceLiveRegion(EditorInfo, $"{title}. {message}");
    }

    private void AnnounceLiveRegion(FrameworkElement element, string announcement)
    {
        AutomationProperties.SetName(element, announcement);
        DispatcherQueue.TryEnqueue(() =>
        {
            AutomationProperties.SetName(element, announcement);
            AutomationPeer? peer = FrameworkElementAutomationPeer.FromElement(element)
                ?? FrameworkElementAutomationPeer.CreatePeerForElement(element);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        });
    }

    private string SelectedTriggerType() =>
        (TriggerTypeCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "key_chord";

    private void MainPage_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateShortWindowLayout();
        UpdateResponsiveEditor();
    }

    private void UpdateShortWindowLayout()
    {
        bool shortWindow = ActualHeight < 350;
        RulesDescription.Visibility = shortWindow ? Visibility.Collapsed : Visibility.Visible;
        bool compactConnection = shortWindow && ConnectionBar.Severity == InfoBarSeverity.Success;
        RetryConnectionButton.Visibility = compactConnection ? Visibility.Collapsed : Visibility.Visible;
        ConnectionBar.Message = compactConnection ? string.Empty : _connectionMessage;
    }

    private void UpdateResponsiveEditor()
    {
        bool narrowEditing = ActualWidth < 920 && RuleEditor.Visibility == Visibility.Visible;
        EditorColumn.Width = RuleEditor.Visibility == Visibility.Visible && !narrowEditing
            ? new GridLength(420)
            : new GridLength(0);
        Grid.SetColumn(RuleEditor, narrowEditing ? 0 : 1);
        Grid.SetColumnSpan(RuleEditor, narrowEditing ? 2 : 1);
        RulesListPane.Visibility = narrowEditing ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string FormatPercentiles(PercentileSummary? summary) => summary is null || summary.Samples == 0
        ? AppResources.Get("Diagnostics_NoSamples")
        : $"n={summary.Samples}, p50={summary.P50}, p95={summary.P95}, p99={summary.P99}, max={summary.Max}";

    private static string ConnectionMessage(AgentConnectionKind kind) => kind switch
    {
        AgentConnectionKind.Connecting => AppResources.Get("Connection_ConnectingMessage"),
        AgentConnectionKind.Online => AppResources.Get("Connection_OnlineMessage"),
        AgentConnectionKind.EventStreamReconnecting => AppResources.Get("Connection_ReconnectingMessage"),
        _ => AppResources.Get("Connection_OfflineMessage"),
    };

    private static string CaptureTerminalMessage(CaptureTerminalKind kind) => kind switch
    {
        CaptureTerminalKind.Cancelled => AppResources.Get("Capture_CancelledMessage"),
        CaptureTerminalKind.TimedOut => AppResources.Get("Capture_TimedOutMessage"),
        CaptureTerminalKind.AgentShutdown => AppResources.Get("Capture_AgentShutdownMessage"),
        CaptureTerminalKind.EventStreamLost => AppResources.Get("Capture_EventStreamLostMessage"),
        _ => AppResources.Get("Capture_TypeMismatchMessage"),
    };

    internal static string FriendlyError(Exception error) => error switch
    {
        TimeoutException => AppResources.Get("Error_Timeout"),
        UnauthorizedAccessException => AppResources.Get("Error_AccessDenied"),
        ProtocolException protocol when protocol.Code == "unsupported_protocol" =>
            AppResources.Get("Error_UnsupportedProtocol"),
        ProtocolException protocol when protocol.Code == "unsupported_schema" =>
            AppResources.Get("Error_UnsupportedSchema"),
        ProtocolException protocol => AppResources.Format("Error_ProtocolFormat", protocol.Code),
        IOException => AppResources.Get("Error_ConnectionInterrupted"),
        InvalidOperationException => AppResources.Get("Error_InvalidState"),
        FormatException => AppResources.Get("Error_InvalidAgentData"),
        _ => AppResources.Format("Error_UnexpectedFormat", error.GetType().Name),
    };

    internal static string MouseButtonLabel(string button) => button switch
    {
        "Left" => AppResources.Get("MouseButton_Left"),
        "Right" => AppResources.Get("MouseButton_Right"),
        "Middle" => AppResources.Get("MouseButton_Middle"),
        "XButton1" => AppResources.Get("MouseButton_XButton1"),
        "XButton2" => AppResources.Get("MouseButton_XButton2"),
        _ => button,
    };

    private static string KeyGroupLabel(KeyIdentity key)
    {
        if (key.Mode == KeyMatchMode.Physical)
        {
            return key.StableName;
        }

        string logical = key.LogicalKey!;
        if (logical is "LeftCtrl" or "RightCtrl") return "Ctrl";
        if (logical is "LeftShift" or "RightShift") return "Shift";
        if (logical is "LeftAlt" or "RightAlt") return "Alt";
        if (logical.StartsWith("Oem", StringComparison.Ordinal)) return AppResources.Get("RuleGroup_Symbols");
        if (logical.StartsWith("Digit", StringComparison.Ordinal)) return AppResources.Get("RuleGroup_Digits");
        if (logical.StartsWith("Numpad", StringComparison.Ordinal)) return AppResources.Get("RuleGroup_Numpad");
        if (logical.Length == 1 && char.IsAsciiLetter(logical[0])) return AppResources.Get("RuleGroup_Letters");
        return logical == "Space" ? AppResources.Get("RuleGroup_Space") : InputCatalog.GroupName(key);
    }

    internal static void SelectChoice<T>(ComboBox comboBox, T value)
    {
        comboBox.SelectedItem = comboBox.Items
            .OfType<LocalizedChoice<T>>()
            .FirstOrDefault(choice => EqualityComparer<T>.Default.Equals(choice.Value, value));
    }

    internal static T SelectedChoice<T>(ComboBox comboBox, T fallback) =>
        comboBox.SelectedItem is LocalizedChoice<T> choice ? choice.Value : fallback;

    private static string SaveTitle(SaveResultKind kind) => kind switch
    {
        SaveResultKind.ExternalChangeDetected => AppResources.Get("Save_ExternalChangeTitle"),
        SaveResultKind.ValidationFailed => AppResources.Get("SaveTitle_ValidationFailed"),
        SaveResultKind.PersistenceFailed => AppResources.Get("SaveTitle_PersistenceFailed"),
        SaveResultKind.RuntimeCancelled => AppResources.Get("SaveTitle_RuntimeCancelled"),
        SaveResultKind.RuntimeFailed => AppResources.Get("SaveTitle_RuntimeFailed"),
        SaveResultKind.RuntimeBusy => AppResources.Get("SaveTitle_RuntimeBusy"),
        SaveResultKind.RolledBackAfterTimeout => AppResources.Get("SaveTitle_RolledBack"),
        SaveResultKind.RecoveryRequired => AppResources.Get("SaveTitle_RecoveryRequired"),
        _ => AppResources.Get("SaveTitle_Unknown"),
    };

    private static string SaveMessage(SaveResultKind kind, bool hasCleanupWarnings) => kind switch
    {
        SaveResultKind.Applied when hasCleanupWarnings => AppResources.Get("SaveMessage_AppliedWithWarnings"),
        SaveResultKind.Applied => AppResources.Get("SaveMessage_Applied"),
        SaveResultKind.ExternalChangeDetected => AppResources.Get("Save_ExternalChangeMessage"),
        SaveResultKind.ValidationFailed => AppResources.Get("SaveMessage_ValidationFailed"),
        SaveResultKind.PersistenceFailed => AppResources.Get("SaveMessage_PersistenceFailed"),
        SaveResultKind.RuntimeCancelled => AppResources.Get("SaveMessage_RuntimeCancelled"),
        SaveResultKind.RuntimeFailed => AppResources.Get("SaveMessage_RuntimeFailed"),
        SaveResultKind.RuntimeBusy => AppResources.Get("SaveMessage_RuntimeBusy"),
        SaveResultKind.RolledBackAfterTimeout => AppResources.Get("SaveMessage_RolledBack"),
        SaveResultKind.RecoveryRequired => AppResources.Get("SaveMessage_RecoveryRequired"),
        _ => AppResources.Get("SaveMessage_Unknown"),
    };

    private static InfoBarSeverity SaveSeverity(SaveResultKind kind) => kind switch
    {
        SaveResultKind.ExternalChangeDetected or SaveResultKind.ValidationFailed or SaveResultKind.RuntimeCancelled or SaveResultKind.RolledBackAfterTimeout => InfoBarSeverity.Warning,
        _ => InfoBarSeverity.Error,
    };

    internal sealed class RuleRow
    {
        private readonly RuleEnablementBinding _enablement;

        private RuleRow(
            string id,
            bool enabled,
            string group,
            string triggerSummary,
            string actionSummary,
            Action<string, bool> enabledChanged)
        {
            Id = id;
            Group = group;
            TriggerSummary = triggerSummary;
            ActionSummary = actionSummary;
            _enablement = new RuleEnablementBinding(id, enabled, enabledChanged);
        }

        public string Id { get; }
        public bool Enabled { get => _enablement.Enabled; set => _enablement.Enabled = value; }
        public string Group { get; }
        public string TriggerSummary { get; }
        public string ActionSummary { get; }
        public string ToggleAutomationName => AppResources.Format("RuleRow_ToggleAutomationNameFormat", Id);
        public string EditAutomationName => AppResources.Format("RuleRow_EditAutomationNameFormat", Id);
        public string DeleteAutomationName => AppResources.Format("RuleRow_DeleteAutomationNameFormat", Id);
        public string RowAutomationName => AppResources.Format(
            "RuleRow_AutomationNameFormat",
            Id,
            TriggerSummary,
            ActionSummary);

        public override string ToString() => RowAutomationName;

        public static RuleRow From(RuleDocument rule, Action<string, bool> enabledChanged) => new(
            rule.Id,
            rule.Enabled,
            KeyGroupLabel(rule.Trigger.FirstKey),
            TriggerLabel(rule.Trigger),
            AppResources.Format("RuleRow_ActionFormat", string.Join(" + ", rule.Action.Keys.Select(KeyLabel))),
            enabledChanged);

        internal static string TriggerLabel(RuleTrigger trigger) => trigger switch
        {
            DoubleTapTrigger tap => AppResources.Format("RuleRow_DoubleTapFormat", KeyLabel(tap.Key)),
            KeyChordTrigger chord => $"{KeyLabel(chord.First)} + {KeyLabel(chord.Second)}",
            KeyMouseButtonTrigger mouse => AppResources.Format(
                "RuleRow_KeyMouseTriggerFormat",
                KeyLabel(mouse.Key),
                MouseButtonLabel(mouse.Button)),
            HoldTrigger hold => AppResources.Format(
                "RuleRow_HoldTriggerFormat",
                KeyLabel(hold.Key),
                hold.TimeoutMilliseconds),
            HoldMouseButtonTrigger holdMouse => AppResources.Format(
                "RuleRow_HoldMouseTriggerFormat",
                KeyLabel(holdMouse.Key),
                holdMouse.TimeoutMilliseconds,
                MouseButtonLabel(holdMouse.Button)),
            MouseDirectionTrigger direction =>
                AppResources.Format(
                    "RuleRow_MouseDirectionTriggerFormat",
                    KeyLabel(direction.Key),
                    DirectionLabel(direction.Direction),
                    direction.MinimumDistancePixels,
                    direction.MaximumDurationMilliseconds,
                    direction.OffAxisTolerancePixels),
            _ => trigger.Type,
        };

        private static string KeyLabel(KeyIdentity key)
        {
            string display = KeyboardNameService.DisplayName(key);
            return display == key.StableName ? display : $"{display} [{key.StableName}]";
        }
    }

    internal sealed record LocalizedChoice<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }
}
