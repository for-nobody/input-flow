use std::collections::BTreeSet;
use std::ffi::c_void;
use std::fs;
use std::io;
use std::os::windows::ffi::OsStringExt;
use std::path::{Component, Path, PathBuf};
use std::ptr::{null, null_mut};
use std::time::Duration;

use serde::Deserialize;
use windows_sys::Win32::System::Com::{COINIT_APARTMENTTHREADED, CoInitializeEx, CoUninitialize};

use crate::win32::{self, Library, wide};
use crate::{AGENT, Language, SETTINGS, bounded_probe};

const MANIFEST: &str = "package-manifest.json";
const NETHOST: &str = "nethost.dll";
const RUNTIME_CONFIG: &str = "InputFlow.Settings.runtimeconfig.json";
const BOOTSTRAP: &str = "Microsoft.WindowsAppRuntime.Bootstrap.dll";
const REQUIRED_FILES: &[&str] = &[
    AGENT,
    SETTINGS,
    "InputFlow.Settings.dll",
    "InputFlow.Settings.deps.json",
    "InputFlow.Settings.pri",
    "Microsoft.WindowsAppRuntime.Bootstrap.Net.dll",
    NETHOST,
    RUNTIME_CONFIG,
    BOOTSTRAP,
];

const PROBE_LIBRARY_ERROR: i32 = 20;
const PROBE_CONTRACT_ERROR: i32 = 21;
const PROBE_WRONG_ARCHITECTURE: i32 = 22;
const PROBE_NOT_AVAILABLE: i32 = 23;

#[derive(Deserialize)]
struct Package {
    startup_files: Vec<String>,
    windows_app_sdk_version: String,
    windows_app_bootstrap: Bootstrap,
}

#[derive(Deserialize)]
struct Bootstrap {
    release_major_minor: u32,
    version_tag: String,
    minimum_version: u64,
}

fn read_package(root: &Path) -> Option<Package> {
    let package: Package = serde_json::from_slice(&fs::read(root.join(MANIFEST)).ok()?).ok()?;
    let valid = !package.startup_files.is_empty()
        && package.startup_files.iter().all(|name| {
            !name.is_empty()
                && !name.contains(':')
                && Path::new(name)
                    .components()
                    .all(|part| matches!(part, Component::Normal(_)))
        });
    valid.then_some(package)
}

pub fn check(executable: &Path, root: &Path, language: Language) -> Vec<String> {
    let mut issues = Vec::new();
    let package = read_package(root);
    let mut files: BTreeSet<&str> = REQUIRED_FILES.iter().copied().collect();
    if let Some(package) = &package {
        files.extend(package.startup_files.iter().map(String::as_str));
    } else if file_issue(root, MANIFEST, language).is_none() {
        issues.push(format!(
            "{MANIFEST} — {}",
            language.text("invalid package manifest", "包清单无效")
        ));
    }
    files.insert(MANIFEST);
    for name in files {
        if let Some(issue) = file_issue(root, name, language) {
            issues.push(issue);
        }
    }

    let version = win32::windows_version();
    let architecture = win32::native_x64();
    if !version.is_some_and(|version| version >= (10, 0, 17763)) {
        let required = language.text(
            "requires Windows 10 build 17763 or later",
            "需要 Windows 10 build 17763 或更新版本",
        );
        issues.push(match version {
            Some((major, minor, build)) => format!("Windows {major}.{minor}.{build} — {required}"),
            None => format!(
                "Windows — {}",
                language.text("could not check the system version", "无法检查系统版本")
            ),
        });
    }
    if architecture == Some(false) {
        issues.push(format!(
            "Windows — {}",
            language.text("requires a native x64 system", "需要原生 x64 系统")
        ));
    } else if architecture.is_none() && version.is_some_and(|version| version >= (10, 0, 17763)) {
        issues.push(format!(
            "Windows — {}",
            language.text(
                "could not check the system architecture",
                "无法检查系统架构"
            )
        ));
    }
    if architecture != Some(true) || !version.is_some_and(|version| version >= (10, 0, 17763)) {
        return issues;
    }

    let vc_ok = check_probe(
        executable,
        root,
        "--probe-vc",
        "Microsoft Visual C++ Redistributable x64",
        language.text(
            "required library VCRUNTIME140.dll could not be loaded",
            "无法加载所需的 VCRUNTIME140.dll",
        ),
        language,
        &mut issues,
    );
    if file_issue(root, NETHOST, language).is_none()
        && file_issue(root, RUNTIME_CONFIG, language).is_none()
    {
        // A missing/incompatible host is confirmed even when VC++ is missing. A
        // load failure with an unresolved native prerequisite is inconclusive.
        let result = bounded_probe(executable, root, "--probe-dotnet", Duration::from_secs(8));
        if !(!vc_ok && matches!(result, Ok(PROBE_LIBRARY_ERROR))) {
            add_probe_issue(
                result,
                ".NET Desktop Runtime 10 x64",
                language.text(
                    "no compatible runtime could be resolved or loaded",
                    "未能解析或加载兼容的运行时",
                ),
                language,
                &mut issues,
            );
        }
    }
    if let Some(package) = &package
        && file_issue(root, BOOTSTRAP, language).is_none()
    {
        let name = format!(
            "Windows App Runtime x64 (SDK {})",
            package.windows_app_sdk_version
        );
        check_probe(
            executable,
            root,
            "--probe-windows-app-runtime",
            &name,
            language.text(
                "Bootstrap could not resolve or load a compatible runtime for this user",
                "Bootstrap 无法为当前用户解析或加载兼容的运行时",
            ),
            language,
            &mut issues,
        );
    }
    issues
}

