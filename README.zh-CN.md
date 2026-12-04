# InputFlow

<img src="artworks/brand/logo-symbol.svg" alt="InputFlow 品牌标识" width="72">

**Flow your next input.**

[English](README.md) | [简体中文](README.zh-CN.md)

InputFlow 是 Windows 全局键盘与鼠标输入组合引擎。它只暂扣可能构成已启用规则的事件；命中后消费输入
并发送动作，失败或超时则按序尽力回放。

## 当前状态

InputFlow v0.9.0 已作为公开 GitHub Pre-release 发布。最终 RC-01 构建通过了双语 WinUI Settings、
UI Automation、Narrator、缩放、配置和物理输入 smoke，公开下载的 ZIP 已复核 SHA-256。
参见 [v0.9.0 Release](https://github.com/for-nobody/input-flow/releases/tag/v0.9.0)。

`v1.0.0` Windows x64 便携版已正式发布，包含同键双击、演示激光笔、虚拟操作面板、独立触控板管理器、品牌资源和原生托盘。
[品牌与原生托盘归档](docs/archive/artworks/README.md)记录了已完成的工作与未测试的范围。
触控点击是默认关闭的实验功能，手动启用后仍可能意外点击或改变焦点。正式长测尚未执行。
[下载 v1.0.0](https://github.com/for-nobody/input-flow/releases/tag/v1.0.0) · [v1.0.0 发行说明](docs/releases/V1.0.0.md) · [当前状态](docs/status/CURRENT_STATUS.md) ·
[v1.0.0 验收归档](docs/archive/v1.0.0-release/README.md) ·
[触控板归档](docs/archive/touchpad/README.md)

## 架构与安全边界

- `inputflow-agent.exe` 是唯一的 Hook、托盘、规则运行时、正式配置和 IPC 服务所有者。
- `InputFlow.Settings.exe` 是按需启动的 C# + WinUI 3 设置程序；关闭最后一个窗口只退出 Settings。
- Settings 不安装 Hook、不直接写正式配置；Agent 负责验证、原子保存和热应用。
- Agent 不加载 .NET、WinUI、WebView 或 JavaScript 运行时。
- Hook 热路径不执行 UI、磁盘、网络、无界分配、无界队列或等待 UI。
- `F12` 保留为紧急旁路；输入录制不能吞掉它。
- Settings 和 Agent 使用 Windows 原生界面，便携包包含 Windows App SDK 依赖提供的 WebView2 加载器和投影文件。

## 已实现能力

- 按键组合、键加鼠标、长按、长按加鼠标、同键双击和键盘激活的鼠标四方向触发器。
- logical／physical 键身份、完整具名键、scan-code 回放和布局相关显示名。
- 键盘组合动作、持久化规则启停、配置验证、原子保存、恢复和运行时热替换。
- Rust/Win32 常驻 Agent、托盘、单实例和 Explorer 托盘恢复。
- 版本化、有限帧、当前用户 ACL 的 Windows Named Pipe。
- WinUI 规则编辑、录制、连接协调、诊断和可访问性支持。
- Agent 读取 Schema v1～v9，保存为 Schema v9，支持多套触控板布局、自定义区域及独立的普通规则总开关。
  鼠标方向规则始终放行指针移动。
- 通知区图标支持六种状态。原生托盘菜单以只读文字显示状态，提供两个独立总开关、设置、触控板管理器与全局暂停入口。规则页的暂停／恢复输入规则与托盘规则总开关同步。

## 运行 Windows x64 便携包

`InputFlow-1.0.0-win-x64.zip` 候选使用系统共享的 x64 .NET 10 Desktop Runtime、
与 Windows App SDK 2.5.1 Bootstrap 兼容的 Windows App Runtime，以及 Microsoft Visual C++ Redistributable。

1. 使用随附的 `SHA256SUMS.txt` 核对 zip。
2. 将完整压缩包解压到普通用户可写目录，保留所有 DLL、PRI、说明和许可文件。
3. 双击 `InputFlow.exe`。
4. 使用 `F12` 紧急暂停或恢复；需要退出时从托盘正常退出 Agent。

已公开的 `v0.9.0` 测试版通过 `inputflow-agent.exe` 启动，再从托盘打开 Settings。
支持范围、升级、自启动和移除步骤见对应指南。
[v1.0.0 用户指南](docs/guides/USER_GUIDE.md) · [v0.9.0 说明](docs/releases/V0.9.0.md)

## 显示语言与辅助功能

Settings 默认跟随 Windows 显示语言，无匹配时回退英语。可在 **设置与诊断 > 显示语言** 选择
**System default / 跟随系统**、**English** 或 **简体中文**，然后关闭并重新打开 Settings。Agent 与
当前规则会继续运行。

`en-US` 与 `zh-CN` 的可见文本、动态通知和 UI Automation 名称均本地化。Narrator 会读取所选界面
语言的标签；实际音色取决于 Windows 已安装的语言语音。InputFlow 不安装语音，也不修改系统 Narrator 设置。

## 构建与测试

工具链和准确前置条件见 [Windows 构建指南](docs/guides/BUILD_WINDOWS.md)。

如果当前工作副本已配置 InputFlow 独立工具链，在 PowerShell 中运行以下命令。启动器会打开一个位于仓库根目录的
PowerShell 会话，并在该会话中启用本项目的 Rust 和 .NET 工具。

```powershell
& "$env:LOCALAPPDATA\InputFlow.DevTools\Open-InputFlowDev.cmd"
```

添加 `--verify` 可直接运行完整的 Windows 构建与测试。部分配置测试共用临时文件，此模式会串行运行 Rust 测试。

```powershell
& "$env:LOCALAPPDATA\InputFlow.DevTools\Open-InputFlowDev.cmd" --verify
```

工具链启用后，也可以在仓库根目录运行以下命令。

```powershell
cargo fmt --all -- --check
cargo test --workspace
cargo clippy --workspace --all-targets -- -D warnings
cargo build -p inputflow-agent --release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\build-windows.ps1
```

完整脚本验证 Rust、协议与 Settings Core runners、WinUI Debug／Release 构建、资源键一致性，以及英语／
中文运行时资源装载。`scripts/package-release.ps1` 负责单独打包；RC 产物必须来自固定的干净提交。

## 已知限制

- 真实跨屏、跨 DPI 和热插拔尚未在代表性硬件完成验证。
- `SendInput` 受 UIPI、焦点和修饰键状态影响，不能保证对所有目标完整回放。
- 进程被强杀时，已暂扣的历史输入无法保证恢复。
- 特殊键硬件、partial `SendInput`、睡眠／唤醒和其他系统的 Narrator 语音可用性仍依赖环境或未完整验证。
- 公开测试版不宣称已完成 24／72 小时长测。
- Fn、任意三键、按应用生效及 URL／程序／文件夹动作尚未实现。

## 文档与反馈

- [文档索引](docs/README.md)
- [当前状态](docs/status/CURRENT_STATUS.md)
- [发布后长测计划](docs/planning/POST_RELEASE_SOAK.md)
- [v0.9.0 发布说明](docs/releases/V0.9.0.md)
- [首版发布归档记录](docs/archive/first-release/FIRST_RELEASE_RC_EXECUTION.md)
- [Windows 构建指南](docs/guides/BUILD_WINDOWS.md)

如发现疑似安全漏洞，请按[安全政策](SECURITY.md)私下报告。

反馈问题时请提供 InputFlow 版本、Windows build、规则类型与参数、复现步骤、目标程序是否提升，以及移除
敏感数据后的相关日志。不要上传私人配置或完整输入轨迹。

## 许可证

Copyright (c) 2026 for-nobody。

InputFlow 软件采用 [MIT License](LICENSE)。正式图形适用[美术许可](artworks/LICENSE.txt)与
[InputFlow 品牌政策](docs/governance/BRAND_POLICY.md)。第三方组件保留各自的条款，便携包附适用的声明和许可。
