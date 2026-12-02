//! Background Raw Input and Touch Click. The hook thread commits queued clicks.
use std::cell::RefCell;
use std::collections::{HashMap, VecDeque};
use std::io;
use std::mem::size_of;
use std::ptr::{null, null_mut};
use std::sync::atomic::{AtomicBool, AtomicU64, Ordering};
use std::sync::{Arc, Mutex, OnceLock, mpsc};
use std::thread::JoinHandle;
use std::time::{Duration, Instant};

use inputflow_config::TouchpadConfig;
use inputflow_engine::MouseButton;
use inputflow_touchpad::contact::{Confidence, Frame, Point, Tracker, Transition};
use inputflow_touchpad::gesture::{Decision, Event, Parameters, Recognizer, Scale};
use inputflow_touchpad::hid::{Decoded, Decoder, Descriptor};
use inputflow_touchpad::raw::{device_info, raw_devices, read_packet};
use windows_sys::Win32::Foundation::{ERROR_SUCCESS, HANDLE, HWND, LPARAM, LRESULT, POINT, WPARAM};
use windows_sys::Win32::System::LibraryLoader::GetModuleHandleW;
use windows_sys::Win32::System::Registry::{HKEY_CURRENT_USER, RRF_RT_REG_DWORD, RegGetValueW};
use windows_sys::Win32::System::RemoteDesktop::{
    NOTIFY_FOR_THIS_SESSION, WTSRegisterSessionNotification, WTSUnRegisterSessionNotification,
};
use windows_sys::Win32::System::Threading::GetCurrentThreadId;
use windows_sys::Win32::UI::Input::KeyboardAndMouse::GetAsyncKeyState;
use windows_sys::Win32::UI::Input::*;
use windows_sys::Win32::UI::WindowsAndMessaging::*;
use windows_sys::core::w;

use super::{numpad, presentation, windows};

const PAGE: u16 = 0x0d;
const USAGE: u16 = 0x05;
const TIMER: usize = 1;
const TICK_MS: u32 = 12;
const MAX_PENDING: usize = 16;
const UNTRUSTED_RELEASE_EDGE_MM: f64 = 5.0;
const OUTWARD_RELEASE_EDGE_MM: f64 = 10.0;
const OUTWARD_TRAVEL_MM: f64 = 1.0;
const IMMEDIATE_EDIT_WINDOW_MS: u64 = 100;
const EDITING_WINDOW_MS: u64 = 750;
const EDIT_SEQUENCE_BITS: u32 = 16;
const EDIT_SEQUENCE_MASK: u64 = (1 << EDIT_SEQUENCE_BITS) - 1;
const CONFIG_CHANGED: u32 = WM_APP + 31;
pub(super) const CLICK_READY: u32 = WM_APP + 32;

static SETTINGS: Mutex<Option<TouchpadConfig>> = Mutex::new(None);
static GENERATION: AtomicU64 = AtomicU64::new(1);
static EDIT_ACTIVITY: AtomicU64 = AtomicU64::new(0);
static EDIT_CLOCK: OnceLock<Instant> = OnceLock::new();
static READY: AtomicBool = AtomicBool::new(false);
static CONFIG_PENDING: AtomicBool = AtomicBool::new(false);
static FAULT: AtomicBool = AtomicBool::new(false);
static RECOVERY_WAITING: AtomicBool = AtomicBool::new(false);
static WINDOW_THREAD: AtomicU64 = AtomicU64::new(0);
static CLICKS: Mutex<VecDeque<Click>> = Mutex::new(VecDeque::new());
static STATUS: Mutex<TouchpadStatus> = Mutex::new(TouchpadStatus::new());

