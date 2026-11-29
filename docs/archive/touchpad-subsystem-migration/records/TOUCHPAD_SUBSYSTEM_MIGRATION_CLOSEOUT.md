# 触控板子系统迁移收尾执行报告

> 历史执行记录 · 2026-11-30（Australia/Brisbane）
>
> 维护者已授权结项并转入防误触阶段。未测分支和已知边界保留原判定。

## 开工基线

- `main` 与本地 `origin/main` 均为 `d4aeac9a41284a5bc3b0dec0b5f2de2a2b870c77`。开工时只有维护者新增的收尾、防误触和联合验收三张任务卡未跟踪。仓库和上级目录未发现适用的 `AGENTS.md`。
- 开发机为 Windows 11 x64 `26200.9974`。原迁移在本机使用 Rust MSVC x64 `1.98.1` 和 .NET SDK `10.0.404`。本轮沿用隔离工具链，二进制、设备及配置证据按实际试次记录。
- 上一轮桌面启动留下仓库内空规则配置的 Agent。后续试验以同一时间只有一个 Agent 为条件。日常配置与系统触控板设置由维护者控制。
- [收尾任务卡](../tasks/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md)规定本轮口径。[原迁移任务](../tasks/TOUCHPAD_SUBSYSTEM_MIGRATION.md)和[原执行记录](TOUCHPAD_SUBSYSTEM_MIGRATION.md)保留历史结果。防误触、联合验收和品牌美术由各自阶段处理。

## 保存、连接与关闭关系

```text
Agent（正式内存快照、验证、原子保存与热应用）
  ↕ Named Pipe v1（控制与事件各一条连接）
MainWindow 持有 AgentConnectionCoordinator
  ↕ 读回
MainPage 持有 DraftSession（正式基线 + 共享草稿）及 ConfigSaveService
  ↔ 同进程 TouchpadManagerWindow / TouchpadManagerPage
      ↔ PanelCanvasWindow（局部几何、撤销和写回）
```

主窗与 Manager 在等待对话框或 Agent 前占用共享操作入口。画布先写回共享草稿，再由任一窗口发起正式应用。关闭流程先收集局部编辑的处理决定，再批量校验和写回画布。录制 UI 意图和 Agent 录制会话分别跟踪，主窗关闭后由协调器释放连接。

## 原矩阵与本轮试次

| 原验收场景 | 收尾 ID | 继承证据及需复核处 |
|---|---|---|
| 默认关闭、升级、启用后重开 | M01、M07 | INHERITED，`d4aeac9` 原窗口集成覆盖默认开关、正式读回和重开。补应用失败及真实旧 Agent 能力。 |
| 重复打开 Manager、从两窗应用 | M02、M05 | INHERITED，原窗口集成覆盖单 Manager 和双窗提交。补托盘路径与实际重启。 |
| 并发应用、失败及外部修改 | M02、M03、M04 | INHERITED，Core 覆盖忙碌及失败保留。补真实外部写入、再次修改、离线和超时后核对。 |
| 画布两级保存、焦点和写回时序 | M02、M06、M08 | INHERITED，原窗口及双语现场记录覆盖几何读回和返回焦点。补受影响路径与 Narrator。 |
| 总开关关闭时多画布的逐项决定 | M01、M06 | INHERITED，双语实窗覆盖存入／取消、存入／放弃及尚无 `XamlRoot` 的路径。 |
| 窗口生命周期、托盘、连接与草稿 | M04、M05 | INHERITED，原窗口集成覆盖应用退出及同 Agent 重开。补断线及真实托盘。 |
| 实际配置、录制、设备、锁屏及双语 | M08～M11 | INHERITED，原现场记录覆盖窄窗、部分焦点、面板轻触及两次锁屏恢复。补完整键盘路径、实际朗读、触控点击、激光笔和录制。 |

历史日志及适用范围见[原执行记录](TOUCHPAD_SUBSYSTEM_MIGRATION.md)。本轮的 PASS 单独取证。