fn file_issue(root: &Path, name: &str, language: Language) -> Option<String> {
    let status = match fs::metadata(root.join(name)) {
        Ok(metadata) if metadata.is_file() && metadata.len() > 0 => return None,
        Ok(_) => language.text("invalid package file", "包文件无效"),
        Err(error) if error.kind() == io::ErrorKind::NotFound => {
            language.text("missing from package", "包内缺失")
        }
        Err(_) => language.text("cannot access package file", "无法访问包文件"),
    };
    Some(format!("{name} — {status}"))
}

fn check_probe(
    executable: &Path,
    root: &Path,
    probe: &str,
    name: &str,
    unavailable: &str,
    language: Language,
    issues: &mut Vec<String>,
) -> bool {
    let result = bounded_probe(executable, root, probe, Duration::from_secs(8));
    let ok = matches!(result, Ok(0));
    add_probe_issue(result, name, unavailable, language, issues);
    ok
}

fn add_probe_issue(
    result: io::Result<i32>,
    name: &str,
    unavailable: &str,
    language: Language,
    issues: &mut Vec<String>,
) {
    let status = match result {
        Ok(0) => return,
        Ok(PROBE_WRONG_ARCHITECTURE) => language
            .text(
                "incompatible architecture; x64 required",
                "架构不兼容，需要 x64",
            )
            .to_owned(),
        Ok(PROBE_CONTRACT_ERROR) => language
            .text(
                "invalid runtime configuration or bootstrap component",
                "运行时配置或引导组件无效",
            )
            .to_owned(),
        Ok(PROBE_NOT_AVAILABLE | PROBE_LIBRARY_ERROR) => unavailable.to_owned(),
        Ok(code) => format!("{unavailable} (0x{:08X})", code as u32),
        Err(error) if error.kind() == io::ErrorKind::TimedOut => {
            language.text("check timed out", "检查超时").to_owned()
        }
        Err(error) => format!(
            "{} ({error})",
            language.text("could not run check", "无法执行检查")
        ),
    };
    issues.push(format!("{name} — {status}"));
}

fn library_error(error: io::Error) -> i32 {
    match error.raw_os_error() {
        Some(193 | 216) => PROBE_WRONG_ARCHITECTURE,
        _ => PROBE_LIBRARY_ERROR,
    }
}

pub fn probe_vc() -> i32 {
    Library::system("VCRUNTIME140.dll").map_or_else(library_error, |_| 0)
}

