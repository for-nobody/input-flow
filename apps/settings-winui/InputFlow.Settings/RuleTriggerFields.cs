using InputFlow.Settings.Core;
using InputFlow_Settings.Controls;
using Microsoft.UI.Xaml.Controls;
using static InputFlow_Settings.MainPage;

namespace InputFlow_Settings;

internal sealed class RuleTriggerFields(
    ComboBox typeChoice,
    KeyPicker firstKey,
    KeyPicker secondKey,
    ComboBox mouseButton,
    NumberBox timeoutBox,
    ComboBox directionChoiceBox,
    NumberBox distanceBox,
    NumberBox durationBox,
    NumberBox toleranceBox)
{
    public void Populate(RuleTrigger trigger)
    {
        SelectTriggerType(trigger.Type);
        firstKey.SetIdentity(trigger.FirstKey);
        switch (trigger)
        {
            case KeyChordTrigger chord:
                secondKey.SetIdentity(chord.Second);
                break;
            case KeyMouseButtonTrigger mouse:
                SelectChoice(mouseButton, mouse.Button);
                break;
            case HoldTrigger hold:
                timeoutBox.Value = hold.TimeoutMilliseconds;
                break;
            case HoldMouseButtonTrigger holdMouse:
                timeoutBox.Value = holdMouse.TimeoutMilliseconds;
                SelectChoice(mouseButton, holdMouse.Button);
                break;
            case MouseDirectionTrigger direction:
                SelectChoice(directionChoiceBox, direction.Direction);
                distanceBox.Value = direction.MinimumDistancePixels;
                durationBox.Value = direction.MaximumDurationMilliseconds;
                toleranceBox.Value = direction.OffAxisTolerancePixels;
                break;
        }
    }

    public bool TryRead(out RuleTrigger? trigger, out string? error)
    {
        trigger = null;
        if (!firstKey.TryGetIdentity(out KeyIdentity? first, out error)) return false;
        string type = SelectedTriggerType();
        if (type == "key_chord")
        {
            if (!secondKey.TryGetIdentity(out KeyIdentity? second, out error)) return false;
            trigger = new KeyChordTrigger(first!, second!);
        }
        else if (type == "double_tap")
        {
            trigger = new DoubleTapTrigger(first!);
        }
        else if (type == "key_mouse_button")
        {
            trigger = new KeyMouseButtonTrigger(first!, SelectedChoice(mouseButton, "Right"));
        }
        else if (type is "hold" or "hold_mouse_button")
        {
            if (double.IsNaN(timeoutBox.Value) || timeoutBox.Value is < 1 or > 60000)
            {
                error = AppResources.Get("RuleValidation_TimeoutRange");
                return false;
            }

            ulong timeout = (ulong)timeoutBox.Value;
            trigger = type == "hold"
                ? new HoldTrigger(first!, timeout)
                : new HoldMouseButtonTrigger(first!, timeout, SelectedChoice(mouseButton, "Right"));
        }
        else
        {
            if (directionChoiceBox.SelectedItem is not LocalizedChoice<MouseDirection> directionChoice)
            {
                error = AppResources.Get("RuleValidation_DirectionRequired");
                return false;
            }
            if (!TryReadDirection(out uint distance, out ulong duration, out uint tolerance, out error))
            {
                return false;
            }
            trigger = new MouseDirectionTrigger(first!, directionChoice.Value, distance, duration, tolerance);
        }

        error = null;
        return true;
    }

    public bool TryReadDirection(
        out uint distance,
        out ulong duration,
        out uint tolerance,
        out string? error)
    {
        distance = 0;
        duration = 0;
        tolerance = 0;
        double distanceValue = distanceBox.Value;
        double durationValue = durationBox.Value;
        double toleranceValue = toleranceBox.Value;
        if (double.IsNaN(distanceValue) || distanceValue is < 10 or > 2000 || distanceValue != Math.Truncate(distanceValue))
        {
            error = AppResources.Get("RuleValidation_DirectionDistanceRange");
            return false;
        }
        if (double.IsNaN(durationValue) || durationValue is < 100 or > 5000 || durationValue != Math.Truncate(durationValue))
        {
            error = AppResources.Get("RuleValidation_DirectionDurationRange");
            return false;
        }
        if (double.IsNaN(toleranceValue) || toleranceValue is < 0 or > 2000 || toleranceValue != Math.Truncate(toleranceValue))
        {
            error = AppResources.Get("RuleValidation_DirectionToleranceRange");
            return false;
        }
        distance = (uint)distanceValue;
        duration = (ulong)durationValue;
        tolerance = (uint)toleranceValue;
        error = null;
        return true;
    }

    private string SelectedTriggerType() =>
        (typeChoice.SelectedItem as ComboBoxItem)?.Tag as string ?? "key_chord";

    private void SelectTriggerType(string type)
    {
        typeChoice.SelectedItem = typeChoice.Items
            .OfType<ComboBoxItem>()
            .First(item => string.Equals(item.Tag as string, type, StringComparison.Ordinal));
    }
}