thread_local! {
    static WORKER: RefCell<Option<Worker>> = const { RefCell::new(None) };
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct TouchpadStatus {
    pub experimental_enabled: bool,
    pub click_enabled: bool,
    pub device_available: bool,
    pub output_allowed: bool,
    pub reason: &'static str,
    pub reports: u64,
    pub sink_reports: u64,
    pub complete_contacts: u64,
    pub short_intents: u64,
    pub long_intents: u64,
    pub requested_inputs: u64,
    pub inserted_inputs: u64,
    pub last_cancel: Option<&'static str>,
    pub normalized_distance: bool,
}

impl TouchpadStatus {
    const fn new() -> Self {
        Self {
            experimental_enabled: false,
            click_enabled: false,
            device_available: false,
            output_allowed: false,
            reason: "disabled",
            reports: 0,
            sink_reports: 0,
            complete_contacts: 0,
            short_intents: 0,
            long_intents: 0,
            requested_inputs: 0,
            inserted_inputs: 0,
            last_cancel: None,
            normalized_distance: false,
        }
    }
}

impl Default for TouchpadStatus {
    fn default() -> Self {
        Self::new()
    }
}

fn update_status(update: impl FnOnce(&mut TouchpadStatus)) {
    if let Ok(mut status) = STATUS.lock() {
        update(&mut status);
    }
}

pub fn status() -> TouchpadStatus {
    let mut status = STATUS
        .lock()
        .map_or(TouchpadStatus::new(), |status| *status);
    status.output_allowed &= READY.load(Ordering::Acquire)
        && !CONFIG_PENDING.load(Ordering::Acquire)
        && !windows::is_bypassed()
        && !windows::is_capture_active();
    if FAULT.load(Ordering::Acquire) {
        status.reason = "output_fault";
    } else if CONFIG_PENDING.load(Ordering::Acquire) {
        status.reason = "config_pending";
    } else if status.experimental_enabled && status.click_enabled {
        if windows::is_capture_active() {
            status.reason = "recording";
        } else if windows::is_bypassed() {
            status.reason = "paused";
        }
    }
    status
}

pub(super) fn wake_worker() {
    let thread = WINDOW_THREAD.load(Ordering::Acquire) as u32;
    if thread != 0 {
        // SAFETY: The id is published after the thread has created its window and queue.
        unsafe { PostThreadMessageW(thread, CONFIG_CHANGED, 0, 0) };
    }
}

/// Also called from the input hook. No locks or device operations on this path.
pub(super) fn invalidate() {
    GENERATION.fetch_add(1, Ordering::AcqRel);
}

pub(super) fn generation() -> u64 {
    GENERATION.load(Ordering::Acquire)
}

fn is_edit_key_down(vk: u16, up: bool, injected: bool) -> bool {
    !up && !injected
        && matches!(
            vk,
            0x08 | 0x0d | 0x20 | 0x2e // Backspace, Enter, Space, Delete
                | 0x30..=0x39 | 0x41..=0x5a | 0x60..=0x6f // Digits, letters, keypad
                | 0xba..=0xc0 | 0xdb..=0xdf | 0xe2 // OEM punctuation
        )
}

/// Called after the Hook excludes our own output. Repeat refreshes activity.
pub(super) fn note_keyboard_input(vk: u16, up: bool, injected: bool, now: Instant) {
    if is_edit_key_down(vk, up, injected)
        && let Some(milliseconds) = edit_clock_ms(now)
    {
        // The Hook thread is the sole writer. Publish the time and revision together.
        let previous = EDIT_ACTIVITY.load(Ordering::Relaxed);
        EDIT_ACTIVITY.store(
            next_edit_activity(previous, milliseconds),
            Ordering::Release,
        );
    }
}

fn edit_clock_ms(now: Instant) -> Option<u64> {
    EDIT_CLOCK
        .get()
        .map(|origin| now.saturating_duration_since(*origin).as_millis() as u64)
}

fn next_edit_activity(previous: u64, milliseconds: u64) -> u64 {
    let sequence = previous.wrapping_add(1) & EDIT_SEQUENCE_MASK;
    (milliseconds << EDIT_SEQUENCE_BITS) | sequence
}

fn edit_age_at_contact_down(edit_activity: u64, now_ms: u64) -> Option<u64> {
    (edit_activity != 0).then(|| now_ms.saturating_sub(edit_activity >> EDIT_SEQUENCE_BITS))
}

pub(super) fn acknowledge_recovery() {
    if RECOVERY_WAITING.swap(false, Ordering::AcqRel) {
        invalidate();
        wake_worker();
    }
}

pub fn set_config_pending(pending: bool) {
    if CONFIG_PENDING.swap(pending, Ordering::AcqRel) != pending {
        if pending {
            presentation::request_stop();
            numpad::request_stop();
        }
        invalidate();
        wake_worker();
    }
}

pub fn configure(config: TouchpadConfig) {
    READY.store(false, Ordering::Release);
    if let Ok(mut settings) = SETTINGS.lock() {
        *settings = Some(config);
        invalidate();
    }
    update_status(|status| {
        status.experimental_enabled = config.experimental_enabled;
        status.click_enabled = config.click_enabled;
        status.output_allowed = false;
    });
    wake_worker();
}

pub struct TouchpadThread {
    id: u32,
    handle: Option<JoinHandle<()>>,
}

impl TouchpadThread {
    pub fn start(
        config: TouchpadConfig,
        observe: bool,
        observe_numpad: bool,
        recovery_waiting: bool,
    ) -> Result<Self, String> {
        EDIT_CLOCK.get_or_init(Instant::now);
        READY.store(false, Ordering::Release);
        FAULT.store(false, Ordering::Release);
        RECOVERY_WAITING.store(recovery_waiting, Ordering::Release);
        if let Ok(mut clicks) = CLICKS.lock() {
            clicks.clear();
        }
        CONFIG_PENDING.store(false, Ordering::Release);
        update_status(|status| *status = TouchpadStatus::new());
        configure(config);
        let (tx, rx) = mpsc::sync_channel(1);
        let handle = std::thread::spawn(move || run_window(observe, observe_numpad, tx));
        match rx.recv() {
            Ok(Ok(id)) => Ok(Self {
                id,
                handle: Some(handle),
            }),
            ready => {
                let _ = handle.join();
                update_status(|status| status.reason = "registration_failed");
                Err(match ready {
                    Ok(Err(error)) => error,
                    _ => "touchpad message thread exited during startup".to_string(),
                })
            }
        }
    }
}

impl Drop for TouchpadThread {
    fn drop(&mut self) {
        READY.store(false, Ordering::Release);
        invalidate();
        // SAFETY: This thread id was reported after its queue was created.
        if unsafe { PostThreadMessageW(self.id, WM_QUIT, 0, 0) } != 0
            && let Some(handle) = self.handle.take()
        {
            let _ = handle.join();
        }
    }
}

#[derive(Clone, Copy, PartialEq, Eq)]
struct Target {
    foreground: usize,
    hit: usize,
}

impl Target {
    fn current() -> Option<Self> {
        let mut cursor = POINT::default();
        // SAFETY: The system APIs return handles or write to the initialized point.
        unsafe {
            let foreground = GetForegroundWindow();
            if foreground.is_null() || GetCursorPos(&mut cursor) == 0 {
                return None;
            }
            let hit = WindowFromPoint(cursor);
            (!hit.is_null()).then_some(Self {
                foreground: foreground as usize,
                hit: hit as usize,
            })
        }
    }
}

struct Click {
    generation: u64,
    edit_revision: u64,
    valid: Arc<AtomicBool>,
    target: Target,
    button: MouseButton,
}

impl Click {
    fn target_is_eligible(&self) -> bool {
        READY.load(Ordering::Acquire)
            && !super::presentation::is_pointing()
            && !numpad::is_active()
            && !FAULT.load(Ordering::Acquire)
            && !RECOVERY_WAITING.load(Ordering::Acquire)
            && !CONFIG_PENDING.load(Ordering::Acquire)
            && !windows::is_bypassed()
            && !windows::is_capture_active()
            && self.generation == GENERATION.load(Ordering::Acquire)
            && self.valid.load(Ordering::Acquire)
            && Target::current() == Some(self.target)
            && !physical_mouse_pressed()
    }

    fn send_rejection(
        &self,
        edit_revision: &AtomicU64,
        target_is_eligible: impl FnOnce() -> bool,
    ) -> Option<&'static str> {
        if !target_is_eligible() {
            return Some("output_guard");
        }
        (self.edit_revision != edit_revision.load(Ordering::Acquire))
            .then_some("keyboard_activity_before_send")
    }
}

pub(super) fn process_clicks() {
    let click = CLICKS.lock().ok().and_then(|mut queue| queue.pop_front());
    let Some(click) = click else { return };
    if !native_taps_disabled() {
        update_status(|status| status.last_cancel = Some("output_guard"));
        return;
    }
    let allowed = || {
        let reason = click.send_rejection(&EDIT_ACTIVITY, || click.target_is_eligible());
        if reason.is_some() {
            update_status(|status| status.last_cancel = reason);
        }
        reason.is_none()
    };
    if allowed()
        && let Some(report) = windows::send_touchpad_click(click.button, allowed)
    {
        update_status(|status| {
            status.requested_inputs += 2;
            status.inserted_inputs += u64::from(report.inserted);
        });
        if report.inserted != 2 {
            FAULT.store(true, Ordering::Release);
            READY.store(false, Ordering::Release);
            invalidate();
            wake_worker();
            windows::send_log(format!(
                "touchpad_output_fault requested=2 inserted={} release_repair={:?}",
                report.inserted, report.repair
            ));
        }
    }
}

