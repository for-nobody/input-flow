# InputFlow — 首次 CodeQL 告警审查与安全政策补充

> 历史任务卡 · 2026-12-04（Australia/Brisbane）已结项。两条告警均由维护者以 **False positive** 关闭。

- 原位置：`docs/tasks/SECURITY_CODEQL_INITIAL_REVIEW.md`
- 仓库：`https://github.com/for-nobody/input-flow`
- 基线：v1.0.0 正式发布后的 `main`；执行时以实际 Git 提交、标签及告警记录为准。
- 任务类型：安全审查、文档维护、GitHub 提交；不是新功能开发或新版本发行任务。

## 1. 背景与目标

InputFlow 是本地运行的 Windows 输入重映射工具，采用 Rust/Win32 Agent、WinUI 3 Settings 和 ZIP 便携发行方式。目前不计划引入用户注册、登录密码或云端身份认证。此产品定位不能直接证明代码中不存在秘密、敏感输入或授权凭证，必须以实际实现为依据。

维护者已在 GitHub 启用私密漏洞报告、Dependency graph、Dependabot alerts/security updates、Malware alerts、CodeQL Default setup 及 Secret Protection/Push protection。首次 CodeQL 工作流 `CodeQL Setup #1` 显示成功，耗时 4m 6s，C#、JavaScript/TypeScript、Rust 分析任务均完成。随后发现两条开放告警。

本任务要求：

1. 对两条告警进行独立的源代码及数据流审查，明确是真实漏洞、误报、仅有防御性改进价值，还是证据不足。
2. 判断影响是否限于开发诊断工具，是否影响 v1.0.0 正式发行物和普通用户。
3. 在仓库根目录补齐正式的 `SECURITY.md`，并提交、推送至 GitHub（遵守仓库现有分支规则）。
4. 留下可复核的审查记录及下一步建议，不以消除 GitHub 告警数字作为唯一目标。

## 2. 已知告警（来自维护者提供的 GitHub 截图）

| 项目 | Alert #1 | Alert #2 |
| --- | --- | --- |
| 标题 | Cleartext logging of sensitive information | 同左 |
| 规则 ID | `rust/cleartext-logging` | 同左 |
| 工具评级 | High | High |
| 分支 | `main` | `main` |
| 位置 | `apps/probe-cli/src/main.rs:128` | `apps/probe-cli/src/main.rs:132` |
| 操作 | pause | resume |
| 提示 | `This operation writes session_id to a log file.` | 同左 |
| 告警地址 | https://github.com/for-nobody/input-flow/security/code-scanning/1 | https://github.com/for-nobody/input-flow/security/code-scanning/2 |

截图中的输出位置：

```rust
Err(error) => eprintln!("probe-cli: pause failed: {error}"),
Err(error) => eprintln!("probe-cli: resume failed: {error}"),
```

Alert #2 的 Show paths 展示了 26 个数据流节点，起点涉及 `capture session` 的 `session_id` 与活动会话不匹配的错误，终点是 `probe-cli` 的 stderr 输出。两条告警可能共享相同的底层错误来源，但不得直接假定二者完全相同。上述行号和描述来自首次扫描截图，并非已经核实的当前源代码；提交发生变化时，以实际告警定位和源码为准。

当前假设：`session_id` 可能只是内部捕获会话标识符，而非登录会话凭证。**这是待验证的假设，不是预先确定的误报结论。**

## 3. 执行边界与工作原则

- 先阅读仓库内适用的 `AGENTS.md`、贡献指南、任务约定、README、发行/打包文档和现有安全相关文件。检查 `git status`、分支、HEAD、remote、标签；保留用户已有未提交修改，不进行 destructive reset、force push 或历史重写。
- 本轮授权范围是调查、记录、补充安全政策和提交文档。若确认为真实漏洞或值得修改的代码缺陷，提出最小修复方案、测试计划和发行建议，等待维护者批准后再修改运行时代码；无需为完成文档任务强行修复或关闭告警。
- 不为消除告警而删除正常诊断、随意重命名 `session_id`、加入 suppression、修改 CodeQL 查询/扫描范围、关闭安全功能或变更依赖版本。
- 不自动 dismiss 告警、不公开安全公告、不创建 CVE、不创建新 Release 或更改 v1.0.0 标签/资产。告警的最终关闭由维护者根据证据决定。
- 不索取或打印 GitHub token、密码、真实用户输入、完整敏感日志；测试使用合成数据。若发现可利用的漏洞，细节仅通过维护者私有渠道交付，不写入公开提交、Issue 或 PR。
- 不因代码属于 `probe-cli`、程序仅本地运行、或项目无需登录，就跳过权限边界和信息披露风险审查。

## 4. Stage A — 获取告警与建立基线

