# InputFlow User Guide (Windows x64 Portable Package)

**Flow your next input.**

[English](USER_GUIDE.en-US.md) | [简体中文](USER_GUIDE.md)

InputFlow is a local keyboard and mouse combination tool. `inputflow-agent.exe` owns the tray icon,
input hooks, formal configuration, and IPC. `InputFlow.Settings.exe` runs only while you configure the
application. This guide covers the v1.0.0 portable candidate. The formal 24- and 72-hour soak tests remain pending.

## First run

1. Get the candidate ZIP from the maintainer's acceptance location. Published files will appear on
   [GitHub Releases](https://github.com/for-nobody/input-flow/releases). Run
   `Get-FileHash .\InputFlow-1.0.0-win-x64.zip -Algorithm SHA256` and compare it with `SHA256SUMS.txt`.
2. Extract the complete ZIP into a user-writable directory. Keep the application files and resources together.
3. Double-click `InputFlow.exe`. It checks the files and runtimes, starts or reuses the Agent, and opens Settings.
   If it reports a problem, resolve the listed item and run it again.
4. Close Settings when done. The Agent stays in the notification area and can reopen Settings from its tray menu.
   A first run has no sample rules enabled.

The portable package targets native Windows x64 and declares build 17763 as its minimum. The compatible
runtimes and OS versions determine where it can run. The acceptance record identifies the clean environments
tested. Install compatible x64 .NET 10 Desktop Runtime, Windows App Runtime loadable by the Windows App SDK
2.5.1 bootstrap, and Microsoft Visual C++ Redistributable (`VCRUNTIME140.dll`) separately.
The ZIP carries the Settings bootstrap files, app resources, and licenses.
`package-manifest.json` lists the entry points and requirements for this build.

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

## Touchpad Manager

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
scrolling. Unintended clicks and focus changes can still occur. A previous field trial recorded characters
entering the wrong window while typing. Press `F12` to pause the Agent, or turn off Touch Click in the
Manager and apply the change.

When disconnected, Settings labels cached information as last known. Reconnect to review the Agent's current
configuration before applying your draft.
If another client changes the saved configuration, you can reload it, keep your draft, or confirm overwriting the
version just read. If the configuration changes again, Settings keeps your draft and requires a new confirmation.

## Pause, close, and exit

- `F12`: emergency pause or resume.
- The tray menu shows the current state. **Enable Input Rules** and **Enable Touchpad** save independent preferences
  and preserve individual rule and touchpad settings. **Pause All** and **Resume All** keep those preferences.
- Double-click the icon to open Settings. Open Touchpad Manager from the menu when Touchpad is enabled and its controls are available.
  Checkmarks reflect saved preferences. Changes edited in Settings take effect after applying them.
  Check the tooltip or Settings and diagnostics for the reason behind a warning or error.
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

To upgrade, close Settings and exit the old Agent from the tray. Back up and keep `%LOCALAPPDATA%\InputFlow`,
which contains configuration, language preferences, backups, and logs. Extract the whole ZIP to a new
directory and open `InputFlow.exe` there. Review your rules, enabled states, direction settings, and saved
touchpad preferences. If you use autostart, run its enable script from the new directory.

The current Agent reads schemas v1 through v9. It migrates the public v0.9.0 release's v4 rules, keeps
existing touchpad settings, and converts a v7 numpad into the classic layout. Touch Click defaults to off
when absent from the old configuration. The new input-rule master switch defaults to on when upgrading.
Migration occurs in memory and the Agent writes v9 when you apply
changes. When it detects a future schema, it starts in bypass with an empty rule set and refuses to overwrite
the file. To roll back to v0.9.0, exit the new Agent, restore the pre-upgrade v4 backup, and reopen the old
copy. Keep the new configuration separately for later use and update the autostart shortcut if enabled.

To remove InputFlow, close Settings, exit the Agent normally, run `Disable-InputFlow-Autostart.cmd`, and delete
the extracted program directory after confirming that no InputFlow process remains. The per-user data directory
is retained by default. Delete it manually only if you no longer need its configuration or logs.

## Diagnostics and feedback

- Configuration, UI preferences, and logs: `%LOCALAPPDATA%\InputFlow`.
- Default logs do not record each key identity; only explicit `--debug-input` diagnostics record detailed input.
- Open [Report an issue](https://github.com/for-nobody/input-flow/issues) from About when reporting a problem.
  Include the InputFlow version, Windows build, rule type and parameters, reproduction
  steps, whether the target process is elevated, and relevant logs with sensitive data removed.

Known gaps include real multi-monitor/cross-DPI hot-plug testing, some special-key hardware, Narrator voice
availability on other systems, partial `SendInput`, sleep/resume evidence, and 24-hour/72-hour endurance tests.

## License

InputFlow software uses the MIT License. Brand assets © 2026 for-nobody. All rights reserved.
Use is subject to the [InputFlow Brand Policy](../governance/BRAND_POLICY.md).
Settings About opens the ZIP's `LICENSE.txt`, `BRAND_POLICY.md`, `ARTWORKS-LICENSE.txt`, and
`THIRD-PARTY-NOTICES.txt` offline. Upstream license materials are in `Licenses/`.