fn queue_click(click: Click) {
    if let Ok(mut queue) = CLICKS.lock() {
        if queue.len() >= MAX_PENDING {
            update_status(|status| status.last_cancel = Some("output_queue_full"));
            return;
        }
        queue.push_back(click);
        if !windows::wake_touchpad_output(CLICK_READY) {
            queue.pop_back();
            update_status(|status| status.last_cancel = Some("hook_unavailable"));
        }
    }
}

pub(super) fn physical_mouse_pressed() -> bool {
    // SAFETY: The arguments are Win32 virtual keys for mouse buttons.
    [1, 2, 4, 5, 6]
        .into_iter()
        .any(|key| unsafe { GetAsyncKeyState(key) < 0 })
}

pub(super) fn native_taps_disabled() -> bool {
    native_taps_enabled() == Some(false)
}

fn native_taps_enabled() -> Option<bool> {
    let mut value = 1u32;
    let mut bytes = size_of::<u32>() as u32;
    // SAFETY: The subkey and value names are NUL-terminated; value is writable DWORD storage.
    let result = unsafe {
        RegGetValueW(
            HKEY_CURRENT_USER,
            w!("Software\\Microsoft\\Windows\\CurrentVersion\\PrecisionTouchPad"),
            w!("TapsEnabled"),
            RRF_RT_REG_DWORD,
            null_mut(),
            (&mut value as *mut u32).cast(),
            &mut bytes,
        )
    };
    (result == ERROR_SUCCESS).then_some(value != 0)
}

struct Gesture {
    generation: u64,
    edit_revision: u64,
    edit_age_at_down: Option<u64>,
    valid: Arc<AtomicBool>,
    target: Option<Target>,
}

fn short_release_rejection(
    confidence: Confidence,
    edit_age_at_down: Option<u64>,
    start: Point,
    end: Point,
    bounds: [(i32, i32); 2],
    physical_size: Option<(f64, f64)>,
) -> Option<&'static str> {
    if edit_age_at_down.is_some_and(|age| age <= IMMEDIATE_EDIT_WINDOW_MS) {
        return Some("keyboard_recent_activity");
    }
    let editing_at_down = edit_age_at_down.is_some_and(|age| age <= EDITING_WINDOW_MS);
    if confidence == Confidence::Untrusted && editing_at_down {
        return Some("untrusted_release_after_editing");
    }
    let (width, height) = physical_size?;
    match (confidence, editing_at_down) {
        (Confidence::Untrusted, false) => distances_to_edges(start, bounds, width, height)?
            .into_iter()
            .any(|distance| distance <= UNTRUSTED_RELEASE_EDGE_MM)
            .then_some("untrusted_edge_release"),
        (Confidence::Trusted, true) => {
            let start_distances = distances_to_edges(start, bounds, width, height)?;
            let end_distances = distances_to_edges(end, bounds, width, height)?;
            start_distances
                .into_iter()
                .zip(end_distances)
                .any(|(before, after)| {
                    before <= OUTWARD_RELEASE_EDGE_MM && before - after >= OUTWARD_TRAVEL_MM
                })
                .then_some("outward_edge_release_after_editing")
        }
        _ => None,
    }
}

fn distances_to_edges(
    point: Point,
    [(left, right), (top, bottom)]: [(i32, i32); 2],
    width: f64,
    height: f64,
) -> Option<[f64; 4]> {
    if left >= right
        || top >= bottom
        || !(left..=right).contains(&point.x)
        || !(top..=bottom).contains(&point.y)
        || !width.is_finite()
        || !height.is_finite()
        || width <= 0.0
        || height <= 0.0
    {
        return None;
    }
    let dx = |units| width * units / (f64::from(right) - f64::from(left));
    let dy = |units| height * units / (f64::from(bottom) - f64::from(top));
    Some([
        dx(f64::from(point.x) - f64::from(left)),
        dx(f64::from(right) - f64::from(point.x)),
        dy(f64::from(point.y) - f64::from(top)),
        dy(f64::from(bottom) - f64::from(point.y)),
    ])
}

struct Device {
    decoder: Decoder,
    scale: Scale,
    tracker: Tracker,
    recognizer: Recognizer,
    gesture: Option<Gesture>,
    occupied: bool,
}

impl Device {
    fn new(decoder: Decoder, scale: Scale) -> Self {
        let mut tracker = Tracker::default();
        tracker.interrupt("awaiting_clear");
        Self {
            decoder,
            scale,
            tracker,
            recognizer: Recognizer::default(),
            gesture: None,
            occupied: false,
        }
    }

    fn cancel(&mut self, reason: &'static str, now: Instant, observe: bool) {
        self.tracker.interrupt(reason);
        self.cancel_gesture(reason, now, observe);
    }

    fn cancel_gesture(&mut self, reason: &'static str, now: Instant, observe: bool) {
        if let Some(gesture) = self.gesture.take() {
            gesture.valid.store(false, Ordering::Release);
        }
        if let Some((Some(event), _)) = self.recognizer.finish(None, now, reason) {
            self.record(event, false, observe);
        }
    }

    fn guard(&mut self, generation: u64, now: Instant, observe: bool) {
        if let Some(gesture) = &self.gesture {
            let reason = if gesture.generation != generation {
                Some("state_changed")
            } else if gesture.edit_revision != EDIT_ACTIVITY.load(Ordering::Acquire) {
                Some("keyboard_activity_during_contact")
            } else if gesture.target != Target::current() {
                Some("target_changed")
            } else {
                None
            };
            if let Some(reason) = reason {
                self.cancel(reason, now, observe);
            }
        }
    }

