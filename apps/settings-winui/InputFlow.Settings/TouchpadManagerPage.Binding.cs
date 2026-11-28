using InputFlow.Settings.Core;
using InputFlow_Settings.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using static InputFlow_Settings.MainPage;

namespace InputFlow_Settings;

public sealed partial class TouchpadManagerPage
{
    private RuleTriggerFields _triggerFields = null!;

    private void InitializeBindingEditor()
    {
        _triggerFields = new(TriggerTypeCombo, PrimaryKeyPicker, SecondaryKeyPicker, MouseButtonCombo,
            TimeoutBox, DirectionCombo, DirectionDistanceBox, DirectionDurationBox, DirectionToleranceBox);
        MouseButtonCombo.ItemsSource = InputCatalog.MouseButtons
            .Select(value => new LocalizedChoice<string>(value, MouseButtonLabel(value))).ToList();
        DirectionCombo.ItemsSource = InputCatalog.MouseDirections
            .Select(value => new LocalizedChoice<MouseDirection>(value, DirectionLabel(value))).ToList();
        SelectChoice(MouseButtonCombo, "Right");
        SelectChoice(DirectionCombo, MouseDirection.Right);
        TriggerTypeCombo.SelectedIndex = 0;
    }

    private void OpenBindingEditor(BindingEdit slot, RuleTrigger? trigger)
    {
        if (_busy || _presentationBinding is not null) return;
        _presentationBinding = slot;
        DoubleTapChoice.Visibility = Visible(Supports("key_double_tap"));
        BindingTitle.Text = AppResources.Format("Presentation_BindingTitleFormat", slot.Label);
        ClearBindingButton.Visibility = Visible(slot.Optional);
        _triggerFields.Populate(trigger ?? (Supports("key_double_tap")
            ? new DoubleTapTrigger(KeyIdentity.Logical("A"))
            : new KeyChordTrigger(KeyIdentity.Logical("A"), KeyIdentity.Logical("B"))));
        BindingError.IsOpen = false;
        RefreshPageVisibility();
        PageScroll.ChangeView(null, 0, null, disableAnimation: true);
        TriggerTypeCombo.Focus(FocusState.Programmatic);
    }

    private void CommitBinding_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || !TryReadBinding(out RuleTrigger? trigger)) return;
        SavePresentationBinding(trigger);
        FinishBinding();
    }

    private void FinishBinding()
    {
        _presentationBinding = null;
        Refresh();
        if (_page == "panel") NumpadStart.Focus(FocusState.Programmatic);
        else if (_page == "pointer") PresentationEdit.Focus(FocusState.Programmatic);
    }

    private void CancelBinding_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy) FinishBinding();
    }

    private void ClearBinding_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        SavePresentationBinding(null);
        FinishBinding();
    }

    private bool TryReadBinding(out RuleTrigger? trigger)
    {
        if (_triggerFields.TryRead(out trigger, out string? message)) return true;
        _activate?.Invoke();
        BindingError.Title = AppResources.Get("RuleEditor_ErrorTitle");
        BindingError.Message = message;
        BindingError.IsOpen = true;
        return false;
    }

    private async void KeyPicker_CaptureRequested(object? sender, EventArgs e)
    {
        if (!_busy && sender is KeyPicker picker && _host is not null) await _host.StartManagerCaptureAsync(picker);
    }

    private async void RecordMouseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_busy && _host is not null)
            await _host.StartManagerCaptureAsync(null, button => SelectChoice(MouseButtonCombo, button));
    }

    private void TriggerTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        string type = SelectedTriggerType();
        SecondKeyPanel.Visibility = type == "key_chord" ? Visibility.Visible : Visibility.Collapsed;
        MousePanel.Visibility = type is "key_mouse_button" or "hold_mouse_button" ? Visibility.Visible : Visibility.Collapsed;
        TimeoutPanel.Visibility = type is "hold" or "hold_mouse_button" ? Visibility.Visible : Visibility.Collapsed;
        DirectionPanel.Visibility = type == "mouse_direction" ? Visibility.Visible : Visibility.Collapsed;
        TimeoutHelpText.Text = type == "hold_mouse_button"
            ? AppResources.Get("RuleEditor_HoldMouseHelp")
            : AppResources.Get("RuleEditor_HoldHelp");
    }

    private string SelectedTriggerType() =>
        (TriggerTypeCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "key_chord";


}
