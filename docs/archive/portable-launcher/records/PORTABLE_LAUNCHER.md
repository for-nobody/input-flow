# InputFlow · 便携包启动器执行记录

> 文档类型：历史执行记录
>
> 开工日期：2026-12-03（Australia/Brisbane）
>
> 结项：2026-12-03 经维护者确认归档
>
> 任务：[PORTABLE_LAUNCHER](../tasks/PORTABLE_LAUNCHER.md)

## 执行基线

- `main`，HEAD `958c5e4`。开工时唯一未跟踪文件为维护者提供的任务卡。
- InputFlow 是 Windows 全局键鼠组合与时序规则引擎。路线由 M1～M6 输入探针、抑制与回放、匹配及可靠性加固，走到 M7 的 Rust/Win32 Agent、版本化 IPC 和 C#／WinUI Settings，再到 M8 鼠标方向规则与 v0.9.0 公开预览。
- 首版后的触控板 Stage 1～6 加入实验性 Touch Click、演示激光笔与可配置虚拟面板。迁移和防误触已结项，Schema v8 为开发基线。C02 的第四版跨窗口错投保持 FAIL，G-POST 长测仍延期。
- ADR-009 记录的是已发布首版的双自包含 ZIP。本轮按当前任务改造新候选。登录自启动仍直接运行后台 Agent，配置和日志沿用 `%LOCALAPPDATA%\InputFlow`。

## 取舍