    fn frame(&mut self, frame: Decoded, context: &FrameContext) {
        let edit_revision = EDIT_ACTIVITY.load(Ordering::Acquire);
        let FrameContext {
            now,
            generation,
            parameters,
            blocked,
            output,
            observe,
        } = *context;
        self.guard(generation, now, observe);
        if blocked || matches!(frame.frame, Frame::Multiple) || frame.physical_button == Some(true)
        {
            let reason = if blocked || matches!(frame.frame, Frame::Multiple) {
                "multiple_contacts"
            } else {
                "physical_button"
            };
            self.cancel(reason, now, observe);
            return;
        }
        if self.decoder.has_physical_button() && frame.physical_button.is_none() {
            self.cancel("unknown_button_state", now, observe);
            return;
        }
        let transition = match self.tracker.observe_touch_click(frame.frame, now) {
            Ok(transition) => transition,
            Err(reason) => {
                self.cancel_gesture(reason, now, observe);
                update_status(|status| status.last_cancel = Some(reason));
                return;
            }
        };
        if let Some(Transition::Down { id, start }) = transition {
            self.recognizer
                .begin(id, start, now, self.scale, parameters);
            self.gesture = Some(Gesture {
                generation,
                edit_revision,
                edit_age_at_down: edit_clock_ms(now)
                    .and_then(|now_ms| edit_age_at_contact_down(edit_revision, now_ms)),
                valid: Arc::new(AtomicBool::new(true)),
                target: Target::current(),
            });
            return;
        }
        if let Some(Transition::Incomplete { reason, .. }) = transition {
            self.cancel(reason, now, observe);
            return;
        }
        if let Frame::Single(contact) = frame.frame
            && let Some(event) = self.recognizer.position(contact.point, now)
        {
            if let Some(gesture) = self.gesture.as_ref() {
                gesture.valid.store(false, Ordering::Release);
            }
            self.record(event, false, observe);
        }
        if let Some(Transition::Up { start, end, .. }) = transition
            && let Frame::Single(contact) = frame.frame
        {
            update_status(|status| status.complete_contacts += 1);
            if let Some((Some(event), _)) = self.recognizer.finish(Some(end), now, "missing_up") {
                let rejection = if event.decision == Decision::Short {
                    short_release_rejection(
                        contact.confidence,
                        self.gesture
                            .as_ref()
                            .and_then(|gesture| gesture.edit_age_at_down),
                        start,
                        end,
                        self.decoder.logical_bounds(),
                        self.scale.millimeters,
                    )
                } else {
                    None
                };
                self.record(
                    event,
                    output && rejection.is_none() && frame.physical_button == Some(false),
                    observe,
                );
                if rejection.is_some() {
                    update_status(|status| status.last_cancel = rejection);
                }
            }
            self.gesture = None;
        }
    }

    fn tick(&mut self, generation: u64, output: bool, observe: bool, now: Instant) {
        self.guard(generation, now, observe);
        if let Some((token, _)) = self.recognizer.deadline()
            && let Some(event) = self.recognizer.timer(token, now)
        {
            self.record(event, output, observe);
        }
    }

    fn record(&self, event: Event, output: bool, observe: bool) {
        update_status(|status| match event.decision {
            Decision::Short => status.short_intents += 1,
            Decision::Long => status.long_intents += 1,
            Decision::Suppress(reason) | Decision::AfterLong(reason) => {
                status.last_cancel = Some(reason)
            }
        });
        if observe {
            windows::send_log(format!(
                "touchpad_observe elapsed_ms={} decision={} reason={}",
                event.elapsed.as_millis(),
                event.decision.label(),
                event.decision.reason()
            ));
        }
        let button = match event.decision {
            Decision::Short => MouseButton::Left,
            Decision::Long => MouseButton::Right,
            _ => return,
        };
        if output
            && self.decoder.has_physical_button()
            && self.scale.millimeters.is_some()
            && let Some(gesture) = &self.gesture
            && let Some(target) = gesture.target
        {
            queue_click(Click {
                generation: gesture.generation,
                edit_revision: gesture.edit_revision,
                valid: Arc::clone(&gesture.valid),
                target,
                button,
            });
        }
    }
}

struct FrameContext {
    now: Instant,
    generation: u64,
    parameters: Parameters,
    blocked: bool,
    output: bool,
    observe: bool,
}

struct Worker {
    window: HWND,
    devices: HashMap<usize, Device>,
    buffer: Vec<usize>,
    registered: bool,
    ticking: bool,
    observe: bool,
    observe_numpad: bool,
    session_notifications: bool,
    sleeping: bool,
    locked: bool,
    generation: u64,
    output: bool,
    native_taps: Option<bool>,
    checked_taps: Instant,
    parameters: Parameters,
    track_clicks: bool,
    presentation: super::presentation::Presenter,
    numpad: numpad::Controller,
}

