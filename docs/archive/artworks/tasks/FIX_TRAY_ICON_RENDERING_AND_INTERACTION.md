# InputFlow · v1.0.0 托盘图标渲染、原生菜单交互与规则状态同步专项修复

> 历史任务快照 · 2026-12-04（Australia/Brisbane）经维护者确认归档。
>
> [品牌集成母卡](ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md) · [托盘专项记录](../records/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md)
>
> 正文保留原验收契约及历史路径。维护者实施中确认暂用原生只读状态文字，归档时要求保留 `NOT TESTED` 项。后续正式候选见 [v1.0.0 联合验收](../../v1.0.0-release/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)。

## 1. 背景与问题定义

维护者在当前品牌资源、许可及原生托盘集成后的版本中实际发现：**右键点击 InputFlow 托盘图标后，弹出菜单顶部的状态图标呈黑白或灰度显示，鼠标扫过时还存在显示或交互异常。** 维护者已明确属于此前讨论中的情况 B，即右键菜单内部状态行，不是已确认的 Windows 任务栏通知区图标失色问题。

**新增维护者报告（2026-12-04）：** 在系统托盘取消勾选 `Enable Input Rules` 后，已打开的 Settings 规则页 `Pause` 按钮没有变成 `Resume`。源码已确认该按钮当前只读取全局 `status.Suspended`，并调用全局 pause/resume，而托盘开关修改的是独立的 `input_rules_enabled`。因此该现象在正常提交且全局未暂停时可由现有代码确定地解释；并非已证实的 IPC 丢事件。按照维护者期望，将规则页控件与普通输入规则总开关的语义及双向同步一并纳入专项修复，实机结果仍待记录。

当前尚无故障录像、具体主题、DPI、六状态中的实际状态及鼠标扫过异常的精确表现。开工必须复现并记录，不能先认定闪烁、残影、跳动或高亮中的某一项就是实际故障。特别要区分本来采用灰色配色的 Paused 与其他应保留原设计颜色的状态，以及正常主题和高对比度模式的有意降级。

本卡目标：

1. 在正常浅色和深色主题中，菜单顶部状态图标按正式资源正确显示原有色彩、透明背景及适当大小；状态文字可读，状态标题仍为非交互信息项。
2. 修复鼠标移动、悬停、高亮、离开、取消、再次弹出及焦点归还中的实际异常；不引入新的输入干扰或菜单命令误执行。
3. 验证通知区图标、tooltip、菜单图标、状态映射、主题/DPI、句柄生命周期和 Shell 恢复，补足母卡相关实机证据。
4. 修复规则页 Pause / Resume 与托盘 Enable Input Rules 的状态及动作不一致；普通规则控制与全局暂停保持独立，双向同步以 Agent 已确认状态为准。
5. 保持既有原生 Win32 托盘设计及资源开销约束，完成母卡的联合收尾与文档归档。

## 2. 开工检查与范围约束

- 读取适用的 `AGENTS.md`（若存在）、`docs/governance/DOCUMENTATION_POLICY.md`、`docs/status/CURRENT_STATUS.md`、`docs/planning/RELEASE_ROADMAP.md`、母卡及其 `docs/records/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md`、`docs/reference/ARTWORKS_RESOURCES.md`、联合验收卡。记录实际 HEAD、工作树状态及现有改动；ZIP 快照可能不含 Git 历史，不得编造 HEAD 或历史。
- 开工时创建 `docs/records/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md`，保存实际证据和逐项结果。母卡及原记录保留在活动目录直到联合结项，不提前归档、不覆盖原试次记录。
- 本卡只授权托盘渲染、原生菜单交互、必要的资源生命周期/DPI处理、规则页控制语义及托盘/Settings 状态同步、诊断及相关回归与文档修订。不重新设计品牌图形、不改许可政策、不新增功能、状态类别或常驻进程；不引入 WinUI 托盘、自绘 Fluent 弹窗或第三方托盘框架。优先保留现有原生菜单实现。
- 保持 MIT 软件许可、独立美术许可及品牌政策不变；若发现权利或文档问题，记录并由维护者决定。保持 Schema v9、现有 IPC v1 与 revision 契约、两项总开关、全局暂停和 F12 安全旁路的语义。不得借机改写 Runtime 或输入 Hook。
- Touch Click 继续为默认关闭实验功能；历史 C02 跨窗错投 `FAIL` 保留。本卡不负责重新研发防误触算法，不宣布触控板联合验收或正式发行完成。
- 不自动提交 tag、推送、发布 Release；不加入安装器、运行时自动安装或额外随包开发依赖。保留维护者未提交改动，不扰动日常运行的 Agent 或真实用户配置。

## 3. 快照定位与初步假设（不是已证实的根因）

以实际工作树为准，以下定位来自 `input-flow-main(2).zip`。

