use std::env;
use std::fs;
use std::io;
use std::path::{Path, PathBuf};
use std::process::{Command, ExitStatus};

pub fn embed(binary: &str, filename: &str, description: &str, manifest: &str) {
    println!("cargo:rerun-if-changed={manifest}");
    println!("cargo:rerun-if-changed=../windows-version-resource.rs");
    if env::var("CARGO_CFG_TARGET_OS").as_deref() != Ok("windows") {
        return;
    }

    let version = env::var("CARGO_PKG_VERSION").expect("Cargo package version");
    let numbers = format!(
        "{},{},{},0",
        env::var("CARGO_PKG_VERSION_MAJOR").unwrap(),
        env::var("CARGO_PKG_VERSION_MINOR").unwrap(),
        env::var("CARGO_PKG_VERSION_PATCH").unwrap(),
    );
    let output = PathBuf::from(env::var_os("OUT_DIR").expect("Cargo output directory"));
    let source = output.join("version.rc");
    let resource = output.join("version.res");
    let assets = PathBuf::from(env::var_os("CARGO_MANIFEST_DIR").unwrap())
        .join("../settings-winui/InputFlow.Settings/Assets");
    let icon_resource = |id: u32, file: &str| {
        let path = assets.join(file);
        println!("cargo:rerun-if-changed={}", path.display());
        assert!(
            path.is_file(),
            "Missing official InputFlow icon: {}",
            path.display()
        );
        format!(
            "{id} ICON \"{}\"\n",
            path.to_string_lossy().replace('\\', "/")
        )
    };
    let mut icons = icon_resource(101, "AppIcon.ico");
    if binary == "inputflow-agent" {
        for (theme_index, theme) in ["dark", "light"].into_iter().enumerate() {
            for (state_index, state) in [
                "rules-active",
                "touchpad-active",
                "all-active",
                "paused",
                "warning",
                "error",
            ]
            .into_iter()
            .enumerate()
            {
                let id = 201 + (theme_index * 6 + state_index) as u32;
                icons.push_str(&icon_resource(id, &format!("Status/{theme}-{state}.ico")));
            }
        }
    }
    fs::write(
        &source,
        format!(
            r#"#pragma code_page(65001)
1 VERSIONINFO
FILEVERSION {numbers}
PRODUCTVERSION {numbers}
FILEFLAGSMASK 0x3fL
FILEOS 0x40004L
FILETYPE 0x1L
BEGIN
    BLOCK "StringFileInfo"
    BEGIN
        BLOCK "040904B0"
        BEGIN
            VALUE "CompanyName", "for-nobody"
            VALUE "FileDescription", "{description}"
            VALUE "FileVersion", "{version}.0"
            VALUE "LegalCopyright", "Copyright (c) 2026 for-nobody"
            VALUE "OriginalFilename", "{filename}"
            VALUE "ProductName", "InputFlow"
            VALUE "ProductVersion", "{version}"
        END
    END
    BLOCK "VarFileInfo"
    BEGIN
        VALUE "Translation", 0x0409, 1200
    END
END
{icons}
"#
        ),
    )
    .expect("write Windows version resource");
    let status = match compile(Path::new("rc.exe"), &source, &resource) {
        Err(error) if error.kind() == io::ErrorKind::NotFound => {
            let rc = windows_sdk_rc()
                .expect("Windows SDK rc.exe is required; open an MSVC developer shell");
            compile(&rc, &source, &resource)
        }
        other => other,
    }
    .expect("run Windows SDK resource compiler");
    assert!(
        status.success(),
        "failed to compile Windows version resource: {status}"
    );

    let manifest = PathBuf::from(env::var_os("CARGO_MANIFEST_DIR").unwrap()).join(manifest);
    println!("cargo:rustc-link-arg-bin={binary}=/MANIFEST:EMBED");
    println!(
        "cargo:rustc-link-arg-bin={binary}=/MANIFESTINPUT:{}",
        manifest.display()
    );
    println!("cargo:rustc-link-arg-bin={binary}={}", resource.display());
}

fn compile(rc: &Path, source: &Path, output: &Path) -> io::Result<ExitStatus> {
    Command::new(rc)
        .arg("/nologo")
        .arg("/fo")
        .arg(output)
        .arg(source)
        .status()
}

fn windows_sdk_rc() -> Option<PathBuf> {
    let kits = PathBuf::from(env::var_os("ProgramFiles(x86)")?).join("Windows Kits/10/bin");
    fs::read_dir(kits)
        .ok()?
        .filter_map(Result::ok)
        .map(|entry| entry.path().join("x64/rc.exe"))
        .filter(|path| path.is_file())
        .max()
}
