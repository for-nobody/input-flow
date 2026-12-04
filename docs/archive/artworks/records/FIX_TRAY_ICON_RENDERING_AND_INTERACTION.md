# 托盘图标渲染、菜单交互与规则控制修复记录

> 历史执行记录 · 2026-12-04（Australia/Brisbane）经维护者确认归档。
>
> [专项任务](../tasks/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md) · [品牌集成记录](ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md)

## 基线

- `main` 与本地 `origin/main` 均为 `653cac21bf350752a4979c37fc5d0e3cc7621252`。开工时仅专项任务卡未跟踪。仓库和上级目录未发现适用的 `AGENTS.md`。
- 现存主题包 ZIP 的 SHA-256 为 `302FF8B2A901B2F5072E7B1682D41051EDA3F1C9CD9767AAE47EF86AD7ABB358`，清单标记基础提交 `33efaff`、`worktree_dirty=true`。它与旧冻结候选 `d4e74c2` 的证据分别保留。
- 操作者授权正常退出上轮主题包测试实例，以及临时切换并恢复主题、高对比度和缩放。测试保留日常用户配置，使用隔离目录。

## 修改前证据

- 历史 `target/acceptance/theme-acceptance/desktop-79b6f362/dark-menu.png` 中，`All Active` 菜单状态行的图标呈近白色轮廓。该截图来自同一现存主题包的原生菜单，具体绘制原因需对照验证。
- 规则页和 Agent 状态区当前共用全局处理函数。规则页按钮读取 `AgentStatus.Suspended`，而托盘的 `Enable Input Rules` 走带版本核对的 `input_rules_enabled` 配置提交。两条路径的作用域不同。
- 用旧包重新在 96 DPI 观察深、浅外观和黑色高对比度，恢复后核对原外观及配置哈希。证据 `target/acceptance/tray-icon-rendering/desktop-decdcce6/`。
- 从同一旧 ZIP 的隔离副本复现 TR17。触控板关闭和开启时，托盘取消勾选均提交了新 revision，规则数 1 → 0，`suspended=false`，规则页 UIA 仍为 `Pause Agent`。重新勾选后规则数恢复为 1。见 `desktop-rules-20110839/results.json`。旧包的警告状态图标区在受控扫过前后均为 0 个有明显色度的像素。首次过快重开菜单触发了预期的旧 revision 拒绝，证据保留在 `desktop-rules-f040d83b/`。
- `native-comparison-dark.png` 记录独立 Win32 测试窗的实际菜单像素。`GetIconInfo` 颜色位图在灰显项上出现失色和轮廓瑕疵，在启用项保留部分颜色但仍有透明边缘问题。`DrawIconEx` 渲染到可控 32 位 DIB 后，启用项保持颜色和透明边缘，`MF_GRAYED`、`MF_DISABLED` 和灰显项的自定义勾选位图均被原生菜单灰化。普通菜单位图的灰化由禁用态系统绘制触发。独立试次保留在同一证据目录。

## 实施决定

- 经操作者授权试用了 `HBMMENU_CALLBACK`，但 `native-comparison-callback.png` 和 96 DPI 专项试包确认，禁用项回调仍经系统灰度遮罩，且菜单转用经典绘制。独立整行 owner-draw 探针能保留颜色，但需要接管状态行文字和读屏名称。操作者随后明确选择暂时只显示状态文字。交付移除状态行位图及绘制回调，各主题使用原生只读文字，通知区继续显示正式品牌状态图标。原任务的彩色状态图标要求延期，按本次确认的文字方案取证。
- 菜单结束后向 owner HWND 发送 `WM_NULL`，取消且前台仍属 owner 时归还通知区焦点。状态更新改为 owner 窗口消息，菜单跟踪期间继续处理通知区更新，本次菜单使用打开时的状态快照。解码 v4 和旧版通知回调，使用通知区矩形或事件位置作为定位依据。 [Microsoft TrackPopupMenu](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-trackpopupmenu) · [Microsoft Shell_NotifyIconW](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shell_notifyiconw)
- 普通规则按钮从同一 revision 的正式配置及状态快照取得偏好，立即提交该字段。Agent 状态区根据全局暂停显示「暂停全部」或「恢复全部」。若外部正式变更仅涉及规则总开关，更新已保存基线，保留其他草稿；共同发生其他配置变更时保留现有冲突流程。

## 构建与取证产物

