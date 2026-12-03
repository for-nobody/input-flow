//! Win32 process-shell support for the product agent: current-session single
//! instance ownership and a notification-area icon on its own message thread.
//!
//! # Safety invariants
//!
//! - Every Win32 handle is created, used, and closed by its documented owner.
//! - The tray window and icon are created and destroyed on the tray thread.
//! - The window procedure accesses only process-lifetime synchronization cells;
//!   it never dereferences caller-owned pointers.
//! - Tray callbacks use a bounded `try_send` and never wait on the agent or Hook.

use std::cell::{Cell, RefCell};
use std::ffi::OsStr;
use std::os::windows::ffi::OsStrExt;
use std::rc::Rc;
use std::sync::atomic::{AtomicBool, AtomicU32, Ordering};
use std::sync::mpsc::{self, Receiver, SyncSender, sync_channel};
use std::sync::{Mutex, OnceLock};
use std::thread::JoinHandle;
use std::time::Duration;

use windows_sys::Win32::Foundation::{
    CloseHandle, ERROR_ALREADY_EXISTS, GetLastError, HWND, LPARAM, LRESULT, POINT, RECT, WPARAM,
};
use windows_sys::Win32::Globalization::GetUserDefaultUILanguage;
use windows_sys::Win32::Graphics::Gdi::{
    COLOR_WINDOW, DeleteObject, GetSysColor, HBITMAP, MONITOR_DEFAULTTONEAREST, MonitorFromRect,
};
use windows_sys::Win32::System::LibraryLoader::GetModuleHandleW;
use windows_sys::Win32::System::Registry::{HKEY_CURRENT_USER, RRF_RT_REG_DWORD, RegGetValueW};
use windows_sys::Win32::System::Threading::{CreateMutexW, GetCurrentThreadId};
use windows_sys::Win32::UI::Accessibility::{HCF_HIGHCONTRASTON, HIGHCONTRASTW};
use windows_sys::Win32::UI::HiDpi::{GetDpiForMonitor, GetSystemMetricsForDpi, MDT_EFFECTIVE_DPI};
use windows_sys::Win32::UI::Shell::{
    NIF_ICON, NIF_MESSAGE, NIF_SHOWTIP, NIF_TIP, NIM_ADD, NIM_DELETE, NIM_MODIFY, NIM_SETFOCUS,
    NIM_SETVERSION, NOTIFYICON_VERSION_4, NOTIFYICONDATAW, NOTIFYICONIDENTIFIER,
    Shell_NotifyIconGetRect, Shell_NotifyIconW,
};
use windows_sys::Win32::UI::WindowsAndMessaging::{
    AllowSetForegroundWindow, AppendMenuW, CS_HREDRAW, CreatePopupMenu, CreateWindowExW,
    DefWindowProcW, DestroyIcon, DestroyMenu, DestroyWindow, DispatchMessageW, GetCursorPos,
    GetIconInfo, GetMessageW, HICON, ICONINFO, IMAGE_ICON, LoadImageW, MB_ICONERROR, MB_OK,
    MB_SETFOREGROUND, MB_TOPMOST, MENUITEMINFOW, MF_CHECKED, MF_GRAYED, MF_SEPARATOR, MF_STRING,
    MIIM_BITMAP, MSG, MessageBoxW, PostThreadMessageW, RegisterClassW, RegisterWindowMessageW,
    SM_CXSMICON, SPI_GETHIGHCONTRAST, SetForegroundWindow, SetMenuDefaultItem, SetMenuItemInfoW,
    SystemParametersInfoW, TPM_LEFTALIGN, TPM_RETURNCMD, TPM_RIGHTBUTTON, TrackPopupMenu,
    TranslateMessage, UnregisterClassW, WM_APP, WM_CONTEXTMENU, WM_DISPLAYCHANGE, WM_DPICHANGED,
    WM_LBUTTONDBLCLK, WM_NULL, WM_POWERBROADCAST, WM_QUIT, WM_RBUTTONUP, WM_SETTINGCHANGE,
    WM_SYSCOLORCHANGE, WM_THEMECHANGED, WNDCLASSW,
};
use windows_sys::core::w;

use super::tray_state::{Health, Icon, TrayState};

const TRAY_ICON_ID: u32 = 1;
const WM_INPUTFLOW_TRAY: u32 = WM_APP + 20;
const WM_INPUTFLOW_REFRESH: u32 = WM_APP + 21;
const MENU_OPEN_SETTINGS: usize = 1001;
const MENU_TOGGLE_PAUSE: usize = 1002;
const MENU_EXIT: usize = 1003;
const MENU_STATUS: usize = 1004;
const MENU_TOGGLE_RULES: usize = 1005;
const MENU_TOGGLE_TOUCHPAD: usize = 1006;
const MENU_OPEN_MANAGER: usize = 1007;
const EVENT_QUEUE_CAPACITY: usize = 16;

