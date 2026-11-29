# InputFlow · 触控板子系统迁移收尾与补充验收

> 文档类型：Codex 实施任务卡
> 适用范围：第二阶段（迁移收尾）；不是原触控板 Stage 2。
> 历史任务。迁移于 2026-11-30 结项，保留范围以[收尾记录](../records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md)为准。

## 1. 目标与执行边界

本任务补全现有迁移，而非重新实现 Touchpad Manager。主窗口的触控板页、实验总开关、独立 Manager、共享 DraftSession、ConfigSaveService、画布两级保存和已有模式语义应继续保留。先验收，再针对实际失败修复；禁止为消除测试失败而降低断言、跳过用例、删除功能或将旧记录标成新通过。

维护者授权顺序：本卡 → `TOUCHPAD_ACCIDENTAL_ACTIVATION_HARDENING.md` → `TOUCHPAD_INTEGRATED_ACCEPTANCE.md`。只执行当前卡；不得并行修改后续阶段的识别逻辑。图标由维护者同步独立创作，不生成或替换品牌资源，不将图标作为本阶段门槛。继续采用 ZIP 便携分发；不引入安装器，不发布远端版本，不擅自提交或推送。

## 2. 开工检查

- 读取实际适用的 AGENTS.md（如存在）、[文档治理](../../../governance/DOCUMENTATION_POLICY.md)、[当前状态](../../../status/CURRENT_STATUS.md)、[迁移原任务](TOUCHPAD_SUBSYSTEM_MIGRATION.md)、[迁移记录](../records/TOUCHPAD_SUBSYSTEM_MIGRATION.md)、[项目规划](../../../planning/PROJECT_PLAN.md)、[构建指南](../../../guides/BUILD_WINDOWS.md)、[实机工具](../../../guides/WINDOWS_ACCEPTANCE.md)、有关 ADR 与[触控板归档](../../touchpad/README.md)。读取原记录末尾“待现场复验”，把原验收矩阵逐项映射到本卡，不能只看摘要。
- 记录 `git status --short`、`git rev-parse HEAD`、分支、工具链、OS、实际 Agent/Settings 构建、测试设备。保护维护者的未提交改动；不执行 reset/clean 或覆盖日常配置。
- 确认 `apps/settings-winui/` 下 MainPage、TouchpadManagerPage、TouchpadManagerWindow、PanelCanvasWindow、DraftSession、ConfigSaveService 以及连接/录制服务的实际位置和生命周期。检查 `crates/inputflow-protocol`、`crates/inputflow-config`、`crates/inputflow-windows` 与 Agent。先画出正式基线、共享草稿、局部编辑、连接所有者、关闭/保存串行关系，再定位疑点。
- 创建 `docs/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md` 记录本阶段实际执行；原迁移记录继续保留，不重写历史。更新 CURRENT_STATUS 指向本卡；不得宣称原矩阵全部已过。

## 3. 验收矩阵与修复要求

每项分别记录测试条件、操作、预期、实际、证据、结论。优先采用隔离配置及有时限 Agent；通过真实 IPC 和桌面交互验证，模拟 gateway 只能补充确定性竞态覆盖。