impl Worker {
    fn refresh(&mut self, now: Instant) {
        let (config, configured_generation) = SETTINGS.lock().map_or_else(
            |_| (TouchpadConfig::default(), 0),
            |settings| {
                (
                    settings.unwrap_or_default(),
                    GENERATION.load(Ordering::Acquire),
                )
            },
        );
        let paused = windows::is_bypassed() || windows::is_capture_active();
        self.track_clicks = self.observe || (config.experimental_enabled && config.click_enabled);
        let track_numpad = self.observe_numpad || numpad::is_configured();
        let active = self.track_clicks || presentation::is_configured() || track_numpad;
        let should_tick =
            (active || self.presentation.needs_timer()) && !self.sleeping && !self.locked;
        if should_tick && !self.ticking {
            // SAFETY: This worker owns the live window and its timer.
            self.ticking = unsafe { SetTimer(self.window, TIMER, TICK_MS, None) } != 0;
        } else if !should_tick && self.ticking {
            // SAFETY: This is the timer installed on the same window and thread.
            unsafe { KillTimer(self.window, TIMER) };
            self.ticking = false;
        }
        let subscribe = active && should_tick && self.ticking;
        let mut registration_failed = should_tick && !self.ticking;
        if subscribe != self.registered {
            match register(self.window, subscribe) {
                Ok(()) => {
                    self.registered = subscribe;
                    if subscribe {
                        self.enumerate();
                    } else {
                        self.devices.clear();
                    }
                    windows::send_log(format!(
                        "touchpad_subscription active={subscribe} devices={} mode=input_sink",
                        self.devices.len()
                    ));
                    invalidate();
                }
                Err(_) => registration_failed = true,
            }
        }

        let occupied = self.devices.values().any(|device| device.occupied);
        let session_inactive =
            self.sleeping || self.locked || windows::session_input_sync_pending();
        let blocked = paused
            || session_inactive
            || CONFIG_PENDING.load(Ordering::Acquire)
            || !self.session_notifications
            || RECOVERY_WAITING.load(Ordering::Acquire);
        self.presentation.refresh(
            !self.devices.is_empty(),
            occupied,
            blocked || self.observe || self.observe_numpad || numpad::is_active(),
            now,
        );
        if self.presentation.needs_timer() && !self.ticking && !self.sleeping && !self.locked {
            // SAFETY: Identification overlays use the same window-owned timer.
            self.ticking = unsafe { SetTimer(self.window, TIMER, TICK_MS, None) } != 0;
        }
        if (self.track_clicks || track_numpad)
            && now.duration_since(self.checked_taps) >= Duration::from_millis(250)
        {
            let native_taps = native_taps_enabled();
            if native_taps != self.native_taps {
                self.native_taps = native_taps;
                invalidate();
            }
            self.checked_taps = now;
        }
        let numpad_reason = if registration_failed {
            Some("registration_failed")
        } else if session_inactive {
            Some("session_inactive")
        } else if CONFIG_PENDING.load(Ordering::Acquire) {
            Some("config_pending")
        } else if windows::is_capture_active() {
            Some("recording")
        } else if paused {
            Some("paused")
        } else if RECOVERY_WAITING.load(Ordering::Acquire) {
            Some("recovery_waiting")
        } else if !self.session_notifications {
            Some("session_notifications_unavailable")
        } else if presentation::is_active() {
            Some("presentation_active")
        } else if self.devices.is_empty() {
            Some("device_unavailable")
        } else if self.observe_numpad {
            None
        } else if self.observe {
            Some("observe_only")
        } else if !self
            .devices
            .values()
            .any(|device| device.decoder.has_physical_button())
        {
            Some("device_read_only")
        } else if self.native_taps.is_none() {
            Some("native_tap_unknown")
        } else if self.native_taps == Some(true) {
            Some("native_tap_enabled")
        } else {
            None
        };
        let size = self
            .devices
            .iter()
            .filter_map(|(&handle, device)| {
                let (width, height) = device.scale.millimeters?;
                let microns = [
                    (width * 1000.0).round() as u32,
                    (height * 1000.0).round() as u32,
                ];
                (microns[0] > 0 && microns[1] > 0).then_some((handle, microns))
            })
            .min_by_key(|(handle, _)| *handle)
            .map(|(_, size)| size);
        self.numpad.refresh(numpad_reason, occupied, size, now);
        let capable = self.devices.values().any(|device| {
            device.decoder.has_physical_button() && device.scale.millimeters.is_some()
        });
        let reason = if registration_failed {
            "registration_failed"
        } else if self.observe || self.observe_numpad {
            "observe_only"
        } else if !config.experimental_enabled {
            "disabled"
        } else if !config.click_enabled {
            "rule_disabled"
        } else if FAULT.load(Ordering::Acquire) {
            "output_fault"
        } else if RECOVERY_WAITING.load(Ordering::Acquire) {
            "recovery_waiting"
        } else if CONFIG_PENDING.load(Ordering::Acquire) {
            "config_pending"
        } else if session_inactive {
            "session_inactive"
        } else if paused {
            "paused"
        } else if super::presentation::is_pointing() {
            "presentation_active"
        } else if numpad::is_active() {
            "numpad_active"
        } else if self.devices.is_empty() {
            "device_unavailable"
        } else if !capable {
            "device_read_only"
        } else if !self.session_notifications {
            "session_notifications_unavailable"
        } else if self.native_taps != Some(false) {
            "native_tap_enabled"
        } else {
            "ready"
        };
        self.output =
            reason == "ready" && configured_generation == GENERATION.load(Ordering::Acquire);
        READY.store(self.output, Ordering::Release);
        self.parameters = Parameters {
            short: Duration::from_millis(config.short_ms),
            hold: Duration::from_millis(config.hold_ms),
            movement_mm: config.movement_mm,
            ..Parameters::default()
        };
        let generation = GENERATION.load(Ordering::Acquire);
        if self.generation != generation || paused {
            for device in self.devices.values_mut() {
                device.cancel(
                    if paused { "paused" } else { "state_changed" },
                    now,
                    self.observe,
                );
            }
            self.generation = generation;
        }
        update_status(|status| {
            status.device_available = !self.devices.is_empty();
            status.output_allowed = self.output;
            status.reason = reason;
            status.normalized_distance = self
                .devices
                .values()
                .any(|device| device.scale.millimeters.is_none());
        });
    }

    fn enumerate(&mut self) {
        self.devices.clear();
        if let Ok(devices) = raw_devices() {
            for device in devices
                .into_iter()
                .filter(|device| device.dwType == RIM_TYPEHID)
            {
                self.add_device(device.hDevice);
            }
        }
    }

    fn add_device(&mut self, handle: HANDLE) {
        let Ok(info) = device_info(handle) else {
            return;
        };
        if info.dwType != RIM_TYPEHID {
            return;
        }
        // SAFETY: The checked device type selects the HID arm of RID_DEVICE_INFO.
        let hid = unsafe { info.Anonymous.hid };
        if (hid.usUsagePage, hid.usUsage) != (PAGE, USAGE) {
            return;
        }
        let decoder =
            Descriptor::read(handle).and_then(|descriptor| Decoder::new(descriptor, 0, |_| {}));
        match decoder {
            Ok(decoder) => {
                if let Some(scale) = decoder.scale() {
                    self.devices
                        .insert(handle as usize, Device::new(decoder, scale));
                }
            }
            Err(error) => windows::send_log(format!("touchpad_descriptor_unavailable: {error}")),
        }
    }

