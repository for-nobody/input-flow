#![windows_subsystem = "windows"]

mod launch;
mod preflight;
mod win32;

use std::env;
use std::io;
use std::path::Path;
use std::process::{Child, Command, ExitStatus, Stdio};
use std::thread;
use std::time::{Duration, Instant};

use inputflow_windows::platform::shell::{SingleInstance, SingleInstanceGuard};

const AGENT: &str = "inputflow-agent.exe";
const SETTINGS: &str = "InputFlow.Settings.exe";
const POLL: Duration = Duration::from_millis(50);

#[derive(Clone, Copy)]
enum Language {
    English,
    Chinese,
}

impl Language {
    fn text<'a>(self, english: &'a str, chinese: &'a str) -> &'a str {
        match self {
            Self::English => english,
            Self::Chinese => chinese,
        }
    }
}

fn main() {
    win32::suppress_system_errors();
    let option = env::args_os().nth(1);
    let option = option.as_deref().and_then(|value| value.to_str());
    let Ok(executable) = env::current_exe() else {
        std::process::exit(1);
    };
    let Some(root) = executable.parent() else {
        std::process::exit(1);
    };
    match option {
        Some("--probe-dotnet") => std::process::exit(preflight::probe_dotnet(root)),
        Some("--probe-windows-app-runtime") => {
            std::process::exit(preflight::probe_windows_app_runtime(root))
        }
        Some("--probe-vc") => std::process::exit(preflight::probe_vc()),
        Some("--probe-agent") => std::process::exit(launch::probe_agent()),
        _ => {}
    }

    let language = win32::language();
    let check_only = option == Some("--check-only");
    let _instance = if check_only {
        None
    } else {
        match SingleInstanceGuard::acquire(r"Local\InputFlow.PortableLauncher.v1") {
            Ok((SingleInstance::AlreadyRunning, _)) => return,
            Ok((SingleInstance::Acquired, guard)) => guard,
            Err(error) => {
                win32::show(
                    language,
                    &format!(
                        "{}\n{error}",
                        language.text(
                            "Could not start the InputFlow launcher.",
                            "无法启动 InputFlow 启动器。",
                        )
                    ),
                );
                std::process::exit(1);
            }
        }
    };
    let issues = preflight::check(&executable, root, language);
    if !issues.is_empty() {
        let message = issues.join("\n");
        if check_only {
            eprintln!("{message}");
        } else {
            win32::show(language, &message);
        }
        std::process::exit(2);
    }
    if check_only {
        return;
    }
    if let Err(error) = launch::start(&executable, root, language) {
        win32::show(language, &error);
        std::process::exit(3);
    }
}

fn quiet_command(executable: &Path, root: &Path) -> Command {
    let mut command = Command::new(executable);
    command
        .current_dir(root)
        .stdin(Stdio::null())
        .stdout(Stdio::null())
        .stderr(Stdio::null())
        .env("DOTNET_DISABLE_GUI_ERRORS", "1")
        .env_remove("MICROSOFT_WINDOWSAPPRUNTIME_BOOTSTRAP_INITIALIZE_SHOWUI");
    command
}

fn bounded_probe(
    executable: &Path,
    root: &Path,
    probe: &str,
    timeout: Duration,
) -> io::Result<i32> {
    let mut child = quiet_command(executable, root).arg(probe).spawn()?;
    let deadline = Instant::now() + timeout;
    loop {
        if let Some(exit) = child.try_wait()? {
            return Ok(exit_code(exit));
        }
        if Instant::now() >= deadline {
            terminate_probe(&mut child);
            return Err(io::Error::from(io::ErrorKind::TimedOut));
        }
        thread::sleep(POLL);
    }
}

fn terminate_probe(child: &mut Child) {
    // Only the launcher's own disposable probes are terminated.
    let _ = child.kill();
}

fn exit_code(exit: ExitStatus) -> i32 {
    exit.code().unwrap_or(1)
}