1. 核实远端仓库与当前 HEAD；定位 v1.0.0 标签对应的提交、首次扫描对应的提交及当前 `main` 的差异。不要默认三者相同。
2. 在已有授权允许时，使用 GitHub 界面或已认证的 `gh` 获取两条告警的详情、规则 ID、状态、实例位置、分析提交、数据流路径及 CodeQL 版本（若可取得）。例如可只读查询：

   ```sh
   gh api repos/for-nobody/input-flow/code-scanning/alerts/1
   gh api repos/for-nobody/input-flow/code-scanning/alerts/2
   ```

   如 API 不提供完整路径、缺少权限或工具不可用，使用已有截图、实际源码及可获得的扫描日志独立追踪；记录缺失证据，不要声称已读取完整 Show paths。不要为此扩大凭证权限。
3. 搜索 `session_id`、对应 capture session 类型、`pause`/`resume`、错误类型与日志输出，以及 `probe-cli` 的构建和打包入口。记录真正的文件、函数、行号或提交引用。
4. 两条告警分别建立审查记录。共享的源头可合并说明，但两个 sink 都须核实。

## 5. Stage B — 源代码、数据流及风险验证

### B1. 确定 `session_id` 的语义

检查其定义类型、生成逻辑、作用域、生命周期、唯一性、重用条件、可预测性及是否与用户/设备/Windows 登录会话关联。特别检查：

- 是计数器、内部运行会话 ID、随机关联标识，还是访问令牌、授权能力凭证或其他秘密？
- 是否仅用于状态一致性（拒绝旧会话命令），还是知道该值即可获得控制权限、绕过验证或执行输入注入？
- 是否参与 IPC、控制命令、身份验证、权限检查、持久化或跨进程传输？若参与，区分状态标识与授权凭证，核实调用方实际权限限制。
- 是否会与其他字段组合形成个人信息、跟踪标识或可利用的系统信息？

不要依据变量名、随机性或 CodeQL 的 High 评级单独下结论。

### B2. 重建两个数据流

从 `session_id` 的实际来源开始，逐级追踪错误构造、格式化、返回值、错误包装/转换、跨线程或跨进程响应（如有），直至 pause/resume 的 `eprintln!`。区分真实运行时路径与静态分析的过度近似。

检查错误类型的 `Display`/`Debug` 实现和完整错误字符串是否还可能包含其他敏感内容，例如原始键盘输入、剪贴板、窗口标题、用户路径、凭证、设备标识或其他可识别信息。对同一错误在其他日志 sink 的输出做有限范围核查，并记录相关发现。

对每条告警记录：source、传播链关键节点、sink、实际触发条件、输出内容、接收者、是否可被持久化或重定向、访问边界与潜在影响。无需机械抄录全部 26 个节点，但应覆盖每个关键函数边界。

### B3. 确定发行影响

检查 workspace/Cargo 配置、正式打包脚本、CI workflow、ZIP 文件清单及 v1.0.0 实际发行资产（能读取时）。确认 `probe-cli` 是否包含于正式 ZIP、是否为用户主程序运行所依赖，相关错误逻辑是否也由 Agent 或 Settings 使用。

分别说明当前 `main`、v1.0.0 源码、v1.0.0 实际发行物和自行构建开发工具的影响。不能因为未打包就自动认定源码不存在风险；不能因为仓库里存在该文件就推定普通用户受到影响。若发行物不可取得，应将结论标记为未验证。

### B4. 验证与测试

在不修改生产代码的前提下，优先使用现有单元测试、集成测试或合成输入的最小复现，验证活动/过期会话、pause/resume 错误内容及正常行为。需要启动全局输入拦截、真实输入注入或管理员权限的实机测试，应明确要求并由维护者决定是否执行；不擅自拦截当前用户输入。

按仓库实际工具链运行适用检查，例如目标 crate 测试、`cargo fmt --check`、必要的 `cargo check`；不要假定 package 名或 Windows SDK 已安装。记录每条命令、结果、未执行原因。仅静态审查也可形成有条件结论，但不能把未执行的测试写成 PASS。若没有修改运行时代码，不要求重新打包或进行完整实机回归。

## 6. Stage C — 分别判定告警

| 分类 | 判定条件与后续 |
| --- | --- |
| Confirmed vulnerability | 证实有敏感信息经过可达路径向不应获得它的主体暴露，或存在可解释的安全影响。保留告警，私下记录影响、修复方案、验证和发行建议。 |
| False positive | 有充分证据表明被标记的数据并非该语境中的敏感信息，或被报告的敏感传播路径不可达；同时核实相关错误不会泄露其他敏感字段。提供维护者可用于 `Dismiss alert → False positive` 的具体理由。 |
| Non-security hardening | 当前不构成已确认漏洞，但日志最小化或权限边界仍有改进价值。提出独立改进建议，不将告警状态等同于功能正确性。 |
| Inconclusive | 缺少源码路径、权限边界、发行资产或运行时证据，无法可靠判定。列出未决事项；保持告警开放。 |