| 路径 / 实现 | 当前行为与排查重点 |
|---|---|
| `crates/inputflow-windows/src/platform/shell.rs` · `show_menu`，约 506–528 行 | 正常主题取 `menu_bitmap`，`AppendMenuW(menu, MF_STRING \| MF_GRAYED, MENU_STATUS, ...)` 后设置 `MIIM_BITMAP`。禁用态可能触发系统灰度绘制；实测确认，不能仅凭 flag 宣告根因。高对比度主动不附位图。 |
| 同文件 · `OwnedIcon::copy_menu_bitmap`，约 812–823 行 | `GetIconInfo` 取得位图，删除 `hbmMask`，将 `hbmColor` 直接用于菜单。需检查 DIB/DDB、尺寸、Alpha、预乘和 mask 语义，是否适合菜单绘制。 |
| 同文件 · `show_menu`，约 564–610 行 | `SetForegroundWindow`、托盘矩形中心定位、`TrackPopupMenu`、`DestroyMenu`、`PostThreadMessageW(..., WM_NULL, ...)`、`NIM_SETFOCUS`。核查 owner HWND、菜单结束路径、取消及焦点恢复。 |
| 同文件 · `tray_window_proc`、`show_context_menu` | `MENU_OPEN` 防重入，处理 `WM_CONTEXTMENU`、旧版本右键、双击；悬停不主动变色。需核查 v4/旧版回调解码、嵌套消息循环及状态更新。 |
| 同文件 · `notification_data`、`refresh_tray_icon`、`icon_size`、`OwnedIcon` | 资源 201–212；按主题和状态选择，按托盘所在显示器 DPI 加载，首次矩形未知时默认 96 DPI；`Rc<OwnedBitmap>` 保留菜单期间句柄。需验证更新失败、实际缩放与所有权。 |
| `crates/inputflow-windows/src/platform/tray_state.rs` | 六种状态及优先级；复用现有测试，不新增第七状态。 |
| `apps/inputflow-agent/src/main.rs`、`src/ipc.rs` | 托盘事件分发、运行状态与配置 revision；检查修复未绕开既有路径。 |
| `artworks/icons/tray/{dark,light}/`、Agent PE 图标资源 | 两主题各六种状态，已有正式多尺寸 ICO；优先验证导出、嵌入、实际绘制各阶段，不无理由重绘或重导出。 |
| `scripts/export-artworks.mjs`、`scripts/test-artworks.ps1`、`scripts/build-windows.ps1`、`scripts/package-release.ps1` | 复用现有资源审计、构建及便携打包入口。 |

新增规则状态问题的源码定位（以当前 ZIP 的行号为参考）：

| 路径 / 实现 | 已确认行为与待查事项 |
|---|---|
| `apps/inputflow-agent/src/main.rs` 309–338、345–382 行 | `SetPaused` 调用 Runtime pause/resume；`SetRules` 仅修改 `input_rules_enabled`，经 `apply_tray_switch` 与 revision 检查应用，二者独立。 |
| `crates/inputflow-runtime/src/lib.rs` 330–358、378–390 行；`crates/inputflow-windows/src/platform/windows.rs` 705–746 行 | `suspended` / `paused` 来自全局 bypass；规则、触控板偏好来自正式配置。规则替换正常完成时保留原全局暂停状态。不能用关闭规则或 rule_count=0 推导全局暂停。 |
| `apps/settings-winui/InputFlow.Settings/MainPage.xaml` 98、281 行；`MainPage.xaml.cs` 197–218、273、485–519 行 | 规则页 `PauseButton` 和 Settings Agent 状态区按钮共用 `PauseResume_Click`；规则页文字、图标、无障碍名称与实际动作均只读 `status.Suspended`。规则关闭但未全局暂停时仍显示 Pause，点击也会暂停整个 Agent。这是已确认的控件语义不一致，不只是标签错误。 |
| `apps/inputflow-agent/src/ipc.rs` 55–94 行；`apps/settings-winui/InputFlow.Settings.Core/AgentConnectionCoordinator.cs` 137–154、338–360、473–480 行 | 现有 watcher 在配置 revision 变化时发布 `config_applied`，状态变化时发布 `status_changed`；协调器分别刷新配置/状态，`AuthorityChanged` 通知 UI。已有同步路径，仍需验证事件顺序、重连与最新 revision 收敛，不能认定通知必然丢失。 |
| `MainPage.xaml.cs` 145–153、173–195、232–234 行；`MainPage.Touchpad.cs` 24–42、97–101 行 | 正式快照改变会在干净草稿且无编辑时重新加载；脏草稿保留并告警。Settings 总开关显示草稿偏好，另有正式确认文字。规则页运行控制必须以正式快照为准，不从草稿或图标猜测。 |
| `apps/settings-winui/InputFlow.Settings.Core/ConfigSaveService.cs`、`DraftSession.cs` | 复用现有 validate/apply/revision/readback/冲突机制；新增即时规则控制不得把共享草稿中无关改动一起提交，也不得覆盖外部更新。 |

母卡记录已经有 96 DPI 下 All Active 的深浅主题、黑色高对比度、程序化菜单及 100 次打开/取消的证据；这些证明部分逻辑和操作有效，但不能证明实际正常主题菜单状态图标的彩色像素、真实悬停、多 DPI 和会话恢复已经通过。保留旧证据并明确其适用的候选版本。