#[repr(C)]
struct GetHostParameters {
    size: usize,
    assembly_path: *const u16,
    dotnet_root: *const u16,
}

pub fn probe_dotnet(root: &Path) -> i32 {
    type GetHostPath = unsafe extern "C" fn(*mut u16, *mut usize, *const GetHostParameters) -> i32;
    type Initialize = unsafe extern "C" fn(*const u16, *const c_void, *mut *mut c_void) -> i32;
    type Close = unsafe extern "C" fn(*mut c_void) -> i32;
    let nethost = match Library::open(&root.join(NETHOST)) {
        Ok(library) => library,
        Err(error) => return library_error(error),
    };
    let Some(get_host_path) = nethost.symbol(c"get_hostfxr_path") else {
        return PROBE_CONTRACT_ERROR;
    };
    let get_host_path: GetHostPath = unsafe { std::mem::transmute(get_host_path) };
    let assembly = wide(root.join("InputFlow.Settings.dll"));
    let params = GetHostParameters {
        size: size_of::<GetHostParameters>(),
        assembly_path: assembly.as_ptr(),
        dotnet_root: null(),
    };
    let mut buffer = vec![0u16; 32768];
    let mut size = buffer.len();
    // Let the official host discover hostfxr using the apphost's search rules.
    let result = unsafe { get_host_path(buffer.as_mut_ptr(), &mut size, &params) };
    if result != 0 {
        return result;
    }
    let path = PathBuf::from(std::ffi::OsString::from_wide(&buffer[..size - 1]));
    if !path.is_absolute() {
        return PROBE_CONTRACT_ERROR;
    }
    let host = match Library::open(&path) {
        Ok(host) => host,
        Err(error) => return library_error(error),
    };
    let (Some(initialize), Some(close)) = (
        host.symbol(c"hostfxr_initialize_for_runtime_config"),
        host.symbol(c"hostfxr_close"),
    ) else {
        return PROBE_CONTRACT_ERROR;
    };
    let initialize: Initialize = unsafe { std::mem::transmute(initialize) };
    let close: Close = unsafe { std::mem::transmute(close) };
    let mut context = null_mut();
    let config = wide(root.join(RUNTIME_CONFIG));
    let result = unsafe { initialize(config.as_ptr(), null(), &mut context) };
    if !context.is_null() {
        unsafe { close(context) };
    }
    match result as u32 {
        0..=2 => 0,
        0x80008093 => PROBE_CONTRACT_ERROR, // InvalidConfigFile
        _ => result,
    }
}

pub fn probe_windows_app_runtime(root: &Path) -> i32 {
    type Initialize = unsafe extern "system" fn(u32, *const u16, u64, u32) -> i32;
    type Shutdown = unsafe extern "system" fn();
    let Some(package) = read_package(root) else {
        return PROBE_CONTRACT_ERROR;
    };
    let library = match Library::open(&root.join(BOOTSTRAP)) {
        Ok(library) => library,
        Err(error) => return library_error(error),
    };
    let (Some(initialize), Some(shutdown)) = (
        library.symbol(c"MddBootstrapInitialize2"),
        library.symbol(c"MddBootstrapShutdown"),
    ) else {
        return PROBE_CONTRACT_ERROR;
    };
    let initialize: Initialize = unsafe { std::mem::transmute(initialize) };
    let shutdown: Shutdown = unsafe { std::mem::transmute(shutdown) };
    let bootstrap = package.windows_app_bootstrap;
    let tag = wide(&bootstrap.version_tag);
    let apartment = unsafe { CoInitializeEx(null(), COINIT_APARTMENTTHREADED as u32) };
    if apartment < 0 {
        return apartment;
    }
    // No SDK debug, installer or download UI options. The version comes from the
    // same restored SDK that generated Settings' managed auto-initializer.
    let result = unsafe {
        let result = initialize(
            bootstrap.release_major_minor,
            tag.as_ptr(),
            bootstrap.minimum_version,
            0,
        );
        if result >= 0 {
            shutdown();
        }
        CoUninitialize();
        result
    };
    if result >= 0 { 0 } else { result }
}