若是真实漏洞，优先考虑在适当的错误构造/格式化边界移除或脱敏真正的秘密，保留操作名称、错误类别及必要诊断上下文，并评估共享错误类型的影响范围。不要机械删除两处 `eprintln!` 或默认使用加密日志。给出建议优先级和是否有必要发布补丁版本（例如 v1.0.1），但不在本任务实施修复或发布。

最终为 Alert #1 和 #2 各填写：结论、置信度、关键证据、实际严重性（区别于工具预设 High）、影响版本/组件、建议处置及仍缺失的证据。不得使用无证据的统一结论。

## 7. Stage D — 补充正式的 SECURITY.md

在仓库根目录创建 `SECURITY.md`（若已有 GitHub 可识别的安全政策，则先核查并与其统一，避免重复冲突）。遵循现有 README/CONTRIBUTING 文风，默认使用英文，若仓库有明确多语言文档约定则遵从。保持简洁、正式、可长期维护。

至少包含以下内容：

### Supported Versions

- 核实 v1.0.0 为当前正式版本；建议初始政策仅以最新正式发行版本为安全修复目标，修复通过后续正式版本发布，不承诺给所有旧版分别回移补丁。
- 将此作为建议的初始维护范围，而不是声称已存在 LTS/SLA；如已有明确维护政策，以其为准。不要编造未来版本、终止支持日期或长期承诺。
- 可通过 Releases 链接引导用户使用最新版本。不要将未发布的开发分支、旧实验版本或旧预发行版本描述为受长期安全支持。

### Reporting a Vulnerability

- 首选 GitHub 私密漏洞报告：`https://github.com/for-nobody/input-flow/security/advisories/new`（核实当前可用性；也可给出 `Security and quality → Advisories → Report a vulnerability` 入口）。
- 不鼓励将未修复漏洞细节、利用代码或敏感日志发到公开 Issues/Discussions。普通功能缺陷仍使用常规 issue 渠道。
- 建议报告包含 InputFlow 版本、Windows 版本、受影响组件、必要的复现步骤、预期/实际行为、可能的安全影响及经过脱敏的日志；无需真实密码或用户输入。
- 若私密报告不可用，可说明通过公开 issue 仅请求私密联系渠道，不公开漏洞细节。不要擅自增加维护者私人邮箱或其他未经批准的联系方式。

### Handling and Coordinated Disclosure

- 描述确认收到、核实、评估影响、安排修复、视情况发布公告/版本的流程。
- 说明希望报告者在维护者有合理机会处理漏洞之前先协调披露。
- 不承诺 24/48 小时响应、固定修复时限、奖金计划、CVE 分配或特定法律保障；个人维护者只能承诺尽力处理。
- 可提及项目的本地运行定位，但不得未经全面核实就宣称绝不联网、绝不采集数据、绝不保存敏感输入或不存在安全漏洞。

检查链接、Markdown、与许可证/贡献说明/README 的一致性。如 README 需要安全报告入口，可做最小必要的链接补充；不重写其他文档。

## 8. Stage E — 记录、提交与推送 GitHub

1. 生成维护者审查摘要。若结论只涉及非敏感误报，可按现有任务记录规范更新本任务卡或创建 `docs/security/` 下的审查记录（仅在仓库已有类似结构或确有必要时）。如含潜在可利用漏洞，公开文档只写不泄露细节的状态，完整报告通过当前私有会话提供，不将漏洞路径、复现或敏感日志推送至公开仓库。任务卡本身也须经过同样审查；必要时留在本地，不提交。
2. 检查 `git status --short`、`git diff --check`、拟提交文件及 staged diff，确保不存在无关代码、用户原有未提交修改、凭证、日志或构建产物。仅显式 stage 本任务允许公开的文件。
3. 提交安全政策和允许公开的文档，建议 commit message：`docs: add security policy`；若另有适合公开的审查记录，可独立提交 `docs: record initial CodeQL alert review`。
4. 遵守现有贡献流程与分支保护；若允许直接推送 `main` 且当前工作区安全，则按正常流程推送；否则使用独立分支并提交 PR，不绕过 required checks，不自动合并未经审核的 PR。若认证、网络或权限阻塞，保留本地 commit 并报告准确命令与阻塞，不声称已推送。
5. 验证 GitHub 上实际存在提交/PR，且 `SECURITY.md` 已在目标分支可见；若已进入默认分支，核实 Security policy 页面是否识别。若尚待 PR 合并，明确标记未生效。检查后续 CodeQL 状态（若可取得）；此次不修改运行时代码，告警仍开放并不代表任务失败。