## 4. Stage A · 复现与根因定位

1. 使用修改前的当前构建或可追溯的现有 ZIP，通过 Launcher 启动隔离实例。记录构建来源/哈希、Windows build、显示器及缩放、系统与应用主题、对比度、语言、当前状态和图标资源 ID。确认观察的是新构建，不是仍在运行的旧 Agent。
2. 在普通深色和浅色主题下分别打开实际通知区右键菜单。至少用 All Active（应有颜色）与 Paused（灰色对照）复现，然后切换 Rules Active、Touchpad Active。将通知区图标、tooltip、菜单顶部图标分别截图，保留原始屏幕像素；不得用 SVG 预览、菜单句柄审计或概念图替代实际 Shell 像素。
3. 进行慢速、快速、反复跨越状态行和可操作项的实体鼠标移动，记录经过状态行、分隔线、相邻命令、离开及再次进入时的异常。必要时录屏；区分系统正常的选中背景变化与图标变灰、消失、黑边、闪烁、位置偏移、菜单卡住、焦点丢失或误执行。
4. 使用可撤销的最小隔离实验逐项比较：原始菜单；同一位图在禁用与非禁用的测试菜单项上的实际颜色；保留禁用语义但改用正确透明位图的呈现；必要时分别测试菜单消息和焦点修正。实验性的可选中状态标题不得作为正式实现提交。
5. 核对 `AppendMenuW`、`SetMenuItemInfoW`、`GetIconInfo`、`TrackPopupMenu`、`SetForegroundWindow`、`Shell_NotifyIconW` 等的适用返回值，区分正常取消与失败；仅在 API 保证有效时解读 `GetLastError`。若增加诊断，默认不高频输出或暴露用户输入、配置内容。记录每个假设支持/反证、采用的最小修复及未能复现的环境。

6. 规则状态问题单独复现：保持 Settings 规则页打开，确认 Agent Ready、全局未暂停、普通规则开启，分别在触控板关闭/开启时从托盘取消勾选 `Enable Input Rules`。记录点击前后 `get_config`、`get_status`（含 `tray.rules_enabled`、`tray.touchpad_enabled`、`tray.paused`、`config_revision`、`suspended`）、事件及实际按钮文本/图标、Settings 总开关和正式状态文案、可控普通规则输出；重新勾选后重复。再用托盘 Pause All / Resume All 与 F12 做对照。源码预期旧版关闭规则后 `suspended` 仍为 false，按钮仍为 Pause；不要把这一预期伪造成实测结果。若正式配置本身未变，先区分提交失败、陈旧 revision 或权限问题。

阶段门槛：已复现维护者问题或提供明确的 `NOT TESTED` / `BLOCKED` 原因与维护者复验步骤；不得在未定位时假装已确认根因。能独立确认的实现缺陷可修复，但必须与实际故障结论分开。

## 5. Stage B · 状态图标渲染修复

### 5.1 非交互状态头的视觉与行为契约

保留母卡第 7 节的既定顺序和语义：

```text
[状态图标] InputFlow — All Active       # 只读状态标题
           Open Settings
──────────────────────────────────────
         ✓ Enable Input Rules
         ✓ Enable Touchpad
           Open Touchpad Manager
           Pause All / Resume All
──────────────────────────────────────
           Exit InputFlow
```

- 普通主题下显示正式状态图标原配色。状态行不可执行命令，不可触发配置写入或打开设置，不能成为默认命令；Open Settings 仍为既有默认项。状态行不应呈现误导用户的可点击/按下反馈，不应因鼠标扫过而导致图标不必要地改变颜色或闪烁。
- 先核对 Win32 原生禁用菜单项对位图和文字的实际绘制行为。优先寻找同时满足彩色显示、不可交互、键盘可访问性和原生菜单约束的最小方案；仅将 `MF_GRAYED` 改为 `MF_DISABLED` 或取消 flag 不等于修复，必须实测其视觉与交互语义。
- 如果标准 item bitmap + 禁用状态不能同时满足要求，记录具体系统限制及替代方案（例如仅限状态头的最小绘制策略、原生文字降级）。整套菜单自绘、增加 UI 依赖、改变状态头交互语义均不在本卡授权内。仅状态头的 owner-draw 如确有必要，也应先说明实现、主题/DPI/UIA/键盘兼容与开销，取得维护者授权再采用；不得私自将其作为默认实现。无法满足正常主题彩色显示时标为 `BLOCKED`，不能自行删掉图标并记 PASS。
- 高对比度延续当前可读性优先方案：原生状态文字可不显示位图，遵循系统前景/背景色。退出高对比度后恢复正常彩色显示。不得强制高对比度用户使用品牌颜色，也不得将该有意降级误报为普通主题 Bug。

### 5.2 通知区 HICON 与菜单位图 HBITMAP