- 普通用户交互桌面为 Windows x64 build `26300.9974`。早期专项包在线窗口启动时触发 `0xc000027b`。分步诊断将退出定位到未连接状态使用 XAML 属性资源键的位置，改用独立字符串键后通过同环境启动复验，并补入断线状态的双语运行时冒烟。诊断包和早期截图均保留在 `target/acceptance/tray-icon-rendering/`。
- 交付本地包为 `text-menu-candidate/InputFlow-1.0.0-win-x64.zip`，12,506,482 bytes，基础提交 `653cac2`，专项工作树产物。ZIP SHA-256 为 `E55005BB405EB257B6E0467BA03C0B4C6E491069842403F819C64C0F82DBE1D5`。同目录 `SHA256SUMS.txt` 和包清单用于识别试次。
- 完整 `scripts/package-release.ps1 -SkipRestore` 退出 `0`，见 `build-text-menu.log`。Rust fmt、workspace 227 项通过／1 项默认略过、严格 Clippy、81 帧美术检查和三个 PE 图标组均通过。C# 协议 7 项、Settings Core 29 项、618 个双语资源键、156 个 `x:Uid`、WinUI Debug／Release、开发及包内双语冒烟和实际启动器预检均通过。

## 实际桌面与 IPC 复验

- 中英文从带空格和中文的 ZIP 解压目录通过 Launcher 启动，工作目录为仓库根。`desktop-rules-b8ab66ae/` 和 `desktop-rules-91560298/` 分别留有英文、简体中文结果，两次 Agent 均经托盘退出 `0`。
- 两项触控板偏好各覆盖一次托盘关闭／重开普通规则，共八次跨语言变更。两轮规则页即时操作各在全局暂停中切换普通规则两次。IPC 正式配置、状态 revision、磁盘偏好、托盘勾选和按钮作用域一致。12 次按钮确认用时 **43.5–313.1 ms**。逐条规则的未保存关闭在 UI 中继续存在，磁盘上的逐条规则保持启用。
- 打开菜单后通过 IPC 提交新触控板偏好，本次菜单条目及勾选保持打开时的快照。从该菜单发出的过期命令未覆盖新配置。两种语言分别对状态标题和相邻条目受控扫过 50 次，标题区首尾 PNG 各自校验一致。点击只读状态行未改变配置 revision 或全局暂停。Open Settings 的默认项 ID 为 `1001`，状态标题没有位图。
- 96 DPI 深色、浅色、返回深色及黑色高对比度下本机原生菜单均显示状态文字，通知区图标持续注册。`desktop-2160f1c3/` 保存原始菜单截图、Settings 图标、外观恢复和配置未变的读回。真实通知区像素、浅底高对比度及样式读取失败仍需覆盖。
- 同一桌面各做 100 次程序化开关菜单。旧包约 9.79 秒、CPU 1.219 秒，收尾为 244 个句柄、11 个线程、15 个 GDI、25 个 USER。文字包约 9.58 秒、CPU 1.094 秒，收尾为 246 个句柄、11 个线程、14 个 GDI、25 个 USER。文字包预热后私有字节为 3,821,568，工作集为 22,421,504，后四组样本稳定。不同取消方式及实体混合输入另取证。
- `manager-695b9238/results.json` 复验原生菜单命令、Manager 冷打开与最小化后的同窗口复用、主窗单实例及托盘退出 `0`。`live-482a7216/` 复验真实 IPC `--live`、`--live-panel`、`--live-closeout`，覆盖布局保存读回、连续外部写入后的过期确认，以及断线重连后清除旧录制并接受新录制。
- `persistence/results.json` 记录两个独立进程的 IPC 实测。第一个 Agent 以 expected revision 保存普通规则总开关为关，第二个 Agent 读回开关为关、逐规则选择仍开启、全局暂停为否，启用规则数为 0。

### 操作者实体试次

专项 ZIP 独立解压，使用 `field-30a6f153/` 中的隔离配置和目标窗。Agent PID `20188`，目标 PID `10252`，96 DPI，目标未提升权限。

| 试次 | 结果与证据 |
|---|---|
| 实体 F12 与普通规则 | `PASS`。操作者依次长按 F8、F12 暂停后再长按 F8、F12 恢复后再次长按 F8，左框为 `cc`。首次及恢复后各有一对带 `0x494E5055` 的 C 按放，中间暂停段只向目标交付实体 F8。见 `target.log` 4–31 和 Agent 日志的暂停、恢复及 `2/2` 输出。 |
| 锁屏／解锁 | `PASS`。操作者确认真实锁屏解锁后，托盘菜单可打开，状态为只读文字，Esc 可关闭。首次长按 F8 在原目标的左框输出一次 `c`，得到 `ccc`。原 Agent PID 和进程创建时间保持。见 `target.log` 32–38。 |
| S0 睡眠／唤醒 | `PASS`。Kernel-Power 506 与 507（Record ID `13033`、`13038`）相隔 1.149 秒，见 `power-events.json`。操作者确认唤醒后托盘菜单正常。首次长按 F8 仅输出一次 `c`，左框为 `cccc`，Agent 与测试窗继续使用原进程。见 `target.log` 39–44。 |
| Explorer 重启 | `PASS`。Explorer PID `10468 → 14904`，Agent PID 仍为 `20188`，进程创建时间一致。`Shell_NotifyIconGetRect` 返回成功，操作者反馈图标和菜单正常。随后长按 F8 输出一次 `c`，左框为 `ccccc`。见 `explorer-after.json` 和 `target.log` 45–51。 |

