using InputFlow.Settings.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using static InputFlow_Settings.MainPage;

namespace InputFlow_Settings;

public sealed partial class TouchpadManagerPage
{
    private bool _refreshingNumpad;

    private void RefreshNumpadControls(ConfigDocument formal, ConfigDocument draft, bool virtualPanel)
    {
        NumpadDocument config = draft.Numpad;
        NumpadCardTitle.Text = AppResources.Get(virtualPanel ? "Panel_Title" : "Panel_LegacyTitle");
        PanelOverviewButton.Content = NumpadCardTitle.Text;
        AutomationProperties.SetName(PanelOverviewButton, NumpadCardTitle.Text);
        PanelNavigation.Content = NumpadCardTitle.Text;
        AutomationProperties.SetName(PanelNavigation, NumpadCardTitle.Text);
        NumpadEnabled.Header = NumpadCardTitle.Text;
        AutomationProperties.SetName(NumpadEnabled, NumpadCardTitle.Text);
        PanelManagement.Visibility = Visible(virtualPanel);
        _refreshingNumpad = true;
        NumpadEnabled.IsOn = config.Enabled;
        NumpadGuideChoice.SelectedIndex = (int)config.Guide;
        _refreshingNumpad = false;

        UpdateNumpadBinding(NumpadStart, AppResources.Get(virtualPanel ? "Panel_Start" : "Numpad_Start"), config.Start);
        UpdateNumpadBinding(NumpadStop, AppResources.Get(virtualPanel ? "Panel_Stop" : "Numpad_Stop"), config.Stop);
        AutomationProperties.SetName(NumpadGuideChoice, AppResources.Get(virtualPanel ? "Panel_Guide" : "Panel_LegacyGuide"));
        NumpadStatus? status = _coordinator?.LatestStatus?.Numpad;
        NumpadState.Text = TouchpadStateText.Summary(formal.Numpad.Enabled,
            _coordinator?.LatestStatus, TouchpadStateText.Panel(status, virtualPanel), _host!.Connected);
        PanelLayout? active = formal.Numpad.Panel?.Layouts.FirstOrDefault(layout => layout.Id == status?.ActiveLayout);
        PanelOverviewText.Text = active is not null
            ? AppResources.Format("Manager_ActiveLayout", NumpadState.Text, LayoutName(active))
            : AppResources.Format("Manager_PanelOverview", NumpadState.Text, RuleRow.TriggerLabel(formal.Numpad.Start));
        NumpadCounts.Text = status is null ? string.Empty : AppResources.Format(
            "Numpad_Counts", status.Confirmed, status.Cancelled, status.InsertedInputs);
        if (virtualPanel) RefreshPanelManagement();
    }

    private static void UpdateNumpadBinding(Button button, string label, RuleTrigger trigger)
    {
        string key = RuleRow.TriggerLabel(trigger);
        button.Content = $"{label} · {key}";
        AutomationProperties.SetName(button, AppResources.Format("Presentation_EditBindingFormat", label, key));
    }

    private void NumpadEnabled_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_refreshingNumpad && !_busy)
            _draft.SetNumpad(_draft.Draft.Numpad with { Enabled = NumpadEnabled.IsOn });
    }

    private void NumpadGuide_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingNumpad && !_busy && NumpadGuideChoice.SelectedIndex >= 0)
            _draft.SetNumpad(_draft.Draft.Numpad with { Guide = (NumpadGuide)NumpadGuideChoice.SelectedIndex });
    }

    private void NumpadBinding_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        NumpadDocument config = _draft.Draft.Numpad;
        bool start = ReferenceEquals(sender, NumpadStart);
        bool panel = Supports("touchpad_virtual_panel");
        string label = AppResources.Get(panel
            ? (start ? "Panel_Start" : "Panel_Stop") : (start ? "Numpad_Start" : "Numpad_Stop"));
        OpenBindingEditor(new BindingEdit(
            start ? PresentationOperation.NumpadStart : PresentationOperation.NumpadStop,
            null, label, false),
            start ? config.Start : config.Stop);
    }
}