- 分别检查通知区图标加载与菜单位图生成路径；不能仅因 `HICON` 渲染正确就认定从 `GetIconInfo` 取得的颜色位图可直接用于菜单。确定 Alpha 是否存在、是否已预乘、mask 对透明区域的作用，避免重复预乘、错误抛弃 mask 或使用不透明背景。
- 若证据显示需要独立位图转换，优先在托盘线程使用明确格式的 32 位 DIB section（适配原生菜单要求的 BGRA/Alpha），通过受支持的图标绘制或像素转换路径生成。验证透明边缘在深浅背景都无黑边、白边、色块和残影。不要在鼠标移动事件中反复栅格化或创建 GDI 对象。
- 保持六状态和现有主题资源映射，使用实际的状态/主题/DPI 作为缓存键；仅在必要变化时重新生成。高对比度不需要菜单位图时避免不必要生成，但不要破坏正常主题恢复。加载失败提供可诊断信息和安全的既有回退，不应静默使用错误状态图标或新造第七状态。
- 菜单位图的尺寸和通知区图标尺寸若存在不同系统指标，按真实目标 DPI 各自处理；首次注册前尚无通知区矩形时使用受支持的合适 DPI 选择/后续纠正，不能依赖用户重新启动以获得正确尺寸。评估 `LoadIconMetric` 等 API 是否适合现有多显示器上下文，而非强制替换已正确的加载路径。核查进程/线程 DPI awareness 与坐标一致性；避免为托盘修复任意改变整个 Agent 的 DPI 行为。

### 5.3 资源所有权与失败清理

- `HICON`、`HBITMAP`、临时 DC、选择入 DC 的对象、`HMENU` 所有权清晰，所有成功/失败路径均成对清理。共享句柄不得销毁；自有图标 `DestroyIcon`，自有位图 `DeleteObject`，DC 按创建方式释放并恢复原选入对象。
- 保留或改进当前 `Rc` 生命周期保证：弹出菜单存活期间，即使状态或主题更新也不得释放其使用的位图。菜单快照可以在本次打开期间保持稳定，关闭重开必须显示最新状态；命令仍按实际 revision 与权限重验。
- 禁止将 UI/GDI 任务移到输入 Hook 线程；禁止跨菜单跟踪、IPC 或长耗时调用持锁。无常驻新 UI 线程/进程、无新增高频轮询。不要为单纯 tooltip 文字变化无理由反复重建图标/位图。

## 6. Stage C · 菜单交互与 Shell 稳定性修复

1. 检查原生菜单标准 owner/focus 契约。对照 Microsoft Learn 的 `TrackPopupMenu` / `TrackPopupMenuEx` 文档，核实 `SetForegroundWindow` 和菜单关闭后向 owner HWND `PostMessageW(hwnd, WM_NULL, 0, 0)` 的用法，评估替换当前 `PostThreadMessageW(..., WM_NULL, ...)`。保留适当的 `NIM_SETFOCUS` 行为；实体测试 Esc、点击外部、执行命令后焦点分别归还何处，不应抢走刚激活的 Settings/Manager 或正在输入的应用焦点。
2. 检查 `NOTIFYICON_VERSION_4` 与旧版回调差异、鼠标/键盘上下文菜单定位，实际验证主屏、非主屏、负坐标、通知区溢出及屏幕边缘。使用实际通知图标矩形或版本支持的事件位置，失败时合理回退。菜单不得出屏或在鼠标移动时无故重开。
3. `MENU_OPEN` 等防重入标志必须在所有关闭/失败路径恢复；菜单跟踪期间的嵌套消息、主题切换、Explorer 重启、Agent 退出与状态刷新不能造成资源失效、重复菜单、死锁或不可恢复的菜单状态。
4. 原生 hover/highlight、Esc、点击外部、键盘导航、默认项、勾选、禁用项与菜单取消均遵循系统习惯。不吞掉正常输入、不从状态标题发出 `TrayEvent`，取消时不分发任何命令；同一次有效点击只发一次相应事件。
5. tooltip 与通知区继续使用既有 Shell 契约；仅按真实状态/语言/主题/DPI 变化刷新。鼠标扫过无需引入主动刷新、变色或定时器。保留 `TaskbarCreated` 恢复，避免重复图标和失效注册。
6. 保持现有 `TrayEvent`、配置提交与 revision 校验、两项总开关持久化、暂停/恢复、F12、Manager/Settings 单实例及安全退出。若功能回归，作为本卡阻塞项处理，而不是调整验收定义。

参考（执行时核对适用 Win32 文档，而非将链接当成根因证据）：

- [TrackPopupMenu](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-trackpopupmenu)
- [MENUITEMINFOW](https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-menuiteminfow)
- [GetIconInfo](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-geticoninfo)
- [Shell_NotifyIconW](https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shell_notifyiconw)

### 6.1 新增缺陷 · 规则页 Pause / Resume 与 Enable Input Rules 双向同步