`resources.csv` 记录这组约 338 秒的会话，包含等待与实际操作。末尾样本观测 509 个事件、5 批成功输出，
回调 P95 118 µs、最大 2,887 µs，0 次输出失败或丢弃。隔离 Agent 在托盘退出时确认累计 5 批输出、0 次失败或丢弃，
测试进程均已关闭。这段采样不计为连续混合负载或正式长测。日常配置没有用于试次。

### 矩阵与剩余范围

| 项目 | 专项包的当前结果 |
|---|---|
| TR01–TR03 | `PASS` · 已复现旧菜单失色并通过对照确认 Windows 禁用项的绘制限制。按维护者决定验证了普通深浅主题原生文字。六状态彩色菜单图标延期。 |
| TR04–TR05 | `PASS` · 中英桌面受控鼠标扫过、点击只读标题和默认命令，操作者实体 Esc 可关闭。`NOT TESTED` · 浅色主题下完整扫过、外点焦点以及键盘完整导航矩阵。 |
| TR06–TR07 | `PASS` · 深、浅、黑色高对比度切换后通知区图标持续注册，96 DPI 文字菜单可读，外观恢复。`NOT TESTED` · 六状态通知区像素、tooltip 全量、主题失败回退及浅底高对比度。 |
| TR08–TR09 | `PASS` · 96 DPI（100%）单屏菜单。`NOT TESTED` · 125%、150%、200% 缩放、混合显示器及混合 DPI、负坐标与通知区溢出。Windows 显示页的缩放下拉在本次自动化读取中为禁用状态。 |
| TR10 | `PASS` · 打开期间快照保持，重开见当前偏好，旧 revision 命令被丢弃。 |
| TR11 | `PASS` · 实体锁屏、S0 睡眠和 Explorer 重启的普通规则与托盘恢复。`NOT TESTED` · 激光笔或虚拟面板活动、持触及长时睡眠分支。 |
| TR12 | `PASS` · 两个偏好独立、全局暂停期间两向开关操作、实验 Touch Click 默认关闭及实体 F12 和长按规则。`NOT TESTED` · 各活动触控板模式和所有持触安全释放。 |
| TR13 | `PASS` · 双语原生文字、Settings 单实例、Manager 冷打开及最小化复用、托盘正常退出。其余实体入口见母卡。 |
| TR14 | `PASS` · 同环境 100 次原生菜单循环的程序化子集。`NOT TESTED` · 含所有取消方式、反复切换外观及长时混合负载的完整压力项目。 |
| TR15 | `PASS` · 已覆盖取消、过期命令和错误提交的确定性检查。`NOT TESTED` · 实机强制加载、菜单创建及系统注册失败分支。 |
| TR16 | `PASS` · 联合构建、资源与许可审计、隔离便携 ZIP 双语桌面及真实 IPC。 |
| TR17 | `PASS` · 同一环境复现旧按钮错误并验证两种语言、触控板开关两态的自动同步，全部低于 1 秒。 |
| TR18 | `PASS` · 新包双向切换、全局按钮分离、暂停中修改及实体安全旁路子集。稳定规则的扩大输入矩阵与触控板输出需联合验收。 |
| TR19 | `PASS` · 双语脏草稿与唯一字段读回、过期菜单拒绝、超时核对自动测试。`NOT TESTED` · 所有 Manager 编辑器及连续双端快速操作的 Windows 矩阵。 |
| TR20 | `PASS` · 双语 UIA 控件、规则偏好跨 Agent 重启、不可用态双语冒烟及程序化断线重连。`NOT TESTED` · 全部断线和故障组合以及实际 Narrator。 |

### 归档决定

维护者于 2026-12-04 确认联合归档两张任务卡及两份记录。多 DPI、混合显示器与实际 Narrator 朗读明确标记为 `NOT TESTED`，其余未测分支沿用上表。品牌政策正文仍待单独审阅。

专项包证据对应本记录的 ZIP。后续从纳入修复的干净提交重新冻结 v1.0.0 候选，进入[便携发行与联合验收](../../v1.0.0-release/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)。历史 C02 `FAIL` 保留。