static TRAY_EVENTS: OnceLock<Mutex<Option<SyncSender<TrayEvent>>>> = OnceLock::new();
static TASKBAR_CREATED: AtomicU32 = AtomicU32::new(0);
static TRAY_THREAD_ID: AtomicU32 = AtomicU32::new(0);
static SETTINGS_ERROR_OPEN: AtomicBool = AtomicBool::new(false);
static TRAY_STATE: Mutex<TrayState> = Mutex::new(TrayState {
    config_revision: 0,
    rules_enabled: true,
    touchpad_enabled: false,
    paused: false,
    health: Health::Ready,
});
static DROPPED_EVENTS: AtomicU32 = AtomicU32::new(0);
static SHELL_ERRORS: AtomicU32 = AtomicU32::new(0);
static LANGUAGE_MESSAGE: AtomicU32 = AtomicU32::new(0);

thread_local! {
    static TRAY_ICON: RefCell<Option<OwnedIcon>> = const { RefCell::new(None) };
    static LAST_APPEARANCE: RefCell<Option<Appearance>> = const { RefCell::new(None) };
    static VERSION_FOUR: Cell<bool> = const { Cell::new(false) };
    static MENU_OPEN: Cell<bool> = const { Cell::new(false) };
    static TRAY_LANGUAGE: Cell<TrayLanguage> = const { Cell::new(TrayLanguage::English) };
}

pub fn allow_settings_foreground(process_id: u32) {
    // SAFETY: The child PID came from a successful spawn. Windows applies its normal foreground rules.
    unsafe { AllowSetForegroundWindow(process_id) };
}

pub fn notify_settings_error(message: String) -> Result<(), std::io::Error> {
    if SETTINGS_ERROR_OPEN.swap(true, Ordering::AcqRel) {
        return Ok(());
    }
    if let Err(error) = std::thread::Builder::new()
        .name("settings-launch-error".into())
        .spawn(move || {
            show_settings_error(&message);
            SETTINGS_ERROR_OPEN.store(false, Ordering::Release);
        })
    {
        SETTINGS_ERROR_OPEN.store(false, Ordering::Release);
        return Err(error);
    }
    Ok(())
}

pub fn notify_tray_control_error() {
    if SETTINGS_ERROR_OPEN.swap(true, Ordering::AcqRel) {
        return;
    }
    if std::thread::Builder::new().name("tray-control-error".into()).spawn(|| {
        let language = TrayLanguage::load();
        let message = wide(language.text(
            "The preference could not be confirmed. Open Settings and diagnostics to check the current state.",
            "无法确认功能开关的更改。请打开设置与诊断，核对当前状态。",
        ));
        // SAFETY: the message and title are terminated and live through the call.
        unsafe { MessageBoxW(std::ptr::null_mut(), message.as_ptr(), w!("InputFlow"), MB_OK | MB_ICONERROR | MB_SETFOREGROUND) };
        SETTINGS_ERROR_OPEN.store(false, Ordering::Release);
    }).is_err() {
        SETTINGS_ERROR_OPEN.store(false, Ordering::Release);
    }
}