**设计决策（本卡建议按维护者报告采用）：** 规则页的快捷 Pause / Resume 改为普通输入规则的独立总开关控制；Settings 的 Agent 状态区保留全局 Pause / Resume，托盘 Pause All / Resume All 和 F12 仍保持母卡第 5.3 节的全局语义。此处是对原规则页全局控制行为的有意调整，而不是修改全局暂停定义。若维护者明确要求保留规则页全局控制，则需另设独立规则控制并确认布局，不能仅伪装标签为 Resume。不得将取消规则勾选实现为全局 pause，也不得让恢复普通规则隐式恢复 Agent 或触控板。

#### 状态与操作契约

| Agent 已确认规则偏好 | 全局暂停 | 规则页按钮（普通规则） | 托盘 Enable Input Rules | 全局控制 |
|---|---|---|---|---|
| 开 | 否 | Pause（暂停输入规则） | 勾选 | Pause All |
| 关 | 否 | Resume（恢复输入规则） | 不勾选 | Pause All |
| 开 | 是 | Pause（偏好仍开；另显示全局暂停，当前无输出） | 勾选 | Resume All |
| 关 | 是 | Resume（偏好仍关；另显示全局暂停，当前无输出） | 不勾选 | Resume All |

- 上表每行均独立覆盖触控板总开关开/关。规则页建议采用明确双语文案 `Pause Input Rules` / `Resume Input Rules`（暂停输入规则 / 恢复输入规则），或保留简短 Pause / Resume 并提供明确作用域的 tooltip、无障碍名称和状态说明；全局按钮明确标记 Pause All / Resume All 或等价 Agent 文案。同步文字、SymbolIcon（Pause/Play）、AutomationProperties.Name、启用状态和点击实际动作，不允许标签与动作相反。
- 全局暂停时可修改规则偏好，但只改变偏好，不解除全局暂停；必须有独立的全局暂停提示及明确恢复全局的现有入口，不能暗示此时普通规则已输出。全局恢复不得自动打开关闭的规则或触控板。两总开关关闭但 `suspended=false` 时 Paused 图标仍符合既有设计，全局命令仍为 Pause All。
- 规则页点击只提交 `input_rules_enabled` 的目标值，使用 Agent 最新正式配置及 revision，经现有校验、原子应用、持久化与读回核对；禁止逐条修改 `rule.enabled`、删除规则、调用全局 pause/resume、直接改 JSON 或将整个未保存草稿顺带应用。优先复用现有 IPC v1 和 Schema v9，无新常驻轮询或控制协议升级。
- 将规则页与 Settings Agent 状态区的点击处理明确分离（或等价的明确作用域处理），从已确认 `AgentStatus.Tray.RulesEnabled` / `LatestConfig.InputRulesEnabled` 获取规则状态。两快照暂时不同 revision 时等待一致的权威快照或明确标记待确认，不从 `RuleCount`、全局 `Suspended`、Paused 图标、局部草稿或乐观翻转推断规则偏好。全局状态仍由真正的 `Suspended` 决定；旧 schema/协议、离线、健康异常与不允许写入时安全禁用规则控制或显示明确不可用原因，不假定默认开启。
- 复用 `AuthorityChanged`、`config_applied`、`status_changed` 与 UI dispatcher，验证托盘→规则页和规则页→托盘自动收敛，以及 Settings 总开关正式状态、窗口/托盘图标和 tooltip 同步。现有 watcher 间隔为 50 ms，并不等于 UI 完成同步的保证。建议正常空闲连接下以 1 秒内确认同步作为本卡验收目标，记录实际时延；无需手动 Reload、切页、重启或关闭重开 Settings。若受真实环境影响不能满足，提供证据并由维护者确认，不静默放宽。菜单已打开的稳定快照仍按 TR10 规则处理。
- 干净草稿自动加载正式状态；脏草稿、打开的 RuleEditor、Manager 或画布编辑不得被覆盖或丢失。对于外部开关变更，保留未提交编辑并明确显示正式/草稿差异；规则页即时操作不得保存其他编辑。可采用有明确字段级冲突检查的安全更新/重基线，或在存在冲突时阻止即时提交、提示用户处理草稿；不得静默覆盖外部更新、自动丢弃、自动整包保存或假装操作成功。过期 revision、失败、超时及快速双端操作按现有核对机制处理，待确认期间禁止重复提交；最终 UI 以已确认 Agent 状态为准。
- 保留母卡的输入安全：关闭普通规则时触控板模式及其快捷键仍可用（若已启用且未全局暂停），保持安全旁路；关闭/恢复过程中无粘滞键、补发或旧动作错投，重启后保留两项总开关偏好及逐规则选择。全局 Pause/Resume/F12 不受本修复破坏。
- 修改前后同时检查真实输出、配置、IPC 快照与 UI，而非只看按钮；补充可自动测试的规则控件状态映射、全局独立性、仅改单字段的提交、冲突/失败及事件收敛测试。若确有额外同步缺陷，记录根因并做最小修复。

## 7. Stage D · 构建与专项实机验收