    fn input(&mut self, input: HRAWINPUT, sink: bool, now: Instant) {
        if !self.registered || windows::is_bypassed() || windows::is_capture_active() {
            return;
        }
        self.refresh(now);
        if !self.registered || self.locked || self.sleeping {
            return;
        }
        let packet = match read_packet(input, &mut self.buffer) {
            Ok(Some(packet)) => packet,
            _ => {
                invalidate();
                self.presentation.cancel_contact(true);
                self.numpad.interrupt("invalid_raw_input", true);
                update_status(|status| status.last_cancel = Some("invalid_raw_input"));
                return;
            }
        };
        let handle = packet.header.hDevice as usize;
        let Some(batch) = packet.hid else {
            if self.devices.contains_key(&handle) {
                invalidate();
                self.numpad.interrupt("invalid_raw_batch", true);
            }
            return;
        };
        let Some(_) = self.devices.get(&handle) else {
            if handle == 0 {
                invalidate();
                self.numpad.interrupt("unknown_device", true);
            }
            return;
        };
        for report in batch.bytes.chunks_exact(batch.report_size) {
            let decoded = self
                .devices
                .get_mut(&handle)
                .expect("known device")
                .decoder
                .decode(report);
            update_status(|status| {
                status.reports += 1;
                status.sink_reports += u64::from(sink);
            });
            let frame = match decoded {
                Ok(Some(frame)) => frame,
                Ok(None) => continue,
                Err(_) => {
                    invalidate();
                    self.presentation.cancel_contact(true);
                    self.numpad.interrupt("descriptor_decode_failed", true);
                    self.devices.get_mut(&handle).expect("known device").cancel(
                        "descriptor_decode_failed",
                        now,
                        self.observe,
                    );
                    continue;
                }
            };
            self.devices
                .get_mut(&handle)
                .expect("known device")
                .occupied = match frame.frame {
                Frame::Empty => false,
                Frame::Single(contact) => contact.tip,
                Frame::Multiple => true,
            };
            let competing = self
                .devices
                .iter()
                .any(|(&key, device)| key != handle && device.occupied);
            let occupied = competing || self.devices[&handle].occupied;
            if competing {
                invalidate();
                for device in self.devices.values_mut() {
                    device.cancel("multiple_devices", now, self.observe);
                }
            }
            let device = self.devices.get_mut(&handle).expect("known device");
            let logical_bounds = device.decoder.logical_bounds();
            self.presentation.frame(
                handle,
                frame.frame,
                logical_bounds,
                competing || frame.physical_button == Some(true),
                now,
            );
            if self.observe_numpad || numpad::is_active() {
                self.numpad.frame(numpad::Report {
                    device: handle,
                    frame: frame.frame,
                    physical_button: frame.physical_button,
                    bounds: logical_bounds,
                    occupied,
                    competing,
                    now,
                });
            }
            if !self.track_clicks || presentation::is_pointing() || numpad::is_active() {
                continue;
            }
            device.frame(
                frame,
                &FrameContext {
                    now,
                    generation: self.generation,
                    parameters: self.parameters,
                    blocked: competing,
                    output: self.output,
                    observe: self.observe,
                },
            );
        }
    }

    fn tick(&mut self, now: Instant) {
        self.refresh(now);
        self.presentation.render(now);
        self.numpad
            .tick(self.devices.values().any(|device| device.occupied), now);
        if self.track_clicks && !windows::is_bypassed() && !windows::is_capture_active() {
            for device in self.devices.values_mut() {
                device.tick(self.generation, self.output, self.observe, now);
            }
        }
    }
}

fn register(window: HWND, enable: bool) -> io::Result<()> {
    let device = RAWINPUTDEVICE {
        usUsagePage: PAGE,
        usUsage: USAGE,
        dwFlags: if enable {
            RIDEV_INPUTSINK | RIDEV_DEVNOTIFY
        } else {
            RIDEV_REMOVE
        },
        hwndTarget: if enable { window } else { null_mut() },
    };
    // SAFETY: `device` is initialized and has the correct size; removal uses a null target.
    if unsafe { RegisterRawInputDevices(&device, 1, size_of::<RAWINPUTDEVICE>() as u32) } == 0 {
        Err(io::Error::last_os_error())
    } else {
        Ok(())
    }
}

unsafe extern "system" fn window_proc(window: HWND, msg: u32, wp: WPARAM, lp: LPARAM) -> LRESULT {
    let handled = WORKER.with(|local| {
        let Ok(mut local) = local.try_borrow_mut() else {
            return None;
        };
        let worker = local.as_mut()?;
        let now = Instant::now();
        match msg {
            WM_INPUT => {
                worker.input(lp as HRAWINPUT, (wp & 0xff) as u32 == RIM_INPUTSINK, now);
                return None;
            }
            WM_TIMER if wp == TIMER => worker.tick(now),
            WM_INPUT_DEVICE_CHANGE if wp == GIDC_ARRIVAL as usize && worker.registered => {
                worker.add_device(lp as HANDLE);
                invalidate();
                worker.refresh(now);
            }
            WM_INPUT_DEVICE_CHANGE if wp == GIDC_REMOVAL as usize => {
                worker.presentation.device_removed(lp as usize);
                if worker.devices.remove(&(lp as usize)).is_some() {
                    worker.numpad.reset_topology();
                }
                invalidate();
                worker.refresh(now);
            }
            WM_DISPLAYCHANGE => {
                worker.presentation.topology_changed();
                worker.numpad.reset_topology();
                worker.refresh(now);
            }
            WM_WTSSESSION_CHANGE
                if wp == WTS_SESSION_LOCK as usize || wp == WTS_SESSION_UNLOCK as usize =>
            {
                worker.locked = wp == WTS_SESSION_LOCK as usize;
                if !worker.locked {
                    windows::request_session_input_sync();
                }
                invalidate();
                worker.refresh(now);
            }
            WM_POWERBROADCAST
                if wp == PBT_APMSUSPEND as usize || wp == PBT_APMRESUMEAUTOMATIC as usize =>
            {
                worker.sleeping = wp == PBT_APMSUSPEND as usize;
                invalidate();
                worker.refresh(now);
                return Some(1);
            }
            _ => return None,
        }
        Some(0)
    });
    // SAFETY: Unhandled messages and WM_INPUT cleanup go to the window's default procedure.
    handled.unwrap_or_else(|| unsafe { DefWindowProcW(window, msg, wp, lp) })
}

