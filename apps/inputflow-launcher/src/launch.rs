use std::fs::{File, OpenOptions};
use std::os::windows::fs::OpenOptionsExt;
use std::path::Path;
use std::thread;
use std::time::{Duration, Instant};

use inputflow_config::SCHEMA_VERSION;
use inputflow_protocol::{
    HandshakeResult, PORTABLE_LAUNCHER_CAPABILITY, PROTOCOL_VERSION, RequestEnvelope, ResponseBody,
    ResponseEnvelope, read_json_frame, write_json_frame,
};
use inputflow_windows::platform::pipe::default_pipe_name;
use inputflow_windows::platform::shell::{AGENT_INSTANCE_NAME, allow_settings_foreground};
use windows_sys::Win32::Storage::FileSystem::SECURITY_IDENTIFICATION;

use crate::win32;
use crate::{AGENT, Language, POLL, SETTINGS, exit_code, quiet_command, terminate_probe};

const AGENT_CONFLICT: i32 = 10;

pub fn start(executable: &Path, root: &Path, language: Language) -> Result<(), String> {
    let agent_start = language.text("Could not start Agent.", "无法启动 Agent。");
    let agent_wait = language.text(
        "Could not verify Agent IPC readiness.",
        "无法确认 Agent IPC 已就绪。",
    );
    let settings_start = language.text("Could not open Settings.", "无法打开设置。");

    let existing = win32::mutex_exists(AGENT_INSTANCE_NAME)
        .map_err(|error| format!("{agent_wait}\n{error}"))?;
    let mut agent = if existing {
        None
    } else {
        Some(
            quiet_command(&root.join(AGENT), root)
                .arg("--launcher-start")
                .spawn()
                .map_err(|error| format!("{agent_start}\n{error}"))?,
        )
    };
    let mut probe = quiet_command(executable, root)
        .arg("--probe-agent")
        .spawn()
        .map_err(|error| format!("{agent_wait}\n{error}"))?;
    let deadline = Instant::now() + Duration::from_secs(12);
    loop {
        if let Some(child) = &mut agent {
            match child.try_wait() {
                Ok(Some(exit)) if exit_code(exit) == 4 => agent = None,
                Ok(Some(exit)) => {
                    terminate_probe(&mut probe);
                    return Err(format!("{agent_start}\n{exit}"));
                }
                Err(error) => {
                    terminate_probe(&mut probe);
                    return Err(format!("{agent_wait}\n{error}"));
                }
                Ok(None) => {}
            }
        }
        match probe.try_wait() {
            Ok(Some(exit)) => match exit_code(exit) {
                0 => break,
                AGENT_CONFLICT => return Err(language.text(
                    "An incompatible InputFlow Agent is running. Exit it from its tray menu and try again.",
                    "正在运行的 InputFlow Agent 与此便携包不兼容。请从托盘菜单退出旧实例后重试。",
                ).to_owned()),
                _ => return Err(format!("{agent_wait}\n{exit}")),
            },
            Ok(None) => {}
            Err(error) => {
                terminate_probe(&mut probe);
                return Err(format!("{agent_wait}\n{error}"));
            }
        }
        if Instant::now() >= deadline {
            terminate_probe(&mut probe);
            return Err(language
                .text(
                    "Timed out waiting for Agent IPC to become ready.",
                    "等待 Agent IPC 就绪超时。",
                )
                .to_owned());
        }
        thread::sleep(POLL);
    }

    let mut settings = quiet_command(&root.join(SETTINGS), root)
        .env_remove("INPUTFLOW_LOCALIZATION_SMOKE")
        .spawn()
        .map_err(|error| format!("{settings_start}\n{error}"))?;
    let pid = settings.id();
    allow_settings_foreground(pid);
    let deadline = Instant::now() + Duration::from_secs(12);
    loop {
        if let Some(exit) = settings
            .try_wait()
            .map_err(|error| format!("{settings_start}\n{error}"))?
        {
            return match exit_code(exit) {
                // Settings restored/activated its existing main window, or asked
                // Windows to flash the taskbar when foreground permission was denied.
                0 | 11 => Ok(()),
                10 => Err(language
                    .text(
                        "Settings could not find its existing window. Try opening Settings again.",
                        "设置无法找到已有窗口。请重新打开设置。",
                    )
                    .to_owned()),
                _ => Err(format!("{settings_start}\n{exit}")),
            };
        }
        if win32::settings_window_exists(pid) {
            return Ok(());
        }
        if Instant::now() >= deadline {
            return Err(language
                .text(
                    "Timed out waiting for the Settings window.",
                    "等待设置窗口启动超时。",
                )
                .to_owned());
        }
        thread::sleep(POLL);
    }
}

pub fn probe_agent() -> i32 {
    let Ok(name) = default_pipe_name() else {
        return 1;
    };
    let pipe_path = format!(r"\\.\pipe\{name}");
    // The parent enforces a wall-clock deadline even if pipe I/O stops responding.
    loop {
        if let Ok(mut pipe) = OpenOptions::new()
            .read(true)
            .write(true)
            .security_qos_flags(SECURITY_IDENTIFICATION)
            .open(&pipe_path)
            && let Ok(Some(code)) = check_agent(&mut pipe)
        {
            return code;
        }
        thread::sleep(POLL);
    }
}

fn check_agent(pipe: &mut File) -> Result<Option<i32>, inputflow_protocol::CodecError> {
    let handshake = request(
        pipe,
        "handshake",
        serde_json::json!({
            "client_name": "InputFlow launcher",
            "client_version": env!("CARGO_PKG_VERSION"),
        }),
    )?;
    let Some(handshake) = handshake else {
        return Ok(None);
    };
    if handshake.protocol_version != PROTOCOL_VERSION {
        return Ok(Some(AGENT_CONFLICT));
    }
    let handshake = match handshake.body {
        ResponseBody::Success { result } => serde_json::from_value::<HandshakeResult>(result).ok(),
        ResponseBody::Error { error } if error.code == "unsupported_protocol" => {
            return Ok(Some(AGENT_CONFLICT));
        }
        ResponseBody::Error { .. } => return Ok(None),
    };
    if !handshake.is_some_and(|handshake| {
        handshake.server_name == "inputflow-agent"
            && handshake.server_version == env!("CARGO_PKG_VERSION")
            && handshake.protocol_version == PROTOCOL_VERSION
            && handshake.schema_version == SCHEMA_VERSION
            && handshake
                .capabilities
                .iter()
                .any(|capability| capability == PORTABLE_LAUNCHER_CAPABILITY)
    }) {
        return Ok(Some(AGENT_CONFLICT));
    }
    let status = request(pipe, "get_status", serde_json::json!({}))?;
    Ok(status.and_then(|response| match response.body {
        ResponseBody::Success { result }
            if result.get("phase").and_then(serde_json::Value::as_str) == Some("ready") =>
        {
            Some(0)
        }
        _ => None,
    }))
}

fn request(
    pipe: &mut File,
    method: &str,
    params: serde_json::Value,
) -> Result<Option<ResponseEnvelope>, inputflow_protocol::CodecError> {
    let request_id = format!("launcher-{method}");
    write_json_frame(
        pipe,
        &RequestEnvelope {
            protocol_version: PROTOCOL_VERSION,
            request_id: request_id.clone(),
            method: method.to_owned(),
            params,
        },
    )?;
    Ok(read_json_frame::<_, ResponseEnvelope>(pipe)?
        .filter(|response| response.request_id == request_id))
}