使用 `PASS / FAIL / BLOCKED / NOT TESTED / INHERITED`，每项记录测试日期、环境、候选 SHA-256/提交及工作树状态、步骤、预期与实际、截图或录像/日志路径。`INHERITED` 只用于未受影响且有明确历史证据的事项；不能把旧候选的 PASS 当作新包实测 PASS。母卡旧 ID 与本卡 `TRxx` 独立。

### 7.1 专项矩阵

| ID | 场景 | 通过条件 |
|---|---|---|
| TR01 | 修改前故障复现及修复后同条件对照 | 正常主题菜单彩色状态头和鼠标扫过问题有前后实机证据；根因与修复对应，不仅凭句柄或静态代码判定。 |
| TR02 | 正常深色主题六状态菜单 | Rules Active、Touchpad Active、All Active、Warning、Error 保留对应源图色彩，Paused 保持设计灰色；状态文字和图标语义一致，无透明瑕疵。 |
| TR03 | 正常浅色主题六状态菜单 | 同 TR02，浅背景选择正确、轮廓清楚，菜单高亮不破坏透明或色彩。 |
| TR04 | 状态标题与真实鼠标悬停 | 每种普通主题至少连续扫过状态头与相邻项 50 次（人工或受控实体指针路径，记录方法），不异常变色、闪烁、残影、消失、位移或卡住；点击状态头不执行任何命令，不出现误导的可操作态。 |
| TR05 | 原生键盘、取消与焦点 | 键盘打开、方向键、Enter、Esc、点击外部及再次打开均正常；状态头不成为可执行项，Open Settings 默认项保留；焦点正确归还，取消不执行命令、不吞后续输入。 |
| TR06 | 通知区图标及 tooltip | 六状态真实通知区像素与源图语义一致；tooltip 双语正确，连续移动时正常显示/消失，不发生异常刷新；与本次菜单快照、最新状态一致。 |
| TR07 | 主题与高对比度 | 同一实例深→浅→深、多轮切换、主题读取失败回退 dark；黑色及浅背景高对比度文字清楚，允许无菜单位图；退出后彩色图标恢复，无设置残留。 |
| TR08 | DPI 与实际小尺寸图标 | 100%、125%、150%、200% 分别实测通知区和右键菜单；首次启动、缩放变化后尺寸/清晰度/布局合理，无裁切、重叠或重复图标。 |
| TR09 | 通知区溢出及多屏 | 主任务栏与折叠托盘、屏幕边缘、可用的不同 DPI/负坐标多显示器，定位合理，hover/取消/再开正常。 |
| TR10 | 菜单打开中状态或外观变化 | 通过真实已提交状态变化/受控场景切换；句柄在跟踪期间有效，无崩溃/重入；关闭重开显示最新状态，过期命令按 revision 重验。 |
| TR11 | Explorer、会话与进程生命周期 | 经授权进行 Explorer 重启、锁屏/解锁、睡眠/唤醒；图标重新注册且唯一，菜单/tooltip 恢复，退出/重启无长期幽灵图标、孤立模式或粘滞输入。 |
| TR12 | 两项开关、Pause/Resume/F12 与输入安全 | 勾选、真实偏好和状态一致，暂停期间改开关及恢复正确；普通键鼠、触控板模式与安全释放无回退，Touch Click 默认关闭。 |
| TR13 | Settings / Manager 与双语命令 | 冷启动、已有窗口、最小化复用、双击、禁用 Manager 及退出正确；不丢草稿、不重复启动；en-US/zh-CN 状态标题、菜单和 tooltip 正确。 |
| TR14 | 资源与交互压力 | 同环境修改前后至少 100 次菜单打开/关闭（包含实体鼠标、Esc 与点击外部），反复主题/状态切换及空闲/混合输入观察；无持续 GDI/USER/句柄/内存单调增长、无异常 CPU/输入回退。 |
| TR15 | 故障安全与恢复 | 在隔离条件下覆盖图标/位图加载或设置失败、菜单创建失败、取消、注册恢复等受影响路径；错误可诊断、资源释放、未错误执行命令；恢复后再次打开正常。 |
| TR16 | 实际便携 ZIP 与自动化回归 | 使用修复后的包从含空格/中文路径、不同工作目录经 Launcher 启动；运行资源和许可完整，图标及菜单真实复测通过，无新增运行依赖；构建及相关自动化通过。 |
| TR17 | 新增故障复现及托盘→规则页 | 修改前后同构建条件对照；Settings 规则页保持打开，触控板关闭及开启两种情况下取消/重新勾选普通规则，按钮、图标、无障碍名称和正式状态自动变为 Resume/Pause 对应值，无需 Reload、切页或重启；记录已确认 revision、实际输出及同步时延（正常连接目标 ≤1 秒）。 |
| TR18 | 规则页→托盘与全局独立性 | 规则页 Pause/Resume 实际只关闭/开启普通规则，托盘复开勾选与正式状态一致；覆盖两总开关四组合 × 全局暂停/未暂停，包含 F12、两开关关闭时 Pause All、暂停中改偏好和恢复；触控板偏好及逐规则选择不改变，普通规则输出与真实状态一致，无粘滞输入或补发。 |
| TR19 | 草稿、快速双端操作与提交失败 | 干净草稿自动更新；存在未保存规则/设置/Manager 编辑时保留编辑，清楚显示正式与草稿差异；规则页即时操作不提交无关草稿，过期 revision/冲突/拒绝/超时不误报成功、不覆盖较新配置；快速交替托盘与 Settings 后两端收敛至 Agent 最终确认状态。 |
| TR20 | 重连、重启及双语可访问性 | 规则偏好重启持久化，重连或事件缺口后自动刷新；离线/不支持/忙碌期间安全禁用或明确待确认，不误导；en-US/zh-CN 规则页与 Agent 全局按钮作用域、标签、图标、tooltip/无障碍名称一致；新便携包实机复验 TR17–TR20。 |

