# InputFlow User Guide (Windows x64 Portable Package)

[English](USER_GUIDE.en-US.md) | [简体中文](USER_GUIDE.md)

InputFlow is a local keyboard and mouse combination tool. `inputflow-agent.exe` owns the tray icon,
input hooks, formal configuration, and IPC. `InputFlow.Settings.exe` runs only while you configure the
application. The public preview has yet to complete 24-hour or 72-hour endurance tests.

## First run

1. Get the portable ZIP and its `SHA256SUMS.txt`. Verify the supplied checksum with
   `Get-FileHash .\InputFlow-0.9.0-win-x64.zip -Algorithm SHA256`.
2. Extract the complete ZIP into a user-writable directory. Keep the application files and resources together.
3. Double-click `InputFlow.exe`. It checks the files and runtimes, starts or reuses the Agent, and opens Settings.
   If it reports a problem, resolve the listed item and run it again.
4. Close Settings when done. The Agent stays in the notification area and can reopen Settings from its tray menu.
   A first run has no sample rules enabled.

The portable launcher package targets native Windows x64, starting at Windows 10 build 17763 within the
runtimes' supported Windows releases. It requires a compatible .NET 10 Desktop Runtime x64, a Windows App
Runtime x64 compatible with Windows App SDK 2.5.1, and Microsoft Visual C++ Redistributable x64
(`VCRUNTIME140.dll`). The ZIP carries the Settings bootstrap files, app resources and license files.
`package-manifest.json` identifies the entry points and requirements for this build.

The originally published v0.9.0 ZIP uses `inputflow-agent.exe` followed by **Open Settings** from its tray menu.
Its release notes describe that artifact and its bundled runtimes.

## Display language and Narrator

Settings follows the Windows display language by default, with English as the fallback. Under **Settings and
diagnostics > Display language**, you can choose **System default / 跟随系统**, **English**, or **简体中文**.
Close and reopen Settings after changing the selection. The Agent, hooks, and active rules keep running.

Visible labels, status notifications, and UI Automation names are localized. Windows Narrator reads those
labels in the selected UI language; the actual voice depends on language voices installed in Windows. InputFlow
does not install a voice or change the user's Narrator configuration.

## Create a mouse-direction rule

In Settings, create a Mouse Direction rule, then select an activation key, direction, action, and these values:

- Minimum distance in screen pixels, for example 80 px.
- Maximum duration in milliseconds, for example 500 ms.
- Off-axis tolerance in screen pixels, for example 40 px.

After saving, hold the activation key and move the mouse. Pointer movement always passes through. Each hold can
trigger at most once and rearms after release. A failed, released, or timed-out candidate replays the withheld
activation key on a best-effort basis.

## Touchpad Manager (development builds)

1. Select **Touchpad** in the main window. Turn on **Touchpad support (experimental)** and choose **Apply all changes**.
2. After Settings reads back the applied configuration, choose **Open Touchpad Manager**. Use **Overview** to check
   status or open **Touch Click**, **Presentation pointer**, or **Virtual operation panel**. The connected Agent
   determines which pages and layout editors are available.
3. Choose **Save to draft** to confirm a shortcut, pointer preset edit, or canvas edit. The canvas returns to its
   layout in the Manager and updates the preview. **Apply all changes** in either window submits confirmed rules,
   touchpad changes, and other settings together.
4. When closing the Manager or turning off touchpad support, choose to keep each open edit in the draft, discard
   it, or cancel closing. The Agent adopts the changed switch after you apply. Turning support back on makes
   your saved layouts, styles, and bindings available again.

Touch Click is experimental and off by default. When enabled, the Agent synthesizes clicks only if Windows
reports that single-finger tapping is off. A short tap that starts within 100 ms of a physical editing keypress
is discarded, including when the finger lifts later. Windows still handles physical presses, dragging, and
scrolling. Unintended clicks and focus changes can still occur. Press `F12` to pause the Agent, or turn off
Touch Click in the Manager and apply the change.

When disconnected, Settings labels cached information as last known. Reconnect to review the Agent's current
configuration before applying your draft.
If another client changes the saved configuration, you can reload it, keep your draft, or confirm overwriting the
version just read. If the configuration changes again, Settings keeps your draft and requires a new confirmation.

## Pause, close, and exit

- `F12`: emergency pause or resume.
- Tray menu: shows authoritative state and can pause, resume, open Settings, or exit the Agent.
- Closing Settings: closes only the Settings process; the Agent and rules continue running.
- **Exit InputFlow**: performs a normal Agent shutdown and allows up to two seconds for releases of consumed keys.
- Force-ending the process cannot guarantee recovery of historical input that was already withheld.

Output is affected by target integrity (UIPI), focus, and current modifier state. A non-elevated Agent cannot
guarantee injection into an elevated window.

## Optional sign-in autostart

Autostart is disabled by default. It starts only the current user's Agent, not Settings, and creates neither a
service nor a scheduled task.

- Enable: run `Enable-InputFlow-Autostart.cmd`.
- Inspect: run `Get-InputFlow-Autostart-Status.cmd`.
- Disable: run `Disable-InputFlow-Autostart.cmd`.

The scripts manage one `InputFlow Agent.lnk` in the current user's Startup folder. If you move or upgrade the
program directory, run the enable script from the new directory to update the shortcut target.

## Upgrade and remove

To upgrade, close Settings, exit the old Agent from the tray, extract the new zip to a new directory, and start
the new Agent. Keep `%LOCALAPPDATA%\InputFlow` to retain rules, UI language preference, limited backups, and local
logs. Re-enable autostart from the new directory if you use it. Schema v4 contains mouse-direction rules; do not
open and save a v4 configuration with an older Agent or Settings build.

To remove InputFlow, close Settings, exit the Agent normally, run `Disable-InputFlow-Autostart.cmd`, and delete
the extracted program directory after confirming that no InputFlow process remains. The per-user data directory
is retained by default. Delete it manually only if you no longer need its configuration or logs.

## Diagnostics and feedback

- Configuration, UI preferences, and logs: `%LOCALAPPDATA%\InputFlow`.
- Default logs do not record each key identity; only explicit `--debug-input` diagnostics record detailed input.
- When reporting a problem, include the InputFlow version, Windows build, rule type and parameters, reproduction
  steps, whether the target process is elevated, and relevant logs with sensitive data removed.

Known gaps include real multi-monitor/cross-DPI hot-plug testing, some special-key hardware, Narrator voice
availability on other systems, partial `SendInput`, sleep/resume evidence, and 24-hour/72-hour endurance tests.

## License

InputFlow uses the MIT License. See `LICENSE.txt` in the package. Third-party notices and full license materials
are in `THIRD-PARTY-NOTICES.txt` and `Licenses/`.