## 本轮复现与修复

| ID | 原因假设与实际复现 | 方案与修复 |
|---|---|---|
| M03 | 假设覆盖确认将基线检查完全跳过。基线 Core 连真实 Agent，第二客户端依次提交短触阈值 220、230 ms。220 ms 被识别为首次冲突，230 ms 在确认前已提交。旧确认返回 `Applied`，正式参数变为草稿中的 210 ms。 | 将确认绑定到首次冲突读到的正式配置。重新获取并对照该版本，通过校验后在应用前再次读取。再次冲突保留草稿及 Agent 最新配置，双语提示要求重新确认。协议 v1 的最终读取和写入仍是独立请求，沿用现有并发边界。 |
| M04 | 假设重连废弃旧事件流时漏掉了该流上的录制终态。基线真实 Agent 开始录制后重连。Agent 因原控制客户端断开而取消会话 1，协调器仍报告活动会话 1。 | 在替换连接时先废弃旧录制，再关闭旧控制与事件连接。排队的页面更新在 Dispatcher 运行时取当前连接状态。保留 Agent 的控制连接所有权与断连清理。 |

基线证据为 `target/migration-closeout/baseline/reproduction.log` 和同目录 `InputFlow/agent.log`。
这两次复现使用正式 Named Pipe、空规则和关闭的触控板总开关，未注入物理输入。

## 现场操作步骤

每组选用同一轮的隔离配置、Agent 及专用双框。先确认托盘只有本次试验实例，记录正在使用的语言与 Windows
单指轻点值、活动窗口和试次时刻。屏幕朗读、锁屏、睡眠、设备连接与实体触控板动作由操作者执行。

| 场景 | 操作者步骤与预期 |
|---|---|
| M05 托盘 | 保存或放弃隔离草稿，关主窗。从托盘两次选择 **Open Settings**，第二次应激活同一个主窗。打开 Manager 两次应只有一个 Manager。关主窗后 Agent 仍在，重开的主窗读回已应用配置。Agent 换代后重复此流程。 |
| M08 键盘与 Narrator | 在 Settings 分别选择英语及简体中文并重开，记录原语言选项，完成后恢复。将主窗及 Manager 缩窄到约 600 DIP。用 Tab／Shift+Tab、Enter 和 Space 遍历总览、触控点击、激光笔和面板，折叠后重走侧栏。亲自启动 Narrator，记录读到的标题、导航、开关和参数。应用一次有效改动及一份有重复快捷键的草稿，核对忙碌、冲突和失败朗读。打开画布、保存到草稿后继续按 Tab，核对返回原布局和编辑按钮。 |
| M09 触控点击 | 从 **触控点击** 页开启，记录短触、长触和移动阈值，应用后关 Settings。光标对准双框左边的文字区域，用一次短触、两次短触、约 0.7 秒静止接触和物理按下拖选分别验证。按 F12，轻触一次时输出计数应保持，再按 F12 恢复。若维护者同意改变 Windows 单指轻点，由其手动开启后复验保护状态，然后手动恢复初始值并读回。 |
| M10 激光笔 | 从 **演示激光笔** 页启用，编辑并保存预设，先选择相对移动，应用后关 Settings。在目标前双击左 Ctrl，左 Alt+3 选画笔，在两个位置分别落指、划线、抬手。左 Alt+4 进入临时鼠标后再按一次恢复，核对笔迹保留。左 Alt+5 清屏，双击右 Ctrl 退出。再应用绝对移动，用触控板两个远角验光点位置，并验证 F12 停止后可恢复。若有外接鼠标，在两种状态各移动一次。 |
| M11 录制和锁屏 | 分别在普通「同键双击」、面板和激光笔快捷键编辑器中录一个普通键，核对物理或逻辑身份。另一次录制按 Esc，另一次按 F12，观察取消和紧急暂停。把一个隔离快捷键改为已使用的快捷键并尝试应用，核对双语冲突提示后撤回。面板绑定保留 F9，目标左框空白时双击 F9、板面左下轻触一次。分别以手指离板和保持接触执行 Win+L，第二种在锁屏后松手。每轮解锁后先看零新增，再第一次双击 F9、左下新轻触一次，最终左框 `aaa`、右框空。Esc 退出面板。 |
| 睡眠、物理断连与硬件边界 | 睡眠复验使用隔离 Agent 和前台双框。在面板可用时记下输出计数，操作者从系统电源菜单选择睡眠，唤醒后先检查旧接触未输出，再双击 F9 并新轻触一次。可拔插设备按联合验收任务排期，先记设备与输出计数，再手动断开、等待 Agent 显示设备不可用、重连并验证必须由新接触开始。内建且无法安全拔除的设备保留待测。 |