Warning/Error 必须由可追溯、隔离且符合既有语义的真实状态或受控测试注入产生。若 Agent 已完全退出，不能要求其继续显示 Error；若只有测试 harness 能构造该状态，单独标记为受控呈现验证，不能代替正式包端到端实测。不得人为破坏用户生产 Hook、IPC 或配置。主题读取失败和不可用硬件环境也应使用安全可复验方式；无法覆盖则如实标记，不编造结果。

### 7.2 资源与性能取证

- 复用母卡同环境采样方法，记录 CPU 累计时间差、工作集/私有字节、进程句柄数、线程数、GDI/USER 对象，预热前后及每批操作关闭菜单后的样本；至少 100 次菜单循环，分批观察趋势。建议增加至少 5 分钟空闲、5 分钟正常鼠标/键盘混合使用，以及多轮主题/状态切换观察；记录实际时长和样本。
- 旧母卡的 `target/acceptance/artworks-integration/` 和 `target/acceptance/theme-acceptance/` 为历史证据；如当前检出没有这些本地文件，明确缺失，不伪造。不将不同构建、不同硬件的数字直接当作同环境性能对照。
- 新证据建议放 `target/acceptance/tray-icon-rendering/`（按现有忽略规则）；记录关键像素截图、异常视频或帧、日志及路径。需长期保留的少量脱敏证据按仓库文档治理存入归档 evidence/assets 目录，避免将整个 target、ZIP 或用户私有配置加入 Git。
- 不设置没有基线依据的绝对性能阈值；若新增开销明显，记录量化差异与原因，优先消除高频分配/重绘，再由维护者确认。测试结束恢复系统主题/DPI、隔离配置及进程状态。

### 7.3 构建与测试要求

以仓库真实入口为准，至少执行或明确记录无法执行的原因：

- Rust `cargo fmt --all -- --check`、`cargo test --workspace`、`cargo clippy --workspace --all-targets -- -D warnings`（核对现行项目严格 Clippy 参数及 Windows target）；为实际改动增加适当测试，覆盖资源选择、转换/所有权失败路径、状态标题命令拒绝或菜单事件行为。纯函数测试不能替代桌面像素或交互试次。
- `scripts/test-artworks.ps1`、现有 Rust/WinUI 联合构建、C# Core/Protocol（含规则控制状态映射、独立总开关与全局暂停、单字段提交、草稿冲突及事件同步相关新增测试）、双语 localization smoke；复用现有 `scripts/build-windows.ps1` 和 `scripts/package-release.ps1`，以实际脚本参数构建本地候选并验证 PE 资源、随包法律文件及运行资源。若使用 `-SkipRestore`，确认本地环境已满足依赖。
- 从新解压包启动，记录包大小、SHA-256、版本、架构、工作树来源、实际运行进程路径及测试命令退出码，避免误测旧 Agent。此次是专项本地候选，不是联合验收卡最终冻结候选。
- 执行 `git diff --check` 及文档治理规定的 `rg` 路径检查。涉及系统主题切换、锁屏、睡眠、Explorer 重启及故障注入须获操作者授权；无法安全执行时给出人工步骤和预期，保留 `NOT TESTED`/`BLOCKED`。

## 8. Stage E · 母卡剩余事项核对与联合结项

本卡不是用一个视觉修复替代整个母卡的验收。根据母卡实际记录逐项归纳最终处置，并链接本卡证据：

| 母卡 ID | 收尾处理 |
|---|---|
| B01–B04 | 保留历史授权、SVG 元数据、导出及 PE 审计的既有证据；核对维护者品牌政策审阅、非正式图形来源限制、Inkscape 编辑以及 Alt+Tab/固定或分组任务栏实际覆盖。TR02–TR09 补足受影响图标渲染，不要求无故重做已完成许可。 |
| S01–S07 | 核对 TR10、TR12–TR13、TR15、TR17–TR20 与母卡已有证据；明确实体安全释放、受控 IPC 降级/致命故障、快速双端提交和 Manager 草稿剩余试次。与渲染无关且未关闭的事项不能悄悄变为 PASS。 |
| T01–T05 | 以 TR01–TR15 补齐主题、真实 Shell 像素、键盘、溢出、多 DPI、会话恢复、性能及焦点；对所有受影响历史结论重新核验。 |
| A01、D01、P01–P02 | 保持双语 About、法律入口、README、包内文档、构建与便携契约；核对 Narrator 等既有覆盖缺口，TR16 提供新包证据。最终冻结后的完整输入和发行回归仍由联合验收卡执行。 |

