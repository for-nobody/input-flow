# InputFlow

<img src="artworks/brand/logo-symbol.svg" alt="InputFlow brand symbol" width="72">

**Flow your next input.**

[English](README.md) | [简体中文](README.zh-CN.md)

InputFlow is a Windows-wide keyboard and mouse combination engine. It withholds only input that may form an
enabled rule. A matching rule consumes that input and sends its action; a failed or timed-out candidate replays
the withheld input in order on a best-effort basis.

## Current status

InputFlow v0.9.0 is available as a public GitHub Pre-release. The final RC-01 build passed the bilingual WinUI
Settings, UI Automation, Narrator, layout, configuration, and physical-input smoke checks. The published ZIP's
SHA-256 was verified after download. See the [v0.9.0 release](https://github.com/for-nobody/input-flow/releases/tag/v0.9.0).

The `v1.0.0` portable package is available for Windows x64. It includes same-key double taps,
a presentation pointer, a virtual touchpad panel, a dedicated Touchpad Manager, and the brand artwork
and native tray controls. The [brand and tray archive](docs/archive/artworks/README.md) records the completed work and untested coverage.
Touch Click is experimental and off by default. When enabled, unintended clicks or focus changes can
still occur. Formal soak testing remains pending. [Download v1.0.0](https://github.com/for-nobody/input-flow/releases/tag/v1.0.0) · [v1.0.0 notes](docs/releases/V1.0.0.md) ·
[Current status](docs/status/CURRENT_STATUS.md) ·
[v1.0.0 acceptance archive](docs/archive/v1.0.0-release/README.md) · [Touchpad archive](docs/archive/touchpad/README.md)

## Architecture and safety boundaries

- `inputflow-agent.exe` is the only owner of hooks, tray state, the rule runtime, formal configuration, and IPC.
- `InputFlow.Settings.exe` is an on-demand C# + WinUI 3 application. Closing its last window exits Settings only.
- Settings never installs hooks or directly writes formal configuration. The Agent validates, atomically saves,
  and hot-applies changes.
- The Agent does not load .NET, WinUI, WebView, or JavaScript runtimes.
- The hook hot path performs no UI, disk or network I/O, unbounded allocation, unbounded queueing, or UI waits.
- `F12` is reserved as the emergency bypass and cannot be swallowed by input capture.
- Settings and the Agent use native Windows interfaces. The portable package includes WebView2
  loader and projection files supplied by the Windows App SDK dependency graph.

## Implemented features

- Key chords, key plus mouse button, holds, hold plus mouse button, same-key double taps, and
  keyboard-activated mouse directions.
- Logical and physical key identities, named keys, scan-code replay, and layout-aware display names.
- Key-chord actions, persistent rule enablement, validation, atomic save, recovery, and runtime replacement.
- Rust/Win32 resident Agent with tray controls, single instance handling, and Explorer tray recovery.
- Versioned, bounded Windows Named Pipe IPC protected for the current user.
- WinUI rule editing, input capture, connection coordination, diagnostics, and accessible labels/status regions.
- The Agent reads schemas v1 through v9 and saves Schema v9, with multiple touchpad layouts, custom
  regions, and a separate input-rule master switch. Normal pointer movement passes through direction matching.
- The tray icon shows six states. The native menu uses a read-only status label and offers independent switches,
  Settings, Touchpad Manager, and Pause All. The Rules page's pause and resume control shares the tray's input-rule preference.

## Run the Windows x64 portable package

The `InputFlow-1.0.0-win-x64.zip` candidate uses shared x64 .NET 10 Desktop Runtime, Windows App Runtime
compatible with the Windows App SDK 2.5.1 bootstrap, and Microsoft Visual C++ Redistributable.

1. Verify the downloaded zip against the accompanying `SHA256SUMS.txt`.
2. Extract the complete archive into a user-writable directory; keep all DLL, PRI, documentation, and license files.
3. Double-click `InputFlow.exe`.
4. Use `F12` to pause or resume immediately. Exit the Agent normally from its tray menu.

For the published `v0.9.0` preview, start `inputflow-agent.exe` and open Settings from the tray.
See the guides for support coverage, upgrading, autostart, and removal.
[v1.0.0 user guide](docs/guides/USER_GUIDE.en-US.md) · [v0.9.0 notes](docs/releases/V0.9.0.md)

## Display language and accessibility

Settings follows the Windows display language by default and falls back to English when no supported resource
matches. Under **Settings and diagnostics > Display language**, select **System default / 跟随系统**,
**English**, or **简体中文**, then close and reopen Settings. The Agent and active rules keep running.

Visible text, dynamic notifications, and UI Automation names are localized in `en-US` and `zh-CN`. Narrator
reads the selected language's labels; voice selection depends on language voices installed in Windows. InputFlow
does not install voices or modify system Narrator settings.

## Build and test

Prerequisites and exact toolchain details are in the [Windows build guide](docs/guides/BUILD_WINDOWS.md).

If the isolated InputFlow toolchain has been set up for this checkout, run the launcher from PowerShell. It opens
a shell at the repository root with the project's Rust and .NET tools available for that session.

```powershell
& "$env:LOCALAPPDATA\InputFlow.DevTools\Open-InputFlowDev.cmd"
```

Use `--verify` to run the complete Windows build and tests directly. This mode runs Rust tests serially because
some configuration tests share a temporary file.

```powershell
& "$env:LOCALAPPDATA\InputFlow.DevTools\Open-InputFlowDev.cmd" --verify
```

With the required tools active, you can also run these commands from the repository root.

```powershell
cargo fmt --all -- --check
cargo test --workspace
cargo clippy --workspace --all-targets -- -D warnings
cargo build -p inputflow-agent --release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-windows.ps1
```

The complete script validates Rust, the protocol and Settings Core runners, WinUI Debug/Release builds, resource
key parity, and English/Chinese runtime resource loading. Release packaging is performed separately by
`scripts/package-release.ps1` and requires a clean fixed commit for an RC artifact.

## Known limitations

- Real cross-monitor, cross-DPI, and hot-plug behavior has not been verified on representative hardware.
- `SendInput` is affected by UIPI, focus, and modifier state; perfect replay into every target is not guaranteed.
- Force-ending the Agent cannot guarantee recovery of historical input already withheld.
- Some special-key hardware, partial `SendInput`, sleep/resume, and Narrator voice availability on other systems
  remain environment-dependent or not fully tested.
- The public preview does not claim 24-hour or 72-hour endurance evidence.
- Fn, arbitrary three-key chords, per-application rules, and URL/program/folder actions are not implemented.

## Documentation and contribution

- [Documentation index](docs/README.md)
- [Current status](docs/status/CURRENT_STATUS.md)
- [Post-release soak plan](docs/planning/POST_RELEASE_SOAK.md)
- [v0.9.0 release notes](docs/releases/V0.9.0.md)
- [Archived first-release record](docs/archive/first-release/FIRST_RELEASE_RC_EXECUTION.md)
- [Windows build guide](docs/guides/BUILD_WINDOWS.md)

Report suspected vulnerabilities privately using the [security policy](SECURITY.md).

When filing an issue, include the InputFlow version, Windows build, rule type and parameters, reproduction steps,
target elevation state, and relevant logs with sensitive data removed. Do not upload private configurations or
complete input traces.

## License

Copyright (c) 2026 for-nobody.

InputFlow software is licensed under the [MIT License](LICENSE). The official graphics are covered by the
[artwork notice](artworks/LICENSE.txt) and [InputFlow Brand Policy](docs/governance/BRAND_POLICY.md).
Bundled third-party components keep their own terms. Portable ZIPs include the applicable notices and licenses.