## 9. 验收矩阵与最终交付

政策和初审记录均已推送至 `main`，并通过 GitHub API 读回。误报理由及维护者的最终处置见[首次 CodeQL 告警审查](../records/SECURITY_CODEQL_INITIAL_REVIEW.md)。

- 政策提交 [`19330fc`](https://github.com/for-nobody/input-flow/commit/19330fc97861c236b6dc3bcbb8a5e9c1ba4446a5)。确认 [GitHub Security policy](https://github.com/for-nobody/input-flow/security/policy) 显示提交后的正文。
- 审查记录提交 [`833beb8`](https://github.com/for-nobody/input-flow/commit/833beb876e9ad7bab076887353703af39dc64dcd)。该提交触发的 C#、JavaScript／TypeScript、Rust 分析均成功，随后读回两条告警均为 `open`，最新实例均对应此提交。[最终 CodeQL 工作流](https://github.com/for-nobody/input-flow/actions/runs/47346058172)

| ID | 验收项目 | 状态 | 证据/备注 |
| --- | --- | --- | --- |
| S01 | 确认 HEAD、扫描提交与 v1.0.0 基线 | PASS | 本地和 GitHub 开工 HEAD 与两个扫描实例同为 `a3daed5`。正式 tag 为 `12cdb00`，两者只差 Markdown。 |
| S02 | 核实 Alert #1 数据流与判定 | PASS | SARIF 26 节点逐段核对。`Suspend` 的专属返回路径与 `CancelCapture` 分离，判定误报。 |
| S03 | 核实 Alert #2 数据流与判定 | PASS | SARIF 26 节点逐段核对。`Resume` 分派直接返回 `Resumed`，其请求响应与 `CancelCapture` 分离，判定误报。 |
| S04 | 确认 `session_id` 语义及权限边界 | PASS | 数值为进程内录制关联 ID。Pipe ACL 和所属连接检查约束取消权限。 |
| S05 | 确认日志内容和实际披露风险 | PASS | 核对两处 stderr、Agent 日志、IPC 错误与 `last_error`。被标记错误只含固定文字与两个录制 ID。 |
| S06 | 验证 `probe-cli` 与正式发行物关系 | PASS | 依赖树、打包脚本、正式 ZIP 的 113 项条目和 SHA-256 均核对。发行包无 `probe-cli`。 |
| S07 | 运行适用的检查/测试并记录限制 | PASS | 格式检查、68 项已有测试和 1 项隔离补充测试通过，1 项按默认忽略。真实 Hook/输入注入和全量发行回归不适用。 |
| S08 | 完成 SECURITY.md 且链接、内容一致 | PASS | 英文政策、双语 README 入口和文档治理例外已交付。GitHub 证实私密报告已启用。 |
| S09 | 审查公开内容，未泄露敏感发现 | PASS | 公开提交只包含政策、文档和经审查可公开的误报证据。 |
| S10 | 文档 commit 已创建且 GitHub push/PR 已验证 | PASS | `19330fc`、`833beb8` 均已推送和读回。`main` 的最新提交及审查记录文件经 API 核对。 |
| S11 | 默认分支安全政策可见（PR 待合并则标 BLOCKED） | PASS | 默认分支政策文件及 GitHub Security policy 页面均已验证。 |
| S12 | 无未经授权的代码修改、告警关闭或发行操作 | PASS | 初审交付仅含文档变更，当时两条告警均开放，正式发行资产哈希一致。维护者随后分别以 `False positive` 关闭两条告警。 |

最终回复维护者时提供：两条告警各自的结论和证据（包括为何是或不是安全问题）、对 v1.0.0 的影响、测试结果与限制、SECURITY.md 摘要、文件改动、commit SHA、GitHub 链接/PR 状态、建议下一步。对误报告警分别提供可供维护者审核的 dismiss 理由；对真实或未确定的漏洞明确建议继续保持开放。存在阻塞时如实标记，不强行结项。

## 10. 官方参考

- CodeQL Rust 规则： https://codeql.github.com/codeql-query-help/rust/rust-cleartext-logging/
- GitHub 告警处理： https://docs.github.com/en/code-security/how-tos/manage-security-alerts/manage-code-scanning-alerts/resolve-alerts
- GitHub 安全政策： https://docs.github.com/en/code-security/how-tos/report-and-fix-vulnerabilities/configure-vulnerability-reporting/add-security-policy
- GitHub 私密漏洞报告： https://docs.github.com/en/code-security/how-tos/report-and-fix-vulnerabilities/report-privately

参考文档用于理解工具规则和平台流程；InputFlow 的最终结论必须来自本项目的可核实证据。