- 启动器使用原生 Rust／Win32，Release 启动器静态链接 MSVC CRT。Agent 仍从系统加载所需的 x64 `VCRUNTIME140.dll`。
- .NET 检查使用 apphost 同一工具包的 `nethost.dll` 定位 x64 hostfxr，再用实际 Settings runtimeconfig 解析框架。Windows App Runtime 检查使用同一 SDK 的 Bootstrap、发行标记与最低包版本，传入无附加 UI 的选项。两个探测在有时限的子进程中执行。[.NET 托管 API](https://github.com/dotnet/runtime/blob/v10.0.0/src/native/corehost/hostfxr.h) · [Windows App SDK Bootstrap](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/use-windows-app-sdk-run-time)
- 便携发布单独使用 WinUI、Interactive Experiences 和 Runtime 组件，版本对照 2.5.1 聚合包。设置程序继续使用 SDK 自动引导。发布目录保留项目 PRI 中内嵌的 XBF 和由文件路径引用的图标等资源。
- 启动路径复用 Agent 的会话互斥体、协议和 Settings 的窗口恢复及任务栏闪烁。Agent 的协议版本、Schema、产品版本与启动器能力标记共同决定兼容性，避免将同为 0.9.0 的历史构建识别为该候选。
- 最低 build 保留仓库声明的 17763，检查原生 x64。依赖的系统支持范围以 Microsoft 的受支持版本为准。[.NET Windows 支持](https://learn.microsoft.com/en-us/dotnet/core/install/windows#supported-versions) · [Windows App SDK Windows 支持](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/support)

## 构建与候选

- Windows 11 26H2 x64，build `26300.9974`。Rust `1.98.1` MSVC x64、.NET SDK `10.0.404`、MSVC Build Tools 18 系列。系统 x64 .NET Desktop Runtime 为 `10.0.15` 和 `11.0.0`。普通用户注册了 Windows App Runtime `2.6.5.0`、`2.7.0.0` x64，隔离账户的 Bootstrap 找不到兼容注册。System32 的 x64 `VCRUNTIME140.dll` 为 `14.52.37029.0`。
- 完整构建使用 `scripts\package-release.ps1 -SkipRestore -OutputRoot target\portable-launcher-final`，退出 0。Rust 格式、workspace 测试、严格 Clippy、Release Agent／Launcher、WinUI Debug／Release、C# 协议 7 项与 Settings Core 25 项均通过。随后执行 `scripts\package-release.ps1 -SkipBuild -SkipRestore -Force -OutputRoot target\portable-launcher-delivery`，将入口置于 ZIP 直接根目录，退出 0。开发版四次和交付版两次英中资源 smoke 均通过。
- 直接核对 MSBuild 属性。Debug 显式 `Platform=x64` 仍为 `WindowsAppSDKSelfContained=true`，单独选择 `win-x64` 发布 profile 则使用 `obj\portable\` 及共享运行时。PE imports 核对确认启动器只依赖 Windows 系统模块，Agent 使用 `VCRUNTIME140.dll`。
- 交付 ZIP 为 `target/portable-launcher-delivery/InputFlow-0.9.0-win-x64.zip`。ZIP 为 **12,101,525 bytes**，解压文件共 **45,404,558 bytes**。SHA-256 与同目录的 `SHA256SUMS.txt` 一致。

```text
76BF54C94E644313EA8BEE97E0ECC1FCD191CE9E5A2DD9D88DF8CC936590D2D1  InputFlow-0.9.0-win-x64.zip
62A24CC736214D5F4A92DBA5F921A7DE68D0B86F9DDAF9B448B3B889F07D3765  InputFlow.exe
9A807EB9AEA90579E52D0299B998AC264C7D730AD660B145CA6A4D99038A1E74  inputflow-agent.exe
386582ACADC09A41795AB97D9D58422FF27D423DB19F578824CAE9938C3EE205  InputFlow.Settings.exe
4D2B5297B61815354D9F5D6D4C774D262A8E51DB5DEFE7816819A391212260E0  InputFlow.Settings.dll
```

包清单标记 `worktree_dirty=true`，基线 HEAD 为 `958c5e4`。已发布的 v0.9.0 附件对应首版归档记录。

## 交付包验收

本地脚本试次使用上面的 ZIP。以 PowerShell 一次发起启动请求模拟双击，按实际窗口、进程和 IPC 取证。
解压目录包含空格与中文，启动时工作目录为仓库根目录。普通用户桌面用隔离的 `LOCALAPPDATA`
和仓库的空规则 Schema v3 fixture。故障试次只改动各自的解压副本或进程环境。

维护者在干净 Windows 11 上直接运行带启动器的 x64 便携版。反馈未提供 Windows build、
.NET 10 的具体版本、ZIP 校验和，以及 Windows App Runtime 与 VC++ 组件的版本和来源。

| ID | 状态 | 实际结果 |
|---|---|---|
| L01 · 干净 Windows 11 首次启动 | PASS | 启动器提示缺少 .NET。维护者仅安装 .NET 10 后再次启动，InputFlow 正常运行。该次启动所需的 Windows App Runtime 与 VC++ 组件在该环境中已可用。 |
| L01 · 隔离缺项 | PASS | 空的 `DOTNET_ROOT_X64` 触发真实宿主找不到运行时（`0x80008083`）。隔离账户没有兼容的 Windows App Runtime 注册，原生 Bootstrap 返回 `0x80670016`。弹窗只报告实际问题，只有「确定」，Agent 和 Settings 均未启动。 |
| L01 · 其他单项缺失 | NOT TESTED | 干净系统单独缺少 Windows App Runtime 或 VC++ 的试次未执行。 |
| L02 | BLOCKED | 以本机 x86 hostfxr 验证架构异常。私有 x64 .NET 11 宿主和框架元数据触发 `0x80008096`。在缺少 Windows App Runtime 的隔离账户叠加空 .NET 根目录，单一弹窗列出两项。Windows App Runtime 和 VC++ 仅装错误版本／架构的干净系统场景待补。 |
| L03 | PASS | 缺失 `InputFlow.Settings.pri` 时具体列出缺件。完整解压冷启动，Agent PID 23992、Settings PID 20012。IPC 返回 `ready`，Settings 的 UI Automation 状态显示 `phase=ready`，包路径和当前工作目录不同。 |
| L04 | PASS | 两次同时启动只有一个 Agent 和一个注册的 Settings 主窗。最小化后恢复同一 HWND，并成功获得前台。关闭后再打开仍复用 Agent PID 23992。托盘与启动器并发打开也只有一个主窗。Windows 拒绝前置时的闪烁分支本轮未触发。 |
| L05 | PASS | 损坏测试副本的 Agent 或 Settings EXE 分别显示对应的启动失败。占用 Agent 互斥体但不提供 IPC 时约 12 秒报告就绪超时。已发布的 v0.9.0 Agent 触发实例冲突且继续运行到自己的正常退出。解除故障再启动成功，健康 Agent 和预置配置的 SHA-256 保持不变。 |
| L06 | PASS | 关闭 Settings 后 Agent 继续运行。向自有托盘窗口发出双击回调，Settings 重开并连上相同 Agent。利用 Windows 无障碍接口选择托盘菜单的 `Exit InputFlow`，Agent 退出 0，日志确认 Hook 与后台线程正常收尾。 |
| L07 | PASS | ZIP 共 96 个文件，`InputFlow.exe` 在直接根目录。核对 x64、原生／托管引导、PRI 内六个 XBF、文件资源、双语用户说明与许可证。完整运行时、运行时安装程序和私有运行库均未入包。交付版 en-US／zh-CN 冒烟均退出 0。 |

证据存放在 `target/portable-launcher-delivery/`。

- `verification-6e25341c/results.json` 与同目录 `localappdata/InputFlow/agent.log` 记录普通用户桌面结果。
- `verification-91a6ebac/results.json` 记录隔离账户的双项弹窗和单一按钮。
- `dependency-test-8a92dd93/results.json` 记录隔离账户的真实 Bootstrap 与 .NET 宿主退出码。

维护者确认归档便携启动器任务，L01／L02 的覆盖范围按上表保留。触控板及普通规则回归接续
[触控板联合验收](../../v1.0.0-release/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)，C02 跨窗口错投维持 FAIL。
