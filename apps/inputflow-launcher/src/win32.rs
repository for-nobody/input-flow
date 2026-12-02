use std::ffi::{OsStr, c_void};
use std::io;
use std::os::windows::ffi::OsStrExt;
use std::path::Path;
use std::ptr::null_mut;

use windows_sys::Wdk::System::SystemServices::RtlGetVersion;
use windows_sys::Win32::Foundation::{
    CloseHandle, ERROR_FILE_NOT_FOUND, FreeLibrary, HMODULE, HWND,
};
use windows_sys::Win32::Globalization::GetUserDefaultUILanguage;
use windows_sys::Win32::System::Diagnostics::Debug::{
    SEM_FAILCRITICALERRORS, SEM_NOGPFAULTERRORBOX, SEM_NOOPENFILEERRORBOX, SetErrorMode,
};
use windows_sys::Win32::System::LibraryLoader::{
    GetModuleHandleW, GetProcAddress, LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR,
    LOAD_LIBRARY_SEARCH_SYSTEM32, LoadLibraryExW,
};
use windows_sys::Win32::System::SystemInformation::OSVERSIONINFOW;
use windows_sys::Win32::System::Threading::{
    GetCurrentProcess, OpenMutexW, SYNCHRONIZATION_SYNCHRONIZE,
};
use windows_sys::Win32::UI::WindowsAndMessaging::{
    EnumWindows, GetPropW, GetWindowThreadProcessId, MB_ICONERROR, MB_OK, MB_SETFOREGROUND,
    MessageBoxW,
};

use crate::Language;

pub fn wide(value: impl AsRef<OsStr>) -> Vec<u16> {
    value.as_ref().encode_wide().chain([0]).collect()
}

pub fn language() -> Language {
    match unsafe { GetUserDefaultUILanguage() } {
        0x0004 | 0x0804 | 0x1004 => Language::Chinese,
        _ => Language::English,
    }
}

pub fn show(language: Language, message: &str) {
    let title = wide(language.text("InputFlow", "InputFlow 启动器"));
    let message = wide(message);
    // The strings are NUL-terminated and remain alive for the modal call.
    unsafe {
        MessageBoxW(
            null_mut(),
            message.as_ptr(),
            title.as_ptr(),
            MB_OK | MB_ICONERROR | MB_SETFOREGROUND,
        )
    };
}

pub fn suppress_system_errors() {
    // The mode is inherited by the child processes. Only the launcher displays an error.
    unsafe {
        SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX | SEM_NOOPENFILEERRORBOX)
    };
}

pub fn windows_version() -> Option<(u32, u32, u32)> {
    let mut version = OSVERSIONINFOW {
        dwOSVersionInfoSize: size_of::<OSVERSIONINFOW>() as u32,
        ..Default::default()
    };
    // RtlGetVersion reports the running kernel version, including its build number.
    (unsafe { RtlGetVersion(&mut version) } == 0).then_some((
        version.dwMajorVersion,
        version.dwMinorVersion,
        version.dwBuildNumber,
    ))
}

pub fn native_x64() -> Option<bool> {
    type IsWow64Process2 = unsafe extern "system" fn(*mut c_void, *mut u16, *mut u16) -> i32;
    // Resolve dynamically so Windows older than 1709 can still display the version error.
    let kernel = unsafe { GetModuleHandleW(wide("kernel32.dll").as_ptr()) };
    let symbol = unsafe { GetProcAddress(kernel, c"IsWow64Process2".as_ptr().cast()) }?;
    let query: IsWow64Process2 = unsafe { std::mem::transmute(symbol) };
    let (mut process_machine, mut native_machine) = (0, 0);
    let ok = unsafe {
        query(
            GetCurrentProcess(),
            &mut process_machine,
            &mut native_machine,
        )
    };
    (ok != 0).then_some(native_machine == 0x8664)
}

pub fn mutex_exists(name: &str) -> io::Result<bool> {
    // Open an existing mutex without creating a new object or taking ownership.
    let handle = unsafe { OpenMutexW(SYNCHRONIZATION_SYNCHRONIZE, 0, wide(name).as_ptr()) };
    if handle.is_null() {
        let error = io::Error::last_os_error();
        return if error.raw_os_error() == Some(ERROR_FILE_NOT_FOUND as i32) {
            Ok(false)
        } else {
            Err(error)
        };
    }
    unsafe { CloseHandle(handle) };
    Ok(true)
}

pub fn settings_window_exists(pid: u32) -> bool {
    // EnumWindows calls its callback synchronously, so this state remains valid.
    let mut state = (pid, false, wide("InputFlow.Settings.MainWindow.v1"));
    unsafe {
        EnumWindows(
            Some(find_settings_window),
            (&mut state as *mut (u32, bool, Vec<u16>)) as isize,
        )
    };
    state.1
}

unsafe extern "system" fn find_settings_window(window: HWND, data: isize) -> i32 {
    let (pid, found, property) = unsafe { &mut *(data as *mut (u32, bool, Vec<u16>)) };
    let mut owner = 0;
    unsafe { GetWindowThreadProcessId(window, &mut owner) };
    if owner == *pid && unsafe { GetPropW(window, property.as_ptr()) } as usize == 1 {
        *found = true;
        return 0;
    }
    1
}

pub struct Library(HMODULE);

impl Library {
    pub fn open(path: &Path) -> io::Result<Self> {
        debug_assert!(path.is_absolute());
        Self::load(
            path.as_os_str(),
            LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32,
        )
    }

    pub fn system(name: &str) -> io::Result<Self> {
        Self::load(OsStr::new(name), LOAD_LIBRARY_SEARCH_SYSTEM32)
    }

    fn load(name: &OsStr, flags: u32) -> io::Result<Self> {
        // A named system DLL is restricted to System32. A bundled DLL is loaded by absolute path.
        let handle = unsafe { LoadLibraryExW(wide(name).as_ptr(), null_mut(), flags) };
        if handle.is_null() {
            Err(io::Error::last_os_error())
        } else {
            Ok(Self(handle))
        }
    }

    pub fn symbol(&self, name: &std::ffi::CStr) -> Option<unsafe extern "system" fn() -> isize> {
        unsafe { GetProcAddress(self.0, name.as_ptr().cast()) }
    }
}

impl Drop for Library {
    fn drop(&mut self) {
        unsafe { FreeLibrary(self.0) };
    }
}