## 本机联合构建

将开工提交与本轮源码改动复制到 `target/migration-closeout/src/`，避免覆盖现场运行的 Settings。
使用本地 NuGet 缓存分别 restore Debug 和 Release，随后执行
`powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/build-windows.ps1 -SkipRestore`。
Rust `1.98.1`、.NET SDK `10.0.404` 与 Visual Studio 18 Build Tools x64。

| 检查 | 结果 |
|---|---|
| Rust fmt、串行 workspace tests、严格 Clippy、调试 Probe、Release Agent | PASS。211 项通过，交互覆盖层在工作区默认筛选中跳过。 |
| WinUI Debug／Release | PASS。两组都是 0 警告、0 错误。 |
| C# Protocol、Settings Core、资源检查 | PASS。协议 7 项，Core 25 项（含确认后变更的回归）。580 个双语资源键、148 个 `x:Uid`。 |
| WinUI 原生双语本地化 | PASS。Debug／Release × en-US／zh-CN 四组冒烟。 |
| Rust 交互覆盖层 | PASS。在用户交互桌面单独运行 `--ignored --exact platform::presentation::overlay::tests::interactive_overlay_updates_and_preserves_foreground`，1 项，退出 0。 |

日志为 `target/migration-closeout/restore.log`、`verify.log` 和 `interactive-overlay.log`。

## 01:06 起 · 交互桌面与实体设备

运行路径、SHA-256、试次前配置哈希和进程身份见 `target/migration-closeout/field-d1d09ef0/meta.json`。
现场使用 `d4aeac9` 的 Release Agent 与 Release Settings，Windows `26200.9974`，Precision Touchpad 一台，
有效面 `126.9 × 71.2 mm`，Windows 单指轻点读数为 `0`。Agent 使用隔离的 Schema v8 对角布局、空普通规则。
`mode-samples.ndjson` 采样实际模式和计数，`target-messages.log` 只针对专用双框。次序与时间均为布里斯班时间。

| 场景 | 实际机器读数 | 覆盖状态 |
|---|---|---|
| M11 面板与锁屏 | 01:07:29、01:07:46、01:08:02 各有一个带 Agent 标记的 A 按放对及一个 `0x61` 字符，三次都投递左框。两次锁屏均出现 `session_inactive → ready → active`，出入锁屏时计数不变，新触碰才将确认／请求／插入推进至 `3/6/6`。第二次锁屏前候选以 `modifiers_held` 取消。Esc 后回 `ready`。 | PASS，本组只覆盖锁屏及三次新轻触。 |
| M09 触控点击 | 01:08:23 应用后 `output_allowed=true`。双触附近出现两次相邻的 2 条插入，01:08:55 收到带 Agent 标记的右键菜单，累计 `6/6`。01:09:13 目标有未标记物理左键按放。01:09:36 F12 暂停，至 01:09:50 恢复前输出保持 `6/6`。 | 实体输出与暂停分支已取证。各手势的视觉和意图结果由操作者确认。 |
| M10 激光笔 | 01:10:25 `pointing`，切 `blue-ink` 后达到 124 个线段。`drawing → mouse → drawing` 保持 124 个线段，清屏后为 0，退出后回 `ready`。01:12 应用 `absolute`，01:13 重新进入，F12 令模式退出。激光笔活动期间面板报告 `presentation_active`。 | 相对／绝对、笔迹计数与互斥有记录。视觉、外接鼠标与具体位置由操作者确认。 |
| M05 托盘 | Agent 12292 在 Settings 关闭后继续运行。01:09:55、01:12:43 的实际 **Open Settings** 启动 Settings PID 2652、23408。 | PASS，覆盖在运行的 Agent 上托盘重开。快速重复和换代作为单独分支。 |