pub fn show_settings_error(message: &str) {
    let message = wide(&format!(
        "{message}\n\nFor a development build, use scripts\\run-windows.ps1 or pass --settings with the Settings executable path. For a portable build, extract the complete archive into one folder."
    ));
    let title = wide("InputFlow - Open Settings");
    // SAFETY: Both strings are NUL-terminated and live for the duration of the call.
    unsafe {
        MessageBoxW(
            std::ptr::null_mut(),
            message.as_ptr(),
            title.as_ptr(),
            MB_OK | MB_ICONERROR | MB_SETFOREGROUND | MB_TOPMOST,
        );
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum SingleInstance {
    Acquired,
    AlreadyRunning,
}

pub const AGENT_INSTANCE_NAME: &str = "Local\\InputFlow.Agent.v1";

pub struct SingleInstanceGuard {
    handle: *mut core::ffi::c_void,
}

// The mutex handle is an opaque kernel value and may be held by the main
// thread while other agent threads run; only Drop closes it.
unsafe impl Send for SingleInstanceGuard {}

impl SingleInstanceGuard {
    pub fn acquire(name: &str) -> Result<(SingleInstance, Option<Self>), String> {
        let name = wide(name);
        // SAFETY: the optional security attributes are null and `name` is a
        // valid NUL-terminated buffer for the duration of the call.
        let handle = unsafe { CreateMutexW(std::ptr::null(), 0, name.as_ptr()) };
        if handle.is_null() {
            // SAFETY: GetLastError has no preconditions and is read immediately.
            return Err(format!("CreateMutexW failed: {}", unsafe {
                GetLastError()
            }));
        }
        // SAFETY: captured immediately after the successful CreateMutexW call.
        let already_running = unsafe { GetLastError() } == ERROR_ALREADY_EXISTS;
        if already_running {
            // SAFETY: `handle` is a valid mutex handle returned above.
            unsafe { CloseHandle(handle) };
            Ok((SingleInstance::AlreadyRunning, None))
        } else {
            Ok((SingleInstance::Acquired, Some(Self { handle })))
        }
    }
}

impl Drop for SingleInstanceGuard {
    fn drop(&mut self) {
        if !self.handle.is_null() {
            // SAFETY: this guard uniquely owns the handle.
            unsafe { CloseHandle(self.handle) };
            self.handle = std::ptr::null_mut();
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum TrayEvent {
    OpenSettings,
    OpenManager,
    SetPaused(bool),
    SetRules { enabled: bool, revision: u64 },
    SetTouchpad { enabled: bool, revision: u64 },
    Exit,
}

pub struct TrayHandle {
    thread_id: u32,
    events: Receiver<TrayEvent>,
    thread: Option<JoinHandle<()>>,
}

impl TrayHandle {
    pub fn start(state: TrayState) -> Result<Self, String> {
        publish_tray_state(state);
        let (event_tx, event_rx) = sync_channel(EVENT_QUEUE_CAPACITY);
        let cell = TRAY_EVENTS.get_or_init(|| Mutex::new(None));
        *cell
            .lock()
            .map_err(|_| "tray event sender lock is poisoned".to_string())? = Some(event_tx);

        let (ready_tx, ready_rx) = mpsc::channel::<Result<u32, String>>();
        let thread = std::thread::spawn(move || tray_thread(ready_tx));
        match ready_rx.recv() {
            Ok(Ok(thread_id)) => Ok(Self {
                thread_id,
                events: event_rx,
                thread: Some(thread),
            }),
            Ok(Err(error)) => {
                let _ = thread.join();
                clear_tray_sender();
                Err(error)
            }
            Err(_) => {
                let _ = thread.join();
                clear_tray_sender();
                Err("tray thread ended before reporting readiness".to_string())
            }
        }
    }

    pub fn recv(&self) -> Result<TrayEvent, mpsc::RecvError> {
        self.events.recv()
    }

    pub fn recv_timeout(&self, timeout: Duration) -> Result<TrayEvent, mpsc::RecvTimeoutError> {
        self.events.recv_timeout(timeout)
    }

    pub fn shutdown(&mut self) -> Result<(), String> {
        if self.thread.is_none() {
            return Ok(());
        }
        // SAFETY: the tray thread publishes its id only after creating a queue.
        if unsafe { PostThreadMessageW(self.thread_id, WM_QUIT, 0, 0) } == 0 {
            // SAFETY: no preconditions; captured immediately after the failure.
            return Err(format!("failed to stop tray thread: {}", unsafe {
                GetLastError()
            }));
        }
        let panicked = self
            .thread
            .take()
            .is_some_and(|thread| thread.join().is_err());
        TRAY_THREAD_ID.store(0, Ordering::Release);
        clear_tray_sender();
        if panicked {
            Err("tray thread panicked".to_string())
        } else {
            Ok(())
        }
    }
}

/// Publish confirmed state from the Agent status watcher, outside the Hook.
pub fn publish_tray_state(state: TrayState) {
    {
        let mut current = TRAY_STATE.lock().unwrap_or_else(|error| error.into_inner());
        if *current == state {
            return;
        }
        *current = state;
    }
    let thread_id = TRAY_THREAD_ID.load(Ordering::Acquire);
    if thread_id != 0 {
        // SAFETY: a non-zero id is published only while the tray thread owns a
        // live message queue. Failure is harmless during concurrent shutdown.
        unsafe { PostThreadMessageW(thread_id, WM_INPUTFLOW_REFRESH, 0, 0) };
    }
}

pub fn tray_state() -> TrayState {
    *TRAY_STATE.lock().unwrap_or_else(|error| error.into_inner())
}

pub fn take_dropped_events() -> u32 {
    DROPPED_EVENTS.swap(0, Ordering::Relaxed)
}

impl Drop for TrayHandle {
    fn drop(&mut self) {
        let _ = self.shutdown();
    }
}

fn tray_thread(ready: mpsc::Sender<Result<u32, String>>) {
    let class_name = wide("InputFlow.Agent.Tray.Window");
    let taskbar_message = {
        let name = wide("TaskbarCreated");
        // SAFETY: `name` is a valid NUL-terminated string.
        unsafe { RegisterWindowMessageW(name.as_ptr()) }
    };
    TASKBAR_CREATED.store(taskbar_message, Ordering::Release);
    // SAFETY: The message identifier is shared only with Settings activation.
    LANGUAGE_MESSAGE.store(
        unsafe { RegisterWindowMessageW(w!("InputFlow.Settings.LanguageChanged.v1")) },
        Ordering::Release,
    );
    TRAY_LANGUAGE.set(TrayLanguage::load());
    // SAFETY: null requests the current module handle.
    let instance = unsafe { GetModuleHandleW(std::ptr::null()) };
    let class = WNDCLASSW {
        style: CS_HREDRAW,
        lpfnWndProc: Some(tray_window_proc),
        cbClsExtra: 0,
        cbWndExtra: 0,
        hInstance: instance,
        hIcon: std::ptr::null_mut(),
        hCursor: std::ptr::null_mut(),
        hbrBackground: std::ptr::null_mut(),
        lpszMenuName: std::ptr::null(),
        lpszClassName: class_name.as_ptr(),
    };
    // SAFETY: `class` and its name remain valid through registration.
    if unsafe { RegisterClassW(&class) } == 0 {
        let _ = ready.send(Err(format!("RegisterClassW failed: {}", unsafe {
            GetLastError()
        })));
        return;
    }
    // SAFETY: registered class and module handle are valid; this creates an
    // invisible top-level owner window on the current thread.
    let window = unsafe {
        CreateWindowExW(
            0,
            class_name.as_ptr(),
            class_name.as_ptr(),
            0,
            0,
            0,
            0,
            0,
            std::ptr::null_mut(),
            std::ptr::null_mut(),
            instance,
            std::ptr::null(),
        )
    };
    if window.is_null() {
        let error = unsafe { GetLastError() };
        // SAFETY: this thread registered the class above.
        unsafe { UnregisterClassW(class_name.as_ptr(), instance) };
        let _ = ready.send(Err(format!("CreateWindowExW failed: {error}")));
        return;
    }
    if let Err(error) = add_tray_icon(window) {
        // SAFETY: this thread owns both resources.
        unsafe {
            DestroyWindow(window);
            UnregisterClassW(class_name.as_ptr(), instance);
        }
        let _ = ready.send(Err(error));
        return;
    }

    // SAFETY: the message queue exists because CreateWindowExW succeeded.
    let thread_id = unsafe { GetCurrentThreadId() };
    TRAY_THREAD_ID.store(thread_id, Ordering::Release);
    if ready.send(Ok(thread_id)).is_err() {
        TRAY_THREAD_ID.store(0, Ordering::Release);
        delete_tray_icon(window);
        unsafe {
            DestroyWindow(window);
            UnregisterClassW(class_name.as_ptr(), instance);
        }
        return;
    }

    let mut message = MSG::default();
    loop {
        // SAFETY: `message` is valid and null HWND reads this thread's queue.
        let result = unsafe { GetMessageW(&mut message, std::ptr::null_mut(), 0, 0) };
        if result <= 0 {
            break;
        }
        if message.message == WM_INPUTFLOW_REFRESH {
            refresh_tray_icon(window, false);
            continue;
        }
        // SAFETY: message was just retrieved from this thread's queue.
        unsafe {
            TranslateMessage(&message);
            DispatchMessageW(&message);
        }
    }

    delete_tray_icon(window);
    TRAY_ICON.with_borrow_mut(|icon| {
        icon.take();
    });
    TRAY_THREAD_ID.store(0, Ordering::Release);
    // SAFETY: this thread owns the window and registered class.
    unsafe {
        DestroyWindow(window);
        UnregisterClassW(class_name.as_ptr(), instance);
    }
}

unsafe extern "system" fn tray_window_proc(
    window: HWND,
    message: u32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    if message == TASKBAR_CREATED.load(Ordering::Acquire) {
        if add_tray_icon(window).is_err() {
            record_shell_error();
        }
        return 0;
    }
    if message == LANGUAGE_MESSAGE.load(Ordering::Acquire) {
        TRAY_LANGUAGE.set(TrayLanguage::load());
        refresh_tray_icon(window, false);
        return 0;
    }
    if matches!(
        message,
        WM_SETTINGCHANGE
            | WM_SYSCOLORCHANGE
            | WM_THEMECHANGED
            | WM_DPICHANGED
            | WM_DISPLAYCHANGE
            | WM_POWERBROADCAST
    ) {
        refresh_tray_icon(window, message == WM_POWERBROADCAST);
    }
    if message == WM_INPUTFLOW_TRAY {
        let event = (lparam as u32) & 0xffff;
        match event {
            WM_CONTEXTMENU => show_context_menu(window),
            WM_RBUTTONUP if !VERSION_FOUR.get() => show_context_menu(window),
            WM_LBUTTONDBLCLK => send_tray_event(TrayEvent::OpenSettings),
            _ => {}
        }
        return 0;
    }
    // SAFETY: unhandled messages are delegated to the system window procedure.
    unsafe { DefWindowProcW(window, message, wparam, lparam) }
}

fn show_context_menu(window: HWND) {
    if MENU_OPEN.replace(true) {
        return;
    }
    show_menu(window);
    MENU_OPEN.set(false);
}

fn show_menu(window: HWND) {
    // SAFETY: the menu is local and destroyed on this thread after tracking.
    let menu = unsafe { CreatePopupMenu() };
    if menu.is_null() {
        record_shell_error();
        return;
    }

    let state = tray_state();
    let language = TRAY_LANGUAGE.get();
    let status = status_text(state, language);
    if LAST_APPEARANCE.with_borrow(|last| last.as_ref().is_none_or(|last| last.tooltip != status)) {
        refresh_tray_icon(window, false);
    }
    let status = wide(&status);
    let open = wide(language.text("Open Settings", "打开设置"));
    let rules = wide(language.text("Enable Input Rules", "启用输入规则"));
    let touchpad = wide(language.text("Enable Touchpad", "启用触控板"));
    let manager = wide(language.text("Open Touchpad Manager", "打开触控板管理器"));
    let pause = wide(if state.paused {
        language.text("Resume All", "恢复全部")
    } else {
        language.text("Pause All", "暂停全部")
    });
    let exit = wide(language.text("Exit InputFlow", "退出 InputFlow"));
    let configuration = if state.can_configure() { 0 } else { MF_GRAYED };
    let manager_state = if state.can_open_manager() {
        0
    } else {
        MF_GRAYED
    };
    let pause_state = if state.health == Health::HookStopped {
        MF_GRAYED
    } else {
        0
    };

    // In high contrast the status row uses system-rendered text. Otherwise retain
    // its bitmap through any refresh in the nested Windows menu loop.
    let bitmap = if high_contrast_enabled() {
        None
    } else {
        TRAY_ICON.with_borrow(|icon| icon.as_ref().and_then(|icon| icon.menu_bitmap.clone()))
    };
    // SAFETY: menu and the NUL-terminated text remain valid throughout these calls.
    unsafe {
        AppendMenuW(menu, MF_STRING | MF_GRAYED, MENU_STATUS, status.as_ptr());
        if let Some(bitmap) = &bitmap {
            SetMenuItemInfoW(
                menu,
                MENU_STATUS as u32,
                0,
                &MENUITEMINFOW {
                    cbSize: size_of::<MENUITEMINFOW>() as u32,
                    fMask: MIIM_BITMAP,
                    hbmpItem: bitmap.0,
                    ..Default::default()
                },
            );
        }
        AppendMenuW(menu, MF_STRING, MENU_OPEN_SETTINGS, open.as_ptr());
        SetMenuDefaultItem(menu, MENU_OPEN_SETTINGS as u32, 0);
        AppendMenuW(menu, MF_SEPARATOR, 0, std::ptr::null());
        let rules_checked = if state.rules_enabled { MF_CHECKED } else { 0 };
        let touchpad_checked = if state.touchpad_enabled {
            MF_CHECKED
        } else {
            0
        };
        AppendMenuW(
            menu,
            MF_STRING | configuration | rules_checked,
            MENU_TOGGLE_RULES,
            rules.as_ptr(),
        );
        AppendMenuW(
            menu,
            MF_STRING | configuration | touchpad_checked,
            MENU_TOGGLE_TOUCHPAD,
            touchpad.as_ptr(),
        );
        AppendMenuW(
            menu,
            MF_STRING | manager_state,
            MENU_OPEN_MANAGER,
            manager.as_ptr(),
        );
        AppendMenuW(
            menu,
            MF_STRING | pause_state,
            MENU_TOGGLE_PAUSE,
            pause.as_ptr(),
        );
        AppendMenuW(menu, MF_SEPARATOR, 0, std::ptr::null());
        AppendMenuW(menu, MF_STRING, MENU_EXIT, exit.as_ptr());
        SetForegroundWindow(window);
    }

    let point = icon_rect(window).map_or_else(
        || {
            let mut cursor = POINT::default();
            // SAFETY: cursor points to writable stack storage.
            unsafe { GetCursorPos(&mut cursor) };
            cursor
        },
        |rect| POINT {
            x: (rect.left + rect.right) / 2,
            y: (rect.top + rect.bottom) / 2,
        },
    );
    // SAFETY: The window and menu are valid for the entire nested tracking loop.
    let selected = unsafe {
        let selected = TrackPopupMenu(
            menu,
            TPM_LEFTALIGN | TPM_RIGHTBUTTON | TPM_RETURNCMD,
            point.x,
            point.y,
            0,
            window,
            std::ptr::null(),
        ) as usize;
        DestroyMenu(menu);
        PostThreadMessageW(GetCurrentThreadId(), WM_NULL, 0, 0);
        Shell_NotifyIconW(NIM_SETFOCUS, &notification_id(window));
        selected
    };

    let event = match selected {
        MENU_OPEN_SETTINGS => TrayEvent::OpenSettings,
        MENU_OPEN_MANAGER => TrayEvent::OpenManager,
        MENU_TOGGLE_PAUSE => TrayEvent::SetPaused(!state.paused),
        MENU_TOGGLE_RULES => TrayEvent::SetRules {
            enabled: !state.rules_enabled,
            revision: state.config_revision,
        },
        MENU_TOGGLE_TOUCHPAD => TrayEvent::SetTouchpad {
            enabled: !state.touchpad_enabled,
            revision: state.config_revision,
        },
        MENU_EXIT => TrayEvent::Exit,
        _ => return,
    };
    send_tray_event(event);
}

fn add_tray_icon(window: HWND) -> Result<(), String> {
    let (mut data, appearance) = notification_data(window)?;
    // SAFETY: all referenced resources belong to the tray thread.
    unsafe {
        if Shell_NotifyIconW(NIM_ADD, &data) == 0 {
            return Err(format!(
                "Shell_NotifyIconW(NIM_ADD) failed: {}",
                GetLastError()
            ));
        }
        data.Anonymous.uVersion = NOTIFYICON_VERSION_4;
        VERSION_FOUR.set(Shell_NotifyIconW(NIM_SETVERSION, &data) != 0);
    }
    LAST_APPEARANCE.replace(Some(appearance));
    Ok(())
}

fn refresh_tray_icon(window: HWND, force: bool) {
    let updated = notification_data(window).is_ok_and(|(data, appearance)| {
        if !force && LAST_APPEARANCE.with_borrow(|last| last.as_ref() == Some(&appearance)) {
            return true;
        }
        // SAFETY: The data and its current icon refer to this window.
        let success = unsafe { Shell_NotifyIconW(NIM_MODIFY, &data) != 0 };
        if success {
            LAST_APPEARANCE.replace(Some(appearance));
        }
        success
    });
    if !updated && add_tray_icon(window).is_err() {
        record_shell_error();
    }
}

fn delete_tray_icon(window: HWND) {
    // SAFETY: deletion also succeeds as best effort after Explorer has lost it.
    unsafe { Shell_NotifyIconW(NIM_DELETE, &notification_id(window)) };
}

fn notification_id(window: HWND) -> NOTIFYICONDATAW {
    NOTIFYICONDATAW {
        cbSize: size_of::<NOTIFYICONDATAW>() as u32,
        hWnd: window,
        uID: TRAY_ICON_ID,
        ..Default::default()
    }
}

#[derive(PartialEq, Eq)]
struct Appearance {
    resource: u16,
    size: i32,
    tooltip: String,
}

fn notification_data(window: HWND) -> Result<(NOTIFYICONDATAW, Appearance), String> {
    let state = tray_state();
    let theme_id = if light_shell_theme() { 207 } else { 201 };
    let state_id = match state.icon() {
        Icon::Rules => 0,
        Icon::Touchpad => 1,
        Icon::All => 2,
        Icon::Paused => 3,
        Icon::Warning => 4,
        Icon::Error => 5,
    };
    let appearance = Appearance {
        resource: theme_id + state_id,
        size: icon_size(window),
        tooltip: status_text(state, TRAY_LANGUAGE.get()),
    };
    let Appearance { resource, size, .. } = appearance;
    let icon = TRAY_ICON.with_borrow_mut(|cached| -> Result<HICON, String> {
        if cached
            .as_ref()
            .is_none_or(|icon| icon.resource != resource || icon.size != size)
        {
            *cached = Some(OwnedIcon::load(resource, size)?);
        }
        Ok(cached.as_ref().expect("cached tray icon").handle)
    })?;
    let mut data = notification_id(window);
    data.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP;
    data.uCallbackMessage = WM_INPUTFLOW_TRAY;
    data.hIcon = icon;
    copy_wide(&appearance.tooltip, &mut data.szTip);
    Ok((data, appearance))
}

fn icon_rect(window: HWND) -> Option<RECT> {
    let id = NOTIFYICONIDENTIFIER {
        cbSize: size_of::<NOTIFYICONIDENTIFIER>() as u32,
        hWnd: window,
        uID: TRAY_ICON_ID,
        ..Default::default()
    };
    let mut rect = RECT::default();
    // SAFETY: Windows writes the rectangle into rect when it finds this icon.
    (unsafe { Shell_NotifyIconGetRect(&id, &mut rect) } >= 0).then_some(rect)
}

fn icon_size(window: HWND) -> i32 {
    let mut dpi = 96;
    if let Some(rect) = icon_rect(window) {
        let mut dpi_y = 96;
        // SAFETY: the rectangle and mutable DPI outputs are valid.
        unsafe {
            let monitor = MonitorFromRect(&rect, MONITOR_DEFAULTTONEAREST);
            if !monitor.is_null() {
                GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, &mut dpi, &mut dpi_y);
            }
        }
    }
    // SAFETY: SM_CXSMICON is a valid system metric.
    unsafe { GetSystemMetricsForDpi(SM_CXSMICON, dpi) }.clamp(16, 48)
}

fn light_shell_theme() -> bool {
    if high_contrast_enabled() {
        // SAFETY: COLOR_WINDOW is a valid system color index.
        let background = unsafe { GetSysColor(COLOR_WINDOW) };
        let red = background & 0xff;
        let green = (background >> 8) & 0xff;
        let blue = (background >> 16) & 0xff;
        return 299 * red + 587 * green + 114 * blue >= 128_000;
    }

    let mut value = 0u32;
    let mut bytes = size_of::<u32>() as u32;
    // SAFETY: the path and value names are terminated, and the output buffer is a DWORD.
    let result = unsafe {
        RegGetValueW(
            HKEY_CURRENT_USER,
            w!("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"),
            w!("SystemUsesLightTheme"),
            RRF_RT_REG_DWORD,
            std::ptr::null_mut(),
            (&mut value as *mut u32).cast(),
            &mut bytes,
        )
    };
    result == 0 && bytes == size_of::<u32>() as u32 && value == 1
}

fn high_contrast_enabled() -> bool {
    let mut contrast = HIGHCONTRASTW {
        cbSize: size_of::<HIGHCONTRASTW>() as u32,
        ..Default::default()
    };
    // SAFETY: the sized structure is writable for the duration of this call.
    let result = unsafe {
        SystemParametersInfoW(
            SPI_GETHIGHCONTRAST,
            contrast.cbSize,
            (&mut contrast as *mut HIGHCONTRASTW).cast(),
            0,
        )
    };
    result != 0 && contrast.dwFlags & HCF_HIGHCONTRASTON != 0
}

struct OwnedIcon {
    handle: HICON,
    resource: u16,
    size: i32,
    menu_bitmap: Option<Rc<OwnedBitmap>>,
}

impl OwnedIcon {
    fn load(resource: u16, size: i32) -> Result<Self, String> {
        // SAFETY: MAKEINTRESOURCE accepts the numeric resource ID. Omitting LR_SHARED
        // gives this thread ownership of the loaded icon.
        let handle = unsafe {
            LoadImageW(
                GetModuleHandleW(std::ptr::null()),
                usize::from(resource) as *const u16,
                IMAGE_ICON,
                size,
                size,
                0,
            )
        };
        if handle.is_null() {
            return Err(format!(
                "could not load InputFlow icon resource {resource}: {}",
                unsafe { GetLastError() }
            ));
        }
        let mut icon = Self {
            handle,
            resource,
            size,
            menu_bitmap: None,
        };
        icon.menu_bitmap = icon.copy_menu_bitmap().map(Rc::new);
        Ok(icon)
    }

    fn copy_menu_bitmap(&self) -> Option<OwnedBitmap> {
        let mut info = ICONINFO::default();
        // SAFETY: this icon is live and Windows returns independent bitmap copies.
        if unsafe { GetIconInfo(self.handle, &mut info) } == 0 {
            return None;
        }
        if !info.hbmMask.is_null() {
            // SAFETY: GetIconInfo transfers ownership of this bitmap.
            unsafe { DeleteObject(info.hbmMask) };
        }
        (!info.hbmColor.is_null()).then_some(OwnedBitmap(info.hbmColor))
    }
}

impl Drop for OwnedIcon {
    fn drop(&mut self) {
        // SAFETY: this is an owned icon loaded without LR_SHARED.
        unsafe { DestroyIcon(self.handle) };
    }
}

struct OwnedBitmap(HBITMAP);

impl Drop for OwnedBitmap {
    fn drop(&mut self) {
        // SAFETY: the menu has already stopped tracking and been destroyed.
        unsafe { DeleteObject(self.0) };
    }
}

#[derive(Clone, Copy)]
enum TrayLanguage {
    English,
    Chinese,
}

impl TrayLanguage {
    fn load() -> Self {
        use std::io::Read;

        let language = std::env::var_os("LOCALAPPDATA")
            .and_then(|dir| {
                std::fs::File::open(
                    std::path::PathBuf::from(dir).join("InputFlow/ui-preferences.json"),
                )
                .ok()
            })
            .and_then(|file| {
                let mut bytes = Vec::new();
                file.take(4097).read_to_end(&mut bytes).ok()?;
                if bytes.len() > 4096 {
                    return None;
                }
                let preference: serde_json::Value = serde_json::from_slice(&bytes).ok()?;
                match preference.get("language")?.as_str()? {
                    "en-US" => Some(Self::English),
                    "zh-CN" => Some(Self::Chinese),
                    _ => None,
                }
            });
        language.unwrap_or_else(|| {
            // Settings falls back to English and supports the zh-CN Windows display language.
            if unsafe { GetUserDefaultUILanguage() } == 0x0804 {
                Self::Chinese
            } else {
                Self::English
            }
        })
    }

    fn text(self, english: &'static str, chinese: &'static str) -> &'static str {
        match self {
            Self::English => english,
            Self::Chinese => chinese,
        }
    }
}

fn status_text(state: TrayState, language: TrayLanguage) -> String {
    let title = match state.icon() {
        Icon::Rules => language.text("Rules Active", "输入规则已启用"),
        Icon::Touchpad => language.text("Touchpad Active", "触控板已启用"),
        Icon::All => language.text("All Active", "全部已启用"),
        Icon::Paused => language.text("Paused", "已暂停"),
        Icon::Warning => language.text("Warning", "警告"),
        Icon::Error => language.text("Error", "错误"),
    };
    let reason = match state.health {
        Health::HookStopped => language.text("input runtime stopped", "输入运行时已停止"),
        Health::IpcUnavailable => language.text("communication unavailable", "通信不可用"),
        Health::ConfigUnavailable => language.text("configuration unavailable", "配置不可写"),
        Health::TouchpadUnavailable => language.text("touchpad unavailable", "触控板不可用"),
        Health::TouchpadOutputFault => {
            language.text("touchpad output unavailable", "触控板输出不可用")
        }
        Health::Ready if state.paused => language.text("all input paused", "全局暂停"),
        Health::Ready if !state.rules_enabled && !state.touchpad_enabled => {
            language.text("both features disabled", "两项功能均已关闭")
        }
        Health::Ready => return format!("InputFlow — {title}"),
    };
    format!("InputFlow — {title} ({reason})")
}

fn record_shell_error() {
    SHELL_ERRORS.fetch_add(1, Ordering::Relaxed);
}

pub fn take_shell_errors() -> u32 {
    SHELL_ERRORS.swap(0, Ordering::Relaxed)
}

fn send_tray_event(event: TrayEvent) {
    if let Some(cell) = TRAY_EVENTS.get()
        && let Ok(sender) = cell.lock()
        && let Some(sender) = sender.as_ref()
        && sender.try_send(event).is_err()
    {
        DROPPED_EVENTS.fetch_add(1, Ordering::Relaxed);
    }
}

fn clear_tray_sender() {
    if let Some(cell) = TRAY_EVENTS.get()
        && let Ok(mut sender) = cell.lock()
    {
        *sender = None;
    }
}

fn wide(value: &str) -> Vec<u16> {
    OsStr::new(value)
        .encode_wide()
        .chain(std::iter::once(0))
        .collect()
}

fn copy_wide(value: &str, destination: &mut [u16]) {
    destination.fill(0);
    let capacity = destination.len().saturating_sub(1);
    let encoded = OsStr::new(value).encode_wide();
    for (slot, value) in destination.iter_mut().take(capacity).zip(encoded) {
        *slot = value;
    }
    if capacity > 0 && (0xd800..=0xdbff).contains(&destination[capacity - 1]) {
        destination[capacity - 1] = 0;
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn tooltip_copy_is_bounded_and_nul_terminated() {
        let mut target = [0xFFFF; 8];
        copy_wide("0123456789", &mut target);
        assert_eq!(&target[..7], &[48, 49, 50, 51, 52, 53, 54]);
        assert_eq!(target[7], 0);
        let mut target = [0xFFFF; 4];
        copy_wide("a😀b", &mut target);
        assert_eq!(target, [97, 0xd83d, 0xde00, 0]);
        let mut target = [0xFFFF; 3];
        copy_wide("a😀b", &mut target);
        assert_eq!(target, [97, 0, 0]);
    }

    #[test]
    fn named_mutex_reports_a_second_instance_and_releases_cleanly() {
        let name = format!(
            "Local\\InputFlow.Agent.Test.{}.{}",
            std::process::id(),
            line!()
        );
        let (first, guard) = SingleInstanceGuard::acquire(&name).unwrap();
        assert_eq!(first, SingleInstance::Acquired);

        let (second, second_guard) = SingleInstanceGuard::acquire(&name).unwrap();
        assert_eq!(second, SingleInstance::AlreadyRunning);
        assert!(second_guard.is_none());

        drop(guard);
        let (third, third_guard) = SingleInstanceGuard::acquire(&name).unwrap();
        assert_eq!(third, SingleInstance::Acquired);
        assert!(third_guard.is_some());
    }
}