fn run_window(observe: bool, observe_numpad: bool, ready: mpsc::SyncSender<Result<u32, String>>) {
    use windows_sys::Win32::UI::HiDpi::{
        DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2, SetThreadDpiAwarenessContext,
    };
    // SAFETY: Apply the DPI context only to this thread before creating its windows.
    unsafe {
        SetThreadDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    }
    let class = w!("InputFlowTouchpadInput");
    // SAFETY: These handles, the NUL-terminated class name and WNDCLASSW belong to this process.
    let module = unsafe { GetModuleHandleW(null()) };
    let definition = WNDCLASSW {
        hInstance: module,
        lpszClassName: class,
        lpfnWndProc: Some(window_proc),
        ..Default::default()
    };
    if unsafe { RegisterClassW(&definition) } == 0 {
        let _ = ready.send(Err(format!(
            "touchpad window class: {}",
            io::Error::last_os_error()
        )));
        return;
    }
    // Use a hidden top-level window so the thread also receives power notifications.
    let window = unsafe {
        CreateWindowExW(
            0,
            class,
            class,
            WS_POPUP,
            0,
            0,
            0,
            0,
            null_mut(),
            null_mut(),
            module,
            null(),
        )
    };
    if window.is_null() {
        let _ = ready.send(Err(format!(
            "touchpad window: {}",
            io::Error::last_os_error()
        )));
        unsafe { UnregisterClassW(class, module) };
        return;
    }
    let session_notifications =
        unsafe { WTSRegisterSessionNotification(window, NOTIFY_FOR_THIS_SESSION) } != 0;
    let now = Instant::now();
    WORKER.set(Some(Worker {
        window,
        devices: HashMap::new(),
        buffer: Vec::new(),
        registered: false,
        ticking: false,
        observe,
        observe_numpad,
        session_notifications,
        locked: false,
        sleeping: false,
        generation: 0,
        output: false,
        native_taps: native_taps_enabled(),
        checked_taps: now,
        parameters: Parameters::default(),
        track_clicks: false,
        presentation: super::presentation::Presenter::new(),
        numpad: numpad::Controller::new(observe_numpad),
    }));
    let id = unsafe { GetCurrentThreadId() };
    WINDOW_THREAD.store(u64::from(id), Ordering::Release);
    WORKER.with(|state| {
        state
            .borrow_mut()
            .as_mut()
            .expect("initialized worker")
            .refresh(now)
    });
    if ready.send(Ok(id)).is_ok() {
        let mut message = MSG::default();
        while unsafe { GetMessageW(&mut message, null_mut(), 0, 0) } > 0 {
            if message.message == CONFIG_CHANGED && message.hwnd.is_null() {
                WORKER.with(|state| {
                    state
                        .borrow_mut()
                        .as_mut()
                        .expect("initialized worker")
                        .refresh(Instant::now());
                });
            } else {
                unsafe { DispatchMessageW(&message) };
            }
        }
    }
    READY.store(false, Ordering::Release);
    WINDOW_THREAD.store(0, Ordering::Release);
    invalidate();
    WORKER.with(|state| {
        if let Some(worker) = state.borrow_mut().take()
            && worker.registered
        {
            let _ = register(window, false);
        }
    });
    // SAFETY: All resources are owned and cleaned up on the same window thread.
    unsafe {
        KillTimer(window, TIMER);
        if session_notifications {
            WTSUnRegisterSessionNotification(window);
        }
        DestroyWindow(window);
        UnregisterClassW(class, module);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use inputflow_touchpad::contact::Contact;

    const DEVICE_BOUNDS: [(i32, i32); 2] = [(0, 3996), (0, 2242)];
    const DEVICE_SIZE: (f64, f64) = (126.90, 71.20);

    fn point_at_mm(x: f64, y: f64) -> Point {
        Point {
            x: (x * 3996.0 / DEVICE_SIZE.0).round() as i32,
            y: (y * 2242.0 / DEVICE_SIZE.1).round() as i32,
        }
    }

    #[test]
    fn matching_short_releases_replay_focus_failures_and_fast_intentional_taps() {
        // The active frames stayed Trusted until the matching Tip-clear.
        for (start, end, elapsed_us, release, is_editing, rejected) in [
            (
                (126.29662, 5.27172),
                (126.90, 5.52578),
                56_244,
                Confidence::Untrusted,
                false,
                true,
            ), // R1-T3-L1
            (
                (0.0, 25.75522),
                (0.0, 25.31062),
                84_493,
                Confidence::Untrusted,
                false,
                true,
            ), // R2-T2-L1
            (
                (0.60338, 24.42141),
                (1.84189, 23.40517),
                46_597,
                Confidence::Untrusted,
                false,
                true,
            ), // natural-11fb419f #3
            (
                (119.97703, 18.13345),
                (119.97703, 18.13345),
                12_954,
                Confidence::Untrusted,
                true,
                true,
            ), // R1 capture with a weak release about 6.92 mm inside the right edge
            (
                (23.65878, 19.02266),
                (23.62703, 18.83211),
                49_620,
                Confidence::Trusted,
                true,
                false,
            ), // quick-9fa5ecfd #6, 148.89 ms after typing
            (
                (40.39459, 4.63657),
                (40.36284, 4.66833),
                35_770,
                Confidence::Trusted,
                true,
                false,
            ), // explore-0738b0ff #6, near edge and 157.42 ms after typing
            (
                (12.38514, 26.48564),
                (12.19459, 26.13631),
                49_130,
                Confidence::Trusted,
                true,
                false,
            ), // quick-0e70d4a1 #3, 200.84 ms after typing
        ] {
            let start = point_at_mm(start.0, start.1);
            let end = point_at_mm(end.0, end.1);
            let down_at = Instant::now();
            let up_at = down_at + Duration::from_micros(elapsed_us);
            let mut tracker = Tracker::default();
            let mut recognizer = Recognizer::default();
            let frame = |tip, point, confidence| {
                Frame::Single(Contact {
                    id: 0,
                    tip,
                    point,
                    confidence,
                })
            };
            assert!(matches!(
                tracker.observe_touch_click(frame(true, start, Confidence::Trusted), down_at),
                Ok(Some(Transition::Down { .. }))
            ));
            recognizer.begin(
                0,
                start,
                down_at,
                Scale {
                    x_span: 3996.0,
                    y_span: 2242.0,
                    millimeters: Some(DEVICE_SIZE),
                },
                Parameters::default(),
            );
            assert!(matches!(
                tracker.observe_touch_click(frame(false, end, release), up_at),
                Ok(Some(Transition::Up { .. }))
            ));
            assert!(recognizer.position(end, up_at).is_none());
            let (Some(event), _) = recognizer.finish(Some(end), up_at, "").unwrap() else {
                panic!("expected a P1 Short before the release check");
            };
            assert_eq!(event.decision, Decision::Short);
            assert_eq!(
                short_release_rejection(
                    release,
                    is_editing.then_some(150),
                    start,
                    end,
                    DEVICE_BOUNDS,
                    Some(DEVICE_SIZE)
                )
                .is_some(),
                rejected
            );
            assert!(recognizer.finish(Some(end), up_at, "").is_none());
            // Confidence at lift must not stop rearming on the next distinct contact.
            assert!(matches!(
                tracker.observe_touch_click(frame(true, start, Confidence::Trusted), up_at),
                Ok(Some(Transition::Down { .. }))
            ));
        }
    }

    #[test]
    fn weak_release_is_filtered_only_with_valid_physical_edge_evidence() {
        let bounds = [(10, 110), (20, 120)];
        let size = Some((100.0, 100.0));
        let weak_release = |point| {
            short_release_rejection(Confidence::Untrusted, None, point, point, bounds, size)
        };
        for (x, y) in [(14, 70), (15, 70), (105, 70), (60, 25), (60, 115)] {
            assert!(weak_release(Point { x, y }).is_some());
        }
        for (x, y) in [(16, 70), (104, 70), (60, 26), (60, 114), (9, 70)] {
            assert!(weak_release(Point { x, y }).is_none());
        }
        let near_edge = Point { x: 15, y: 70 };
        for confidence in [Confidence::Trusted, Confidence::Unknown] {
            assert!(
                short_release_rejection(confidence, Some(150), near_edge, near_edge, bounds, size)
                    .is_none()
            );
        }
        assert!(
            short_release_rejection(
                Confidence::Untrusted,
                None,
                near_edge,
                near_edge,
                bounds,
                None
            )
            .is_none(),
        );
        assert!(
            short_release_rejection(
                Confidence::Untrusted,
                None,
                near_edge,
                near_edge,
                [(15, 15), (20, 120)],
                size
            )
            .is_none()
        );
    }

    #[test]
    fn weak_interior_releases_only_use_edit_activity_sampled_at_down() {
        assert!(edit_age_at_contact_down(0, 100).is_none());
        let activity = next_edit_activity(0, 1_000);
        let repeat = next_edit_activity(activity, 1_000);
        assert_ne!(activity, repeat);
        assert_eq!(edit_age_at_contact_down(repeat, 1_749), Some(749));
        assert_eq!(edit_age_at_contact_down(repeat, 1_750), Some(750));
        assert_eq!(edit_age_at_contact_down(repeat, 1_751), Some(751));
        let interior = Point { x: 2_000, y: 1_000 };
        let rejection = |confidence, now_ms| {
            short_release_rejection(
                confidence,
                edit_age_at_contact_down(repeat, now_ms),
                interior,
                interior,
                DEVICE_BOUNDS,
                Some(DEVICE_SIZE),
            )
        };
        assert_eq!(
            rejection(Confidence::Untrusted, 1_700),
            Some("untrusted_release_after_editing")
        );
        assert_eq!(rejection(Confidence::Trusted, 1_101), None);
        assert_eq!(rejection(Confidence::Untrusted, 1_751), None);
    }

    #[test]
    fn near_edge_outward_travel_after_editing_filters_r2_but_keeps_the_fast_tap() {
        let rejection = |start, end| {
            short_release_rejection(
                Confidence::Trusted,
                Some(150),
                start,
                end,
                DEVICE_BOUNDS,
                Some(DEVICE_SIZE),
            )
        };
        assert_eq!(
            rejection(Point { x: 3722, y: 989 }, Point { x: 3754, y: 1018 }),
            Some("outward_edge_release_after_editing")
        );
        assert_eq!(
            rejection(Point { x: 2157, y: 1379 }, Point { x: 2161, y: 1381 }),
            None
        );
        // An earlier intentional tap moved farther overall, toward the panel's interior.
        assert_eq!(
            rejection(
                point_at_mm(10.92432, 18.73684),
                point_at_mm(12.25811, 17.72061)
            ),
            None
        );
    }

    #[test]
    fn outward_edge_rule_checks_the_same_edge_and_only_after_editing() {
        let bounds = [(0, 100), (0, 100)];
        let size = Some((100.0, 100.0));
        let start = Point { x: 90, y: 50 };
        let reject = |editing: bool, start, end| {
            short_release_rejection(
                Confidence::Trusted,
                editing.then_some(150),
                start,
                end,
                bounds,
                size,
            )
        };
        assert!(reject(true, start, Point { x: 91, y: 50 }).is_some());
        assert!(reject(false, start, Point { x: 91, y: 50 }).is_none());
        assert!(reject(true, start, Point { x: 89, y: 50 }).is_none());
        assert!(reject(true, start, Point { x: 90, y: 52 }).is_none());
        assert!(reject(true, Point { x: 89, y: 50 }, Point { x: 91, y: 50 }).is_none());
        assert!(reject(true, Point { x: 50, y: 10 }, Point { x: 50, y: 9 }).is_some());
        assert!(reject(true, start, Point { x: 101, y: 50 }).is_none());
    }

    #[test]
    fn immediate_editing_rejects_the_stationary_misclicks_and_the_accepted_tradeoff() {
        let reject = |age, start, end| {
            short_release_rejection(
                Confidence::Trusted,
                Some(age),
                start,
                end,
                DEVICE_BOUNDS,
                Some(DEVICE_SIZE),
            )
        };
        for (age, start, end) in [
            (24, Point { x: 3486, y: 673 }, Point { x: 3486, y: 673 }), // R1 misclick
            (41, Point { x: 3812, y: 1191 }, Point { x: 3818, y: 1193 }), // R2 misclick
            (45, Point { x: 2157, y: 1379 }, Point { x: 2161, y: 1381 }), // Intentional
        ] {
            assert_eq!(reject(age, start, end), Some("keyboard_recent_activity"));
        }
        let point = Point { x: 2157, y: 1379 };
        assert_eq!(reject(99, point, point), Some("keyboard_recent_activity"));
        assert_eq!(reject(100, point, point), Some("keyboard_recent_activity"));
        assert_eq!(reject(101, point, point), None);
    }

    #[test]
    fn physical_editing_downs_include_repeat_and_exclude_nonediting_keys() {
        for vk in [0x08, 0x0d, 0x20, 0x2e, 0x30, 0x41, 0x60, 0x6f, 0xba, 0xe2] {
            assert!(is_edit_key_down(vk, false, false));
            assert!(!is_edit_key_down(vk, true, false));
            assert!(!is_edit_key_down(vk, false, true));
        }
        for vk in [0x09, 0x10, 0x11, 0x12, 0x1b, 0x25, 0x7b] {
            assert!(!is_edit_key_down(vk, false, false));
        }
    }

    #[test]
    fn queued_click_checks_edit_activity_again_after_target_validation() {
        let edits = AtomicU64::new(6);
        let click = Click {
            generation: 1,
            edit_revision: edits.load(Ordering::Acquire),
            valid: Arc::new(AtomicBool::new(true)),
            target: Target {
                foreground: 1,
                hit: 2,
            },
            button: MouseButton::Left,
        };
        assert_eq!(click.send_rejection(&edits, || true), None);
        assert_eq!(click.send_rejection(&edits, || false), Some("output_guard"));
        assert_eq!(
            click.send_rejection(&edits, || {
                edits.fetch_add(1, Ordering::AcqRel);
                true
            }),
            Some("keyboard_activity_before_send")
        );
        assert_eq!(
            click.send_rejection(&edits, || true),
            Some("keyboard_activity_before_send")
        );
        let next_click = Click {
            edit_revision: edits.load(Ordering::Acquire),
            ..click
        };
        assert_eq!(next_click.send_rejection(&edits, || true), None);
    }
}
