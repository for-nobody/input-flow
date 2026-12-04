# InputFlow 首次 CodeQL 告警审查

> 历史执行记录 · 2026-12-04（Australia/Brisbane） · 初审与最终处置已结项。

## 最终处置

GitHub Code Scanning API 确认维护者 `for-nobody` 已分别以 **False positive** 关闭两条
`rust/cleartext-logging` 告警。关闭时，两条告警的最新分析实例均对应 `833beb876e9ad7bab076887353703af39dc64dcd`。

| 告警 | GitHub 状态 | 处置原因 | 处置时间（Australia/Brisbane） |
| --- | --- | --- | --- |
| [#1 · `pause`](https://github.com/for-nobody/input-flow/security/code-scanning/1) | `dismissed` | `false positive` | 2026-12-04 23:49:20 AEST |
| [#2 · `resume`](https://github.com/for-nobody/input-flow/security/code-scanning/2) | `dismissed` | `false positive` | 2026-12-04 23:50:06 AEST |

初审交付时的 `open` 状态是当时的复核结果。两条告警的审查结论、原验收矩阵及维护者的最终处置随任务一起归档。
[归档任务卡](../tasks/SECURITY_CODEQL_INITIAL_REVIEW.md) · [处置前的 CodeQL 工作流](https://github.com/for-nobody/input-flow/actions/runs/47346058172)

## 基线和取证

开工时，本地 `main`、GitHub `main` 和两个告警实例均为 `a3daed571137b9386b1f9dab837aa1c64bdd7cdc`。
首次 Rust 分析 ID 为 `2315067158`，使用 CodeQL `2.27.6`，返回两条 `rust/cleartext-logging` 告警，工具均评为 High。
通过 GitHub REST API 分别核对了两个 alert、实例与该分析的 SARIF。SARIF 对每个输出点各给出一条 26 节点路径。
`v1.0.0` 标签解引用为 `12cdb00f21e3768ae87dc50c1b02e91738496fd9`。标签到扫描提交的 Git 差异只有 Markdown，
相关 Rust 实现、Cargo 配置和打包脚本一致。[首次 CodeQL 工作流](https://github.com/for-nobody/input-flow/actions/runs/47299509696)

## Alert #1 · `pause`

**结论为误报，置信度高。** SARIF 从 `cancel_capture_on_hook_thread` 的会话不匹配 `Err(String)` 开始，
沿 `execute_control` 和 `request_control` 的 Hook 同线程快速分支，经过 `completed_control`、`windows::suspend`、
`Runtime::pause`，最后到 `probe-cli` 第 128 行的 `eprintln!`。
[源头](../../../../crates/inputflow-windows/src/platform/windows.rs#L782) · [Runtime](../../../../crates/inputflow-runtime/src/lib.rs#L426) · [输出点](../../../../apps/probe-cli/src/main.rs#L128)

控制台读取本地 stdin 的 `pause` 命令后，只提交 `ControlAction::Suspend`。同线程分支执行这个固定动作，
在其他线程发起时，队列将动作和本次请求专属的响应通道一起传送。分派结果为 `Ok(Suspended(PauseReport))`。
输入回放即使出现零插入或部分插入，也以 `PauseReport` 的布尔值、计数和 Win32 数字错误码报告。
该命令的 stderr 失败分支可打印运行时就绪和控制请求失败信息。取消录制产生的会话不匹配字符串走的是另一分支及其自己的返回值。
[暂停处理](../../../../crates/inputflow-windows/src/platform/windows.rs#L628) · [控制分派](../../../../crates/inputflow-windows/src/platform/windows.rs#L801) · [消息队列](../../../../crates/inputflow-windows/src/platform/windows.rs#L908)

实际安全严重性不适用。维护者若选择 **False positive**，可使用以下理由。

> The pause command submits `ControlAction::Suspend`, whose dispatch returns a `PauseReport`. The reported session mismatch is produced only by `CancelCapture` and stays on that request's response path. Each queued request has its own response channel.

## Alert #2 · `resume`

**结论为误报，置信度高。** 独立核对的 SARIF 路径从同一 `CancelCapture` 不匹配错误出发，经过 `execute_control`、
`request_control` 的同线程快速分支和 `completed_control`，随后取 `windows::resume`、`Runtime::resume` 返回值，
到达 `probe-cli` 第 132 行的 `eprintln!`。
[源头](../../../../crates/inputflow-windows/src/platform/windows.rs#L782) · [Runtime](../../../../crates/inputflow-runtime/src/lib.rs#L431) · [输出点](../../../../apps/probe-cli/src/main.rs#L132)

控制台读取 `resume` 后，只提交 `ControlAction::Resume`。Hook 分派恢复匹配和旁路状态，返回 `Ok(Resumed)`，
由 `windows::resume` 转成 `Ok(())`。该分支没有录制参数、取消录制调用或捕获结果读取。
跨线程时同样使用请求专属响应通道。stderr 的实际错误来源是运行时就绪与控制请求状态，以及针对恢复动作的固定异常确认信息。
[恢复处理](../../../../crates/inputflow-windows/src/platform/windows.rs#L692) · [恢复入口](../../../../crates/inputflow-windows/src/platform/windows.rs#L1049)

实际安全严重性不适用。维护者若选择 **False positive**，可使用以下理由。

> The resume command submits `ControlAction::Resume` and dispatch returns `Resumed`. The mismatch is produced by `CancelCapture` and stays on the cancellation request's response path.

## 会话标识与实际输出边界

- `CaptureSession.id` 是进程内 `AtomicU64` 从 `1` 递增分配的诊断和状态关联值。每进程同一时刻最多有一项活动录制。录制在一次有效输入、取消、超时或关闭时结束。进程重启可以重复分配相同值。它与 Pipe 名中从 `ProcessIdToSessionId` 取得的 Windows 会话号以及控制请求的独立计数器分别生成。[生成与结束](../../../../crates/inputflow-windows/src/platform/windows.rs#L749) · [Pipe 命名](../../../../crates/inputflow-windows/src/platform/pipe.rs#L454)
- Agent 向已获 Pipe 访问权的客户端返回 `begin_capture` ID，并在终态事件中用它关联结果。取消要求服务器分配的连接 ID **和**当前录制 ID 均匹配。保护 DACL 授权 Agent 账户 SID 与 LocalSystem，Pipe 拒绝远程客户端，协议握手校验版本。知道录制 ID 只提供关联值，无法授予 Pipe 权限或取消其他连接的录制。终态事件的捕获输入是该协议的另一字段，面向已授权订阅者，本次结论仅覆盖所报告的错误值及输出路径。[录制所有权](../../../../apps/inputflow-agent/src/ipc.rs#L313) · [Pipe ACL](../../../../crates/inputflow-windows/src/platform/pipe.rs#L101) · [协议分发](../../../../crates/inputflow-protocol/src/server.rs#L343)
- 该不匹配分支使用 `format!` 生成普通 `String`，内容是固定文字、请求提交的录制 ID 和活动录制 ID 两个整数。源码中无追加输入内容、剪贴板、窗口标题、路径、设备标识或凭证的格式化器。正常 `pause`、`resume` 失败字符串包含固定状态文字、可选的独立控制请求编号和唤醒失败的数字错误码。`eprintln!` 写到调用进程的 stderr，接收方是控制台或调用者配置的重定向目标。调用者或宿主可以把输出保存到文件。[错误构造](../../../../crates/inputflow-windows/src/platform/windows.rs#L794) · [控制错误](../../../../crates/inputflow-windows/src/platform/windows.rs#L947) · [就绪检查](../../../../crates/inputflow-runtime/src/lib.rs#L664)
- Agent 的实际录制取消路径可经 IPC 返回 ID 不匹配信息。底层若返回该错误，`Runtime::cancel_capture` 会把它写进内存中的 `last_error`，`get_status` 可读到该字段。开始、成功取消、连接断开和终态超时诊断可另行写 ID 至本地 `agent.log`。这些字段可关联录制活动与日志时间，权限分别由本地 Pipe 和日志文件的 Windows 访问权限决定。上述日志和 IPC 错误使用有限的数值关联字段。`probe-cli` 的启动配置路径及显式输入调试输出属于另外的诊断位置。[Agent 错误与日志](../../../../apps/inputflow-agent/src/ipc.rs#L288) · [Runtime 状态](../../../../crates/inputflow-runtime/src/lib.rs#L552) · [Agent 日志文件](../../../../apps/inputflow-agent/src/main.rs#L46)

## 正式发行与影响范围

`probe-cli` 是 workspace 中独立的诊断程序，开发联合构建会编译它。`cargo tree --locked --offline -p inputflow-agent -p inputflow-launcher`
确认两个原生发行程序的依赖树均无 `probe-cli`。打包脚本的三个 EXE 来自 Agent、Launcher 和 WinUI Settings。
扫描提交和 v1.0.0 标签源码均含这两个诊断输出点。自行构建 `probe-cli` 时仍可看到实际的正常控制错误，两个报告的传播路径均不可达。
[Workspace](../../../../Cargo.toml#L3) · [开发构建](../../../../scripts/build-windows.ps1#L112) · [打包](../../../../scripts/package-release.ps1#L260)

直接读取此前从 GitHub 匿名下载并保留的正式 ZIP。重新计算 SHA-256 为
`CB625970971C28C093D6E6003A3C29AA456A88F29F95DE005779D74812B34C17`，与同时取得的 `SHA256SUMS.txt`、
本次 GitHub API 的附件 digest 及发行归档一致。ZIP 共 113 项、12,507,546 字节。直接枚举三个 EXE 为
`InputFlow.exe`、`inputflow-agent.exe`、`InputFlow.Settings.exe`。`package-manifest.json` 确认上述版本和构建提交。
普通用户的正式 ZIP 中没有两条告警的输出点。Agent 仍共享录制实现并使用这些数值诊断，Settings 通过 IPC 得到录制结果和错误状态。
两条告警均无已证实的安全影响，建议维护者独立审核各条误报理由。无需因本次告警发布安全补丁。
[正式发行](https://github.com/for-nobody/input-flow/releases/tag/v1.0.0) · [发行归档](../../v1.0.0-release/README.md)

## 验证

在项目的 Rust `1.98.1`、x64 MSVC 环境中执行。现有测试和隔离补充测试均使用合成状态或合成事件。

| 检查 | 结果 |
| --- | --- |
| `cargo fmt --all -- --check` | `PASS` |
| `cargo test --locked --offline -p inputflow-windows -p inputflow-runtime -p inputflow-protocol -p probe-cli`（串行） | `PASS`。Windows 45 项、Runtime 7 项、Protocol 12 项通过。Windows 交互覆盖层 1 项按仓库默认忽略，`probe-cli` 编译成功，共有 0 项单测。 |
| `cargo test --locked --offline -p inputflow-agent` | `PASS`。4 项通过。 |
| `cargo test --locked --offline -p inputflow-windows platform::windows::review_capture_and_suspend_resume_use_distinct_control_actions -- --exact` | `PASS`。测试仅附加在 `target/security-codeql-review/synthetic-source/` 的源码副本。验证 Hook 未就绪时两个控制方法的错误、录制超时、过期 ID 的错误和活动 ID 的正常取消，以及录制活动时的暂停和恢复。 |
| GitHub 仓库、告警和 SARIF 读取，发行 ZIP 及 SHA-256 文件校验 | `PASS`。两条告警及各自路径均已获取。ZIP 对照 GitHub 元数据和包清单。 |
| 文档核对 | `PASS`。相对链接、Markdown 位置、活动文档旧路径扫描及 Git diff 空白检查通过。GitHub API 确认私密漏洞报告已启用，匿名访问报告表单返回登录跳转。GitHub Security policy 页面已读回正文。 |

本轮的动态覆盖为上述测试。控制台真实 Hook、真实输入注入、完整实机回归和重打包为 `N/A`。
未执行登录后提交漏洞报告，也未执行告警处置。日志访问边界基于实现和本机 Windows 访问控制模型梳理，范围限于这两条告警。

## 验收矩阵

| ID | 状态 | 证据与备注 |
| --- | --- | --- |
| S01 | PASS | 本地与远端开工 HEAD、两条扫描实例和正式 tag 均核对，版本间仅有文档差异。 |
| S02 | PASS | Alert #1 的 SARIF 和固定 `Suspend` 分支分别核对，判定误报。 |
| S03 | PASS | Alert #2 的 SARIF 和固定 `Resume` 分支分别核对，判定误报。 |
| S04 | PASS | 进程内录制计数器、Pipe ACL 与连接绑定取消已核对。 |
| S05 | PASS | 两个 stderr 位置、共享字符串、Agent 日志与 IPC 状态边界已核对。 |
| S06 | PASS | 工作区、依赖树、打包脚本和经哈希校验的正式 ZIP 已核对。 |
| S07 | PASS | 格式检查、68 项已有测试和 1 项隔离补充测试通过。默认忽略与实机范围见上节。 |
| S08 | PASS | 根目录英文安全政策、双语 README 入口和文档治理的根目录例外已核对。 |
| S09 | PASS | 初审公开记录只引用公开源码、故障类别、发行验证及非敏感判定。任务卡在初审时留在本地。 |
| S10 | PASS | 政策提交 `19330fc97861c236b6dc3bcbb8a5e9c1ba4446a5` 推送到 `main` 并通过 GitHub API 读回。分支未受保护且无现行分支规则。 |
| S11 | PASS | GitHub 默认分支可见 `SECURITY.md`，[Security policy 页面](https://github.com/for-nobody/input-flow/security/policy) 正常显示正文。 |
| S12 | PASS | 初审提交范围为文档。交付时两个告警为 `open`，v1.0.0 标签和附件均已核对。最终处置见本页首节。 |

[安全政策](../../../../SECURITY.md) · [政策提交](https://github.com/for-nobody/input-flow/commit/19330fc97861c236b6dc3bcbb8a5e9c1ba4446a5) · [CodeQL 规则说明](https://codeql.github.com/codeql-query-help/rust/rust-cleartext-logging/) · [GitHub 告警处置说明](https://docs.github.com/en/code-security/how-tos/manage-security-alerts/manage-code-scanning-alerts/resolve-alerts)