联合结项门槛：

1. 用户报告的情况 B 修复并经 Windows 实机证实，普通主题彩色状态头与非交互语义同时满足；真实悬停问题和可复现的焦点/取消异常关闭。新增规则页 Pause / Resume 不同步缺陷必须完成 TR17–TR20 实机验收，规则页与托盘双向操作一致，全局暂停、F12、草稿保护与实际输入安全无回退。若维护者报告的故障仍存在或无法复验，保持本卡活动，不得单方面结项。
2. 专项必要回归通过，无未处置的发布阻塞缺陷；所有未覆盖环境、系统限制、母卡残余事项列明当前结果、风险和复验方式。仅维护者可明确接受非阻塞限制，或将特定尚未完成事项交给联合验收卡，须列出其新验收 ID/责任与门槛，不得丢失开放项。品牌政策审阅不由技术测试替代。
3. 按“先记录、再状态、再 README 摘要”的治理顺序更新两份记录与当前状态。历史 FAIL、旧候选哈希及原始结果原样保留；可追加更正或后续证据，不覆盖历史事实。若维护者尚未确认，在记录中写明等待确认的具体事项，不执行归档。
4. 交付变更文件、根因证据、最终方案及为何未采用其他方案、实际测试结果、资源开销对比、未执行项目与限制、需维护者操作的实机验收步骤、后续候选冻结建议。

## 9. 两张任务卡及记录联合归档（仅在第 8 节门槛满足后）

沿用现有 `docs/archive/artworks/` 里程碑，并按项目既有 `tasks/` 与 `records/` 结构共同归档。保留该目录下已有的历史 `INPUTFLOW_ARTWORKS_PROPOSAL.md`，不覆盖。

| 活动文件 | 归档位置 |
|---|---|
| `docs/tasks/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md` | `docs/archive/artworks/tasks/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md` |
| `docs/tasks/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md` | `docs/archive/artworks/tasks/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md` |
| `docs/records/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md` | `docs/archive/artworks/records/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md` |
| `docs/records/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md` | `docs/archive/artworks/records/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md` |

- 移动文件而非复制出两份。归档文档添加历史快照提示，修正母子卡、记录及相对资源链接。正文中历史命令与当时的路径可保留并说明其语境。
- 更新 `docs/archive/README.md` 的 artworks 索引，可新增 `docs/archive/artworks/README.md` 作为联合结项入口（若有实际导航需要）。索引需明确两个任务、两份记录以及已接受限制。
- 检索 `docs/README.md`、`docs/status/CURRENT_STATUS.md`、`docs/planning/RELEASE_ROADMAP.md`、现行美术提案、资源清单、双语 README/用户指南、`docs/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md` 及其他活动文档中所有旧链接，一并更新。不得把归档文件继续当活动任务入口。
- `TOUCHPAD_INTEGRATED_ACCEPTANCE.md` 保持在 `docs/tasks/`；将其品牌前置任务引用改为归档结论和证据，保留所有发行验收约束与尚需执行的试次。`docs/records/TOUCHPAD_INTEGRATED_ACCEPTANCE.md` 继续作为活动记录，不归档、不删除、不重置历史。
- 当前状态应明确品牌和托盘任务结项、已接受限制、下一步从集成修复后的干净提交重新编译打包、冻结 v1.0.0 候选并完整回归。旧冻结包成绩不能转记新包。只有维护者批准才创建正式 tag、推送和 GitHub Release。
- 最后检查活动目录没有两张已完成任务或记录的重复副本，所有非历史链接有效，文档治理检查和 `git diff --check` 通过。若归档条件不满足，两卡及记录一并留在原活动路径，仅交付已完成修复和实际证据。

## 10. Codex 最终报告格式

按以下顺序报告实际执行结果，不仅输出计划：

1. 修改前故障复现（状态、环境、实际截图/录像）与根因结论；若有多个根因或未确认项，分别标明。
2. 修复方案、涉及文件、保持不变的行为、是否涉及特殊绘制及维护者授权情况。
3. TR01–TR20 的实际结果（单列新增规则页缺陷的源码根因、控件作用域调整、双向状态与输出证据、草稿/冲突验证）、命令、候选来源/哈希、自动化与人工证据，以及资源/性能前后对照。
4. 母卡 B/S/T/A/D/P 项的最终处置、剩余覆盖缺口、已接受限制或联合验收中的明确交接条目。
5. 文档和归档操作结果（已归档 / 待维护者确认 / 因阻塞保留活动），链接对应证据。
6. 联合验收下一步建议：重新冻结并运行正式候选回归；不得宣称已经发布。
