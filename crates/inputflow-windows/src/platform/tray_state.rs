//! Confirmed configuration and runtime health shared by the Shell and Settings.

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub enum Health {
    #[default]
    Ready,
    TouchpadUnavailable,
    TouchpadOutputFault,
    ConfigUnavailable,
    IpcUnavailable,
    HookStopped,
}

impl Health {
    pub fn as_str(self) -> &'static str {
        match self {
            Self::Ready => "ready",
            Self::TouchpadUnavailable => "touchpad_unavailable",
            Self::TouchpadOutputFault => "touchpad_output_fault",
            Self::ConfigUnavailable => "config_unavailable",
            Self::IpcUnavailable => "ipc_unavailable",
            Self::HookStopped => "hook_stopped",
        }
    }
}

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct TrayState {
    pub config_revision: u64,
    pub rules_enabled: bool,
    pub touchpad_enabled: bool,
    pub paused: bool,
    pub health: Health,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Icon {
    Rules,
    Touchpad,
    All,
    Paused,
    Warning,
    Error,
}

impl TrayState {
    pub fn icon(self) -> Icon {
        match self.health {
            Health::HookStopped => Icon::Error,
            Health::Ready if !self.paused => match (self.rules_enabled, self.touchpad_enabled) {
                (true, false) => Icon::Rules,
                (false, true) => Icon::Touchpad,
                (true, true) => Icon::All,
                (false, false) => Icon::Paused,
            },
            Health::Ready => Icon::Paused,
            _ => Icon::Warning,
        }
    }

    pub fn can_configure(self) -> bool {
        !matches!(
            self.health,
            Health::HookStopped | Health::IpcUnavailable | Health::ConfigUnavailable
        )
    }

    pub fn can_open_manager(self) -> bool {
        self.touchpad_enabled && self.can_configure()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn health_and_pause_take_priority_over_all_switch_combinations() {
        for (rules_enabled, touchpad_enabled, active) in [
            (false, false, Icon::Paused),
            (true, false, Icon::Rules),
            (false, true, Icon::Touchpad),
            (true, true, Icon::All),
        ] {
            let mut state = TrayState {
                rules_enabled,
                touchpad_enabled,
                ..TrayState::default()
            };
            assert_eq!(state.icon(), active);
            state.paused = true;
            assert_eq!(state.icon(), Icon::Paused);
            state.health = Health::IpcUnavailable;
            assert_eq!(state.icon(), Icon::Warning);
            assert!(!state.can_configure());
            state.health = Health::HookStopped;
            assert_eq!(state.icon(), Icon::Error);
            assert!(!state.can_open_manager());
        }
    }
}