| ID | 场景及步骤 | 通过条件 |
|---|---|---|
| M01 | 总开关已关闭/已开启；拨动但不应用、应用失败、重新拨回、正式关闭后再开 | 草稿与正式状态区分明确；入口及摘要与现有任务约定一致；参数、样式、布局、快捷键均保留，旧规则页无重复控件 |
| M02 | 主窗与 Manager 同时修改普通规则、激光笔与面板；两端分别应用；双击应用、同时应用、保存时画布写回 | 单一正式提交；两窗同步忙碌/结果；未提交编辑保留；旧读回不覆盖新草稿；正式配置经 Agent 读回且重启一致 |
| M03 | 通过隔离 Agent 的合法 IPC/既有外部配置机制改变正式配置，两个窗口分别尝试保存；分别选重载、保留草稿、显式覆盖及取消；在选择后再次制造版本冲突 | 不静默覆盖或合并；旧基线检测有效；按既有契约选择后结果可追踪；再次冲突受保护；失败保留草稿，UI 不冒充成功 |
| M04 | 两窗口及画布打开、分别处于干净/脏草稿/局部编辑/录制/保存中时断开 IPC 或停止隔离 Agent；启动新实例并重连；覆盖保存超时但实际已落盘的核对 | 显示真实离线和上次已知状态；无假在线/无重复保存；重连重新握手、核对能力与正式版本；脏草稿不丢，录制不残留，旧异步响应不污染新连接 |
| M05 | Manager 单关、重复打开、关闭主窗时取消/保存/放弃；画布先保存到草稿；托盘 Open Settings 重开（含 Agent 重启、快速重复点击） | 仅一个 Manager；无孤儿窗口/连接；草稿按操作语义处理；关闭 Settings 后 Agent 继续运行；重开为正式读回，托盘可激活已有窗口；焦点返回正确 |
| M06 | 同时打开两个有编辑画布，依次选择存入/取消、存入/放弃；刚打开未加载时关闭；保存失败、录制期间关闭 | 取消无部分写回，失败可恢复；加载等待有界，无 XamlRoot 异常；正式应用前 Agent 不变；原编辑按钮焦点恢复 |
| M07 | 新 Settings 分别连接当前 Agent 和可取得的真实旧二进制（优先 v7 面板前版本与已发布 v0.9.0；先核对版本/能力）；分别检查只读、普通规则与支持的功能操作、不支持功能写入 | Named Pipe v1 握手和既有兼容策略不退化；只显示实际能力；旧模型不得被新 UI 无意覆盖/降级；历史迁移 fixture 与真实配对分别记录，不用 mock 冒充旧二进制 |
| M08 | en-US/zh-CN，宽/窄窗、折叠导航，Tab/Shift+Tab/Enter/Space 遍历四页；Narrator 读标题、导航、开关、参数、忙碌、冲突、错误及画布返回 | 可访问名称正确，焦点次序合理，无键盘陷阱或截断；实际朗读结果由操作者确认；UIA 属性检查不能替代 Narrator |
| M09 | 从 Manager 配置并应用 Touch Click，关闭 Settings，在安全目标分别短触、双触、长触、物理拖选及暂停/恢复 | 读回参数正确；Windows 原生轻点关闭且设备可用时，左/右键符合现有语义；开启/未知时保持保护；拖选直通、无重复点击；F12 取消候选 |
| M10 | 从 Manager 配置激光笔颜色/样式、相对/绝对移动、快捷键与清屏；关闭 Settings 实际启用、画线、临时鼠标、清屏、退出 | 配置与实际模式一致；落指/抬手不跨段，临时鼠标保留笔迹，退出清除；外部鼠标直通；模式互斥与 F12 正常 |
| M11 | 录制/手动编辑普通同键双击、面板/激光笔快捷键；冲突、取消、断线与切窗；复验双击 F9 打开、离板/保持接触 Win+L 解锁后的首次双击 | 双语校验及冲突提示正确；F12 不被录制吞掉；旧接触无输出，新接触单次；普通双击规则仍可用 |

M03/M04/M07/M08/M09/M10/M11 是本快照待现场复验的核心。M01/M02/M05/M06 中已有程序化/原生窗口记录的部分可继承为基线，但应对本轮触及的路径复跑。不要把 IPC 断开与物理触控板断开混为一项，后者在联合验收执行。

## 4. 安全与实现约束

- 保留 Schema v8、Named Pipe v1 和旧版本写保护；不为 UI 修复随意改协议。Agent 唯一持有正式配置，UI 不直接写配置文件。保存遵循验证、原子保存、热替换、正式读回；错误不得清除尚未提交的内容。
- 使用项目现有隔离验收流程，不同时启动两个争抢全局 Hook/单实例资源的 Agent。停止日常 Agent、变更 Windows 原生轻点等操作须用户明确同意；由用户手动执行锁屏/物理触碰/系统设置变化，测试后恢复并记录。不能取得授权或硬件时标记待测，不绕过安全桌面。
- 以失败复现 → 原因假设（区分证据和推测）→ 最小修复 → 回归用例 → 重新执行受影响矩阵的方式处理问题。所有新增文案双语，避免引入触控识别新策略。

## 5. 构建、证据与阶段门槛

在实际 Windows 环境以指南为准运行 `scripts/build-windows.ps1 -SkipRestore`（依赖未就绪先按指南 restore），核对 workspace tests、fmt、严格 Clippy、Probe、Release Agent、C# Protocol/Core、WinUI Debug/Release、双语资源/x:Uid 和四组本地化 smoke；按实际 runner 支持的参数执行 Protocol `--live`、Core `--live-panel`。交互覆盖层 ignored 用例需独立执行或标记未测。执行 `git diff --check` 和治理规定的文档检查。

证据：相同构建的 Agent/Settings 路径及 SHA-256，隔离配置前后哈希、正式 IPC 读回、事件/错误/计数、UI 截图或 UIA 记录、真实 Narrator/操作员观察、日志位置与命令退出码。记录失败原样及修复后复验。日志放 target 的独立子目录，记录文件提供可定位路径和必要脱敏摘要；默认不采集日常输入文本。

状态统一为 PASS / FAIL / BLOCKED / NOT TESTED / INHERITED（历史证据，标明版本与来源）。不能用自动化代替实体触碰、真实旧 Agent 或 Narrator。配置丢失、静默覆盖、输入失控/粘键、F12 不可用、恢复后旧动作、托盘无法重开及当前支持功能的关键路径失败均阻塞结项。环境不可用的项提供最短人工复验步骤，维护者明确接受后才能带限制移交；不自动标 PASS。

结项先写实际记录，再更新 CURRENT_STATUS 与必要的双语 README 摘要和用户指南。通过并获维护者接受后，将迁移原任务、原记录、本收尾卡及收尾记录分别移动到 `docs/archive/touchpad-subsystem-migration/tasks/`、`records/`，标记历史、更新归档索引和所有活动链接；本阶段未结项时保留活动文档。将下一任务入口切换到防误触卡，不提前执行。交付报告列出变更文件、证据、未测项、是否满足门槛、用户需操作的具体步骤。
