using InputFlow.Settings.Core;

namespace InputFlow_Settings;

internal static class TouchpadStateText
{
    public static string Click(TouchpadStatus? status) => AppResources.Get(status?.Reason switch
    {
        "disabled" => "Touchpad_Disabled",
        "rule_disabled" => "Touchpad_RuleDisabled",
        "ready" => "Touchpad_Ready",
        "paused" => "Touchpad_Paused",
        "presentation_active" => "Touchpad_PresentationActive",
        "numpad_active" => "Touchpad_NumpadActive",
        "recording" => "Touchpad_Recording",
        "observe_only" => "Touchpad_ObserveOnly",
        "native_tap_enabled" => "Touchpad_NativeTap",
        "device_unavailable" => "Touchpad_NoDevice",
        "device_read_only" => "Touchpad_ReadOnlyDevice",
        "registration_failed" or "session_notifications_unavailable" => "Touchpad_WindowsUnavailable",
        "config_pending" => "Touchpad_ConfigPending",
        "recovery_waiting" => "Touchpad_RecoveryWaiting",
        "output_fault" => "Touchpad_OutputFault",
        "session_inactive" => "Touchpad_SessionInactive",
        _ => "Touchpad_StatusUnknown",
    });

    public static string ClickDetails(TouchpadStatus? status)
    {
        string state = Click(status);
        string? reason = (status?.Reason, status?.LastCancel) switch
        {
            ("ready", "contact_untrusted") => "Touchpad_LastContactUntrusted",
            ("ready", "confidence_decode_error") => "Touchpad_LastConfidenceDecodeError",
            _ => null,
        };
        return reason is null ? state : $"{state} {AppResources.Get(reason)}";
    }

    public static string Pointer(PresentationStatus? status) =>
        AppResources.Get((status?.Phase, status?.Reason) switch
        {
            (_, "ink_capacity") => "Presentation_CapacityStatus",
            ("pointing", _) => "Presentation_PointingStatus",
            ("drawing", _) => "Presentation_DrawingStatus",
            ("mouse", _) => "Presentation_MouseStatus",
            (_, "overlay_failed" or "cursor_unavailable") => "Presentation_OverlayStatus",
            (_, "numpad_active") => "Presentation_NumpadActive",
            (_, "paused") => "Presentation_PausedStatus",
            (_, "display_unavailable" or "display_changed") => "Presentation_DisplayStatus",
            (_, "device_unavailable" or "device_removed") => "Presentation_DeviceStatus",
            ("ready", _) => "Presentation_ReadyStatus",
            ("disabled", _) => "Presentation_DisabledStatus",
            _ => "Touchpad_StatusUnknown",
        });

    public static string Panel(NumpadStatus? status, bool virtualPanel) =>
        AppResources.Get(status?.Reason switch
        {
            "no_layout" => "Panel_NoLayouts",
            "ready" when virtualPanel && status.Phase == "active" => "Panel_Active",
            "ready" when virtualPanel => "Panel_Ready",
            "native_tap_enabled" when virtualPanel => "Panel_NativeTap",
            "native_tap_unknown" when virtualPanel => "Panel_NativeTapUnknown",
            "ready" when status.Phase == "active" => "Numpad_Active",
            "ready" => "Numpad_Ready",
            "presentation_active" when virtualPanel => "Panel_PresentationActive",
            "presentation_active" => "Numpad_PresentationActive",
            "native_tap_enabled" => "Numpad_NativeTap",
            "native_tap_unknown" => "Numpad_NativeTapUnknown",
            "focus_unavailable" when virtualPanel => "Panel_FocusUnavailable",
            "focus_unavailable" => "Numpad_FocusUnavailable",
            "focus_watch_unavailable" when virtualPanel => "Panel_FocusWatchUnavailable",
            "focus_watch_unavailable" => "Numpad_FocusWatchUnavailable",
            "overlay_failed" when virtualPanel => "Panel_OverlayFailed",
            "overlay_failed" => "Numpad_OverlayFailed",
            "output_fault" when virtualPanel => "Panel_OutputFault",
            "output_fault" => "Numpad_OutputFault",
            "device_unavailable" or "device_read_only" when virtualPanel => "Panel_DeviceUnavailable",
            "device_unavailable" or "device_read_only" => "Numpad_DeviceUnavailable",
            "paused" when virtualPanel => "Panel_Paused",
            "paused" => "Numpad_Paused",
            "recording" when virtualPanel => "Panel_RecordingMode",
            "recording" => "Numpad_Recording",
            "session_inactive" => "Numpad_SessionInactive",
            "recovery_waiting" => "Numpad_RecoveryWaiting",
            "config_pending" => "Touchpad_ConfigPending",
            "disabled" => "Numpad_Disabled",
            null => "Touchpad_StatusUnknown",
            _ => "Numpad_Unavailable",
        });

    public static string Summary(bool enabled, AgentStatus? status, string detail, bool connected)
    {
        string text = AppResources.Get(enabled ? "Manager_Enabled" : "Manager_Disabled");
        if (enabled) text = text + " · " + (status?.Suspended == true ? AppResources.Get("Touchpad_Paused") : detail);
        return connected ? text : AppResources.Get("Touchpad_LastKnown") + " " + text;
    }
}