操作者确认做完现场试次并从托盘退出了隔离 Agent。英语界面下，Narrator 采用中英文混合朗读，可以详细
描述按钮样式和状态。操作者反馈没有其他问题。音频报告未逐条列出所朗读的文案、简体中文界面结果或
录入键值。日志有两次 `capture started`，现有证据不足以逐项确认普通键、Esc、F12 录制中旁路和冲突提示。

现场 Agent 退出时记录 `observed=490`、`output_sent=8`、`output_failed=0`、`output_dropped=0`，Hook 与
日志线程均无 panic。前后检查显示日常配置 SHA-256 一致，单指轻点仍为 `0`。
隔离配置 SHA-256 从 `031D02EA…C9A7` 变为 `EC13117D…53C2`，读回启用 Touch Click、启用激光笔且
移动方式为 `absolute`。详见本组 `after.json`、`config.json` 与 `InputFlow/agent.log`。

## 修复后的真实管道与原生窗口

| 试次 | 条件与结果 | 证据（相对 `target/migration-closeout/`） |
|---|---|---|
| M02、M03、M04 的真实管道 | PASS。限时 Release Agent 上运行 Protocol `--live`、Core `--live-panel` 和 `--live-closeout`。验证面板小数坐标保存、读回和恢复，核对 220 ms 后再写 230 ms、旧确认拒绝、重新确认 210 ms 成功。用同样的真实控制连接开始录制，再重连，旧会话终止且新会话可开始。 | `trial-live-3a92a/` 下两份 runner 日志、`meta.json` 和 Agent 日志。 |
| M03 两窗实际对话框 | PASS。原生 WinUI 主窗与 Manager 使用隔离 Schema v8 Agent。真实 IPC 外部值 310 ms，草稿 330 ms。主窗点保留、Manager 关闭对话框均保留草稿。在 Manager 确认前写 320 ms，Agent 保持 320 ms，界面给出警告。主窗再确认后保存 330 ms。另一次外部值 350 ms 时从 Manager 选重载，草稿干净并读回 350 ms。 | `trial-8-74ba9/native-settings.log`、`meta.json`、`InputFlow/agent.log`。 |
| M01／M02／M05／M06 迁移路径 | PASS。原生双窗复跑 pending 开关、单 Manager、主窗和 Manager 各自应用同一草稿、画布先保存到草稿、关闭 Manager 后主窗仍可保存。逐一受控选择两个画布的存入／取消和存入／放弃，前者保留两个画布及原草稿，后者仅存选中的编辑。Settings 重开读回原 Agent 上已保存的入口、规则、演示预设和两套布局。 | `trial-migration-1f215/native-settings.log`、`reopened.log`、`meta.json`。双语真实对话框与未加载时关闭仍继承原记录。 |
| M07 Schema v7 | PASS。使用仓库旧提交 `d2dfed9` 的实际 Release Agent。握手 v1、`config_v7`、`touchpad_numpad`，界面提供旧数字键盘，隐藏 v8 画布。通过 Manager 保存短触值，另存普通禁用规则，读回仍为 v7。额外客户端直发 v8，Agent 返回 `invalid_params`，原 v7 读回保持一致。 | `schema-v7-build.log`、`trial-7-ab036/native-settings.log`、`meta.json`。 |
| M07 发布版 | PASS。使用实际 v0.9.0 ZIP，实算 SHA-256 为 `D2C1BE6148E2F3833DEEA9C99D9C882F0BABD2A030A1CFD480D1364387D79D2C`，与历史发布记录一致。握手 v1、`config_v4`，触控板入口和同键双击按能力禁用或隐藏。普通禁用规则可保存为 v4。直发 v8 返回 `invalid_params`，正式配置读回保持一致。 | [公开发布包](https://github.com/for-nobody/input-flow/releases/tag/v0.9.0)。`trial-4-a7e7e/native-settings.log`、`meta.json`。 |

原生窗口用例沿用项目测试副本调用 WinUI 控件、对话框按钮与实际保存入口。它们提供窗口和真实 IPC
证据。物理动作和 Narrator 另见现场记录。每组 `meta.json` 含执行文件路径、Agent 和 Settings SHA-256、
配置前后 SHA-256 及 Agent 正常退出结果。修复后 Release Agent SHA-256 为
`CCD337A43128E1358277A8CE636BE105BD910D445110DA2A9EFD338AA38DD1D0`。

## 应用失败与 Agent 换代复验

| 试次 | 条件、操作与实际结果 | 结论与证据（相对 `target/migration-closeout/`） |
|---|---|---|
| M01 总开关应用失败 | 总开关原为关闭。待应用启用时，将草稿短触设为与长触相等，调用真实 Agent 校验。拒绝后开关保持待应用，Manager 仍隐藏，原草稿可修正。恢复合法值后应用启用成功。 | PASS。`trial-migration-57594/native-settings.log`。 |
| M02 配置跨进程读回 | 带普通规则、激光笔预设和两套布局的同一隔离文件先在首个 Agent 上读回，然后由新 Agent 从盘读取。新 Settings 再核对入口、规则、预设、布局数及画布间隙。 | PASS。`trial-migration-57594/reopened.log`、`reopen-after-agent-restart.log`、Agent 日志中两次 ready 与 stopped。两个 Settings runner 和 Agent 均退出 0。 |
| M04 真实窗口下线与重连 | 原生主窗、Manager 和带局部编辑的画布开启，共享草稿为 330 ms。首个 Agent 到期退出，主窗显示上次已知状态且应用禁用。新 Agent 读入 355 ms，重连重新握手和读回。原编辑基线、330 ms 草稿和画布局部几何均保留。 | PASS。`restart-native-ac780/probe.log`、`meta.json`。 |
| M04 录制中下线、保存回复丢失 | 限时 Agent 录制中退出，协调器报 Offline，原录制收到终止。跨停服点早到的握手在真管道上收到 `IOException`，重试后新 Agent 报 v8 和最新正式配置。确认覆盖后 Agent 真正提交，试验 gateway 故意丢弃成功响应并抛出超时。重连读回证明已落盘，提交调用计数为 1。 | PASS，回复丢失为受控故障注入。`restart-control-d7294/probe.log`、`probe-exit.txt`、`meta.json`。两个 Agent 与试验 runner 均退出 0。 |

首次换代试验 `restart-100ee/` 已观察到 Offline 和录制终止。试验工具当时只处理 `TimeoutException`，在旧管道
关闭阶段遇到 `IOException: Pipe is broken` 后中止。修正试验工具，让它对启动期间的两种暂态错误实行有界
重试。Settings 的手动重连入口会捕获并显示此类连接失败，重试用例保留这一可观察结果。

## 结项矩阵

| ID | 已取证结果 | 尚待验收 |
|---|---|---|
| M01 | PASS。总开关待应用、真实验证拒绝、拨回、正式关闭后重开及配置保留。 | 旧规则页入口位置与无重复卡片继承原迁移记录。 |
| M02 | PASS。两端应用、画布两级写回与进程重启后正式读回。并发点击和保存中写回由 Core 受控时序覆盖，同一操作入口拒绝并发。 | 真实桌面人工连点为 NOT TESTED。 |
| M03 | PASS。两端重载、保留、取消、确认，并拒绝旧确认覆盖。校验中再变化由受控回归覆盖。 | 沿用 v1 的独立请求边界。最后一次读回与应用之间存在原有竞态窗口。 |
| M04 | PASS。真实停服、活动录制终止、两窗与脏画布保留、换代握手、正式读回。另有实际落盘后丢弃回复的故障注入。 | 任意延迟的旧响应跨代、干净窗单独及实际保存尚未落盘时停服为 NOT TESTED。 |
| M05 | PASS。当前桌面两次从托盘重开，程序化原生窗口验证单 Manager 与新 Agent 上的正式读回。 | 托盘快速连点、换代后再从托盘重开、主窗三种退出确认中的人工部分为 NOT TESTED。 |
| M06 | PASS。两个画布受控选择取消和部分存入，错误后的草稿保留有 Core 回归。INHERITED。`d4aeac9` 双语实窗验证未加载时等待、取消和原编辑焦点。 | 录制仍进行时的实际关闭为 NOT TESTED。 |
| M07 | PASS。当前 v8、真实 v7 和精确发布 v4 的握手与原生窗口配对。旧 Agent 保存受支持配置，拒绝写入 v8。 | 其他历史版本按现有 fixture 覆盖。 |
| M08 | PASS。英语界面下的实际 Narrator 朗读，操作者确认能描述按钮样式和状态。INHERITED。`d4aeac9` 双语窄窗、导航和画布焦点。 | 两种界面完整 Tab 路线、简体中文界面实际朗读、忙碌／冲突／失败的朗读和画布返回朗读为 NOT TESTED。 |
| M09 | PASS。当前真触控板有短触和右键输出、物理按放、暂停期无新增输出。操作者报告未见额外问题。 | 独立单次与双次短触试次逐个计数、轻点开启／未知的实体保护为 NOT TESTED。使用现有 Windows 单指轻点关闭配置。 |
| M10 | PASS。相对／绝对模式应用、画笔、临时鼠标保留笔迹、清屏、退出、与面板互斥及 F12 结束模式。操作者报告未见额外问题。 | 自定义颜色样式的实体核对和外接鼠标按项对照为 NOT TESTED。 |
| M11 | PASS。两种实体锁屏恢复、首次双击 F9 与三次单一输出。PASS。真实运行中观察两次启动录制。 | 普通同键双击与两种模式录制结果、Esc、F12 录制期间、冲突和切窗逐项为 NOT TESTED。 |

电脑操作技能所需的 `node_repl`／`@oai/sky` 接口在本会话未提供。原生 Windows 验收使用项目测试副本，
实际托盘、设备、锁屏和 Narrator 由操作者使用。睡眠与物理断连保持现场口径，实体断连属于后续联合验收。

## 交付与维护者审阅

- 设置保存及恢复改在 `ConfigSaveService.cs`、`AgentConnectionCoordinator.cs` 和 `MainPage.xaml.cs`。
  双语资源给出再次确认和请求边界。`InputFlow.Settings.Core.Tests/Program.cs` 增加受控回归与 `--live-closeout`。
- 双语用户指南补充确认范围。`CURRENT_STATUS.md` 指向收尾任务卡和本报告，原迁移任务与执行记录保留。
- 文档治理检查通过。`rg --files -g '*.md'` 确认 79 个 Markdown 路径均在约定位置，活动文档无旧路径，
  已调整的本地链接可解析，`git diff --check` 退出 0。
- 本报告初次提交审阅时，现场补测分支仍待确认。2026-11-30 维护者明确授权带记录所列限制结项，并开始防误触阶段。
  矩阵中保留 `NOT TESTED` 与既有并发边界。待复验操作仍可按上述步骤执行。
