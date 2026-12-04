# InputFlow · v1.0.0 便携发行与联合回归执行记录

> 2026-12-03（Australia/Brisbane）· 正式候选已固定，本机回归已取证，联合验收仍未结项。
> 验收条件见[任务卡](../tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)。

## 开工基线

- `main` 和本地 `origin/main` 指向 `9d01fca735b2448641b053fb508c2445c2af565f`。开工时 `git status --short` 仅有 ` M docs/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md`，为维护者扩展至正式发行的任务卡。保留其原有内容。
- 仓库及上级目录未发现适用的 `AGENTS.md`。沿用治理规则、构建与验收工具、已归档启动器及触控板记录。公开 `v0.9.0` 的 tag 指向 `c18a0a8`。开工前本地启动器 ZIP 的基线为 `958c5e4` 加工作树改动，SHA-256 为 `76BF54C94E644313EA8BEE97E0ECC1FCD191CE9E5A2DD9D88DF8CC936590D2D1`。
- 本机普通交互会话为原生 x64，Windows build `26300.9974`（注册表 `DisplayVersion=26H2`）。项目工具链为 Rust `1.98.1` MSVC x64、.NET SDK `10.0.404`、Visual Studio 18 Build Tools、Windows SDK `10.0.26100.0`。系统有 x64 .NET Desktop Runtime `10.0.15` 和 `11.0.0`，`VCRUNTIME140.dll` 为 `14.52.37029.0`。预检以目标会话实际解析到的运行时为证据。

## 发行业务范围

复用已归档的根目录启动器与独立 framework-dependent 发布配置。普通规则、配置、启动器和托盘是正式发行的核心。Touch Click 延续默认关闭的实验选项，跨窗口错投保留 `FAIL`。激光笔与虚拟面板按现有入口和功能状态回归。正式候选需从维护者确认的干净提交构建。

## 实施改动

- Agent、启动器和 Settings 统一至 `1.0.0`。原生 EXE 以 Windows SDK 资源编译器生成 ProductVersion、FileVersion 和版权信息。协议客户端和握手 fixture 更新产品版本，IPC v1 和 Schema v8 契约沿用现行实现。
- ZIP 直接根目录保留 `InputFlow.exe`、Agent、Settings、资源和三个自启动 CMD 及管理脚本。打包用现有 `win-x64.pubxml`，依据发布后的 deps、PRI 和运行时清单校验所需文件，并核对二进制版本与许可。`-RequireClean` 执行完整构建并核对提交状态。
- 「关于」以实际 Settings 程序集和运行进程显示版本、架构与版权。项目许可和第三方声明在本窗口读取本地文本。项目主页与问题页链接使用对应 GitHub 路径。
- 发布说明与中英指南覆盖依赖、候选状态、升级和回退、自启动、移除、反馈和已知限制。`docs/releases/V0.9.0.md` 与公开附件作为历史依据保留。未引用仓库外的贡献约定，贡献入口沿用双语 README 的文档与反馈说明。

## 历史证据与本轮映射

历史来源为[触控板 Stage 1～6](../../touchpad/README.md)、[迁移结项](../../touchpad-subsystem-migration/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md)、[防误触试次](../../touchpad-accidental-activation/README.md)和[启动器记录](../../portable-launcher/records/PORTABLE_LAUNCHER.md)。以下历史覆盖均为 `INHERITED`，C02 的既有失败为 `FAIL`。临时候选结果另记，正式候选仍须按任务卡重验。

| 本轮项目 | 历史证据及遗留 | 最短复验 |
|---|---|---|
| R01–R05、U02、A01 · 核心 | 启动器旧本地候选有干净 Windows 11 缺 .NET、并列报错、根目录启动、旧 Agent 冲突、同窗复用和托盘退出证据。独立缺 Windows App Runtime／VC++、其错误版本或架构和前台拒绝后的闪烁未覆盖。首版已验自启动与双语 UI。 | 用正式 ZIP 逐试依赖、启动、退出和旧路径自启动，窄窗中英读出新「关于」。缺运行时与架构采用隔离 Windows 客体。 |
| U01、V10 · 核心 | 迁移曾用真实 v7 和发布 v4 Agent 验证可写形状及能力门控，v8 有真 IPC 小数几何读回。 | 用发布版保存的 v4 文件升级，核对规则读回与保存，再试 v7／v8、将 Schema 提高到 9 后比对原文件哈希。 |
| D01、D02、C01 · 核心 | Stage 1A/1B 确认单设备的枚举、物理范围和接触起止。Stage 2/3 有原生轻点、间歇零报告、短长触和 F7 保护触发的历史样本。迁移有后台真实报告及输出。第二设备、开启／未知原生轻点的实体保护待测。 | 新数据目录起步，枚举和观察背景报告，按试次核对短触、双触、长触的请求和目标消息。 |
| C02 · 核心 | 第四版约 27 秒时发生一组非意图左击并错投 3 字符，仍为 `FAIL`。同窗 300 秒未复现。定向擦碰、慢滑折返、拖选、滚动、外鼠标及手掌未逐项补验。 | 同候选在双窗以已验证的标记输出校准，分别在关闭态及手动开启态复验自然打字和定向擦碰。 |
| C03、C04、L05、L06 · 核心 | 历史有 F12、焦点变化、旧接触取消、UIPI 零插入及受控部分插入证据。实际提升目标、同刻中断、磁盘错误与部分插入对应分支须重新说明当前覆盖。 | 持触时逐试暂停、录制、改配置、换焦点和模式。比较旧输出与恢复后的新触。受控失败单独记录，提升目标依已有授权。 |
| P01、P02、P06 · 核心 | 单屏相对与绝对、笔迹、临时鼠标和清屏有记录，常驻缓冲及限时过期另有确定性用例。限时实画、自定义颜色、外鼠标、组合开关和持续资源观察仍欠覆盖。 | 三种预设各画一段，核对新落点、过期、切换、清屏与退出。 |
| P03–P05 · 扩展兼容 | 扩展屏负坐标、混合 DPI、拓扑变化、投影与会议接收端未覆盖完整。 | 外屏放主屏左侧并用不同缩放，核对四角及断连恢复。分别记录浏览器、PDF、全屏演示、会议整屏和单窗。 |
| O1、V07 · 核心 | Stage 5 顶排扫描码修复后在 Num Lock 两态仅复验数字 2。Stage 6 有实体媒体六键和 PowerPoint 翻页，完整数字、算术、表格 Enter 待验。 | Num Lock 两态分别输入三个指定数字串、四式和表格 Enter，核对目标值、焦点和计数。 |
| V01、V02、V03、V04、V05 · 核心 | `aba` 与双窗两级保存已见证据。历史 `abaa` 及混合几何仍需保留。复杂画布、实机编辑键路、忙碌／写入失败的跨窗行为未全覆盖。 | 移斜边提交 `aba`，用共享几何 fixture 交叉核对。管理两套布局、触发两端保存、缩放、删除和撤销。 |
| V06、V08、V09、L01、L02、L04 · 核心 | 原生面板切层与焦点取消有证据，两种锁屏恢复首次 F9 通过。其它提示档、真实录制、换焦与睡眠唤醒缺覆盖。历史 Explorer 重启与 Settings／Agent 换代是不同试次。 | 持触切层、跨窗、锁屏和睡眠各比对旧计数与新触；唤醒后第一次有效绑定；按现行权限复验 Agent 与托盘恢复。 |
| L03、V11 · 扩展兼容 | 内置板实体断连、多板歧义、不同板面尺寸与盲输误差缺代表性试次。启停时取消旧动作仍是核心安全条件。 | 可拔插外板断开重连，两设备同时在场并读状态；盲输与参考布局各取三组。 |
| T5 · 核心 | 首版规则与 F12 有实体记录。开发版同键双击、共享草稿有阶段试次。统计 RTT 峰值及正式长测仍待补。 | 在触控板关闭与待机两态下验证各触发器、失败回放、录制及 F12，再做真实混合使用并采样。 |

## 构建记录

证据根目录为 `target/acceptance/v1.0.0-working-tree/`。MSVC 工具集 `14.52.37025`，常规
构建和便携发布均使用 .NET SDK `10.0.404`、Rust `1.98.1`。

| 命令或尝试 | 退出与结果 | 证据 |
|---|---|---|
| 完整构建首次联机 restore | `1`。隔离环境访问 NuGet 索引被拒绝。使用已缓存的 NuGet 包目录作为 source，Debug、Release、便携配置分别 restore，退出 `0`。 | `package-build-2.log`、`offline-restore.log` |
| `scripts/package-release.ps1 -SkipRestore`，隔离账户 | `1`。联合构建和四次开发 Settings 冒烟通过。该账户的 Windows App Runtime 预检退出 `2`，Bootstrap 返回 `0x80670016`。同一账户对已归档启动器也复现。普通用户注册了兼容的 x64 App Runtime，已归档启动器预检退出 `0`。 | `package-build-3.log` |
| 普通用户执行完整 `scripts/package-release.ps1 -SkipRestore -OutputRoot .../build-5` | `0`。Rust fmt、workspace **223 通过 / 1 默认略过**、严格 Clippy、probe-cli、Release Agent 与静态 CRT Launcher 均通过。C# Protocol **7**、Core **25**，双语资源 **586 键／150 个 x:Uid**，WinUI Debug／Release 与四次开发本地化冒烟通过。实际便携发布、PRI 检查、Runtime 预检和两次包内语言冒烟通过。 | `package-build-5.log` |
| 独立 `experiments/touchpad-probe/Cargo.toml` | `0`。fmt、4 项测试、严格 Clippy 和构建通过。 | `touchpad-probe.log` |
| 交互覆盖层 `platform::presentation::overlay::tests::interactive_overlay_updates_and_preserves_foreground` | `0`。以 `--ignored --exact` 运行，检查覆盖层更新且前台保持。此为交互桌面自动测试。 | `overlay-build-5.log` |
| `git diff --check`、Markdown 链接与解压后包内文档链接 | `0`。检查 10 份活动文档及解压包三份 Markdown。前轮 `build-4` 审计发现双语 README 的自身语言链接仍引用仓库文件名。改打包时映射后重建并重新验收。 | `zip-audit.json`、`zip-files.txt` |

## 临时候选与目录清单

- 基线 `9d01fca735b2448641b053fb508c2445c2af565f`，`worktree_dirty=true`，包清单 `v1.0.0` 和渠道 `release`。
- `build-5/InputFlow-1.0.0-win-x64.zip` 为 **12,144,092 bytes**，解压 **45,679,182 bytes**，共 **98** 文件，清单 **47** 项启动文件全部存在。`build-5/SHA256SUMS.txt` 与独立解压检验一致。
- ZIP SHA-256 为 `8389E83753D56964915F4C1C9A86964C4F34D5300C2C81CD1B9514D2C62E265A`。以下试次统一按此标识。正式候选需要新的维护者确认提交与 ZIP SHA-256。

| 解压文件 | SHA-256 |
|---|---|
| `InputFlow.exe` | `E20C8EFE2C3FB1DD58A255C283B5FD8185EF0507FFE09466FBFDADDF0AFEC9B3` |
| `inputflow-agent.exe` | `8F0D01DDF9A754AF71702AEB020BD39CD82575DF6105A0A4E49ECF87A11BDBD6` |
| `InputFlow.Settings.exe` | `4BEE6481B30B3CB6C454D1F4913F67ED9EF4FAEE6E5C868EDC92D5A8A51BD502` |
| `InputFlow.Settings.dll` | `EA480D887E879A71A588E44E2F7F0FD7C4506C79FE8341B377D2004E110DBC8A` |

~~~text
InputFlow-1.0.0-win-x64.zip
  InputFlow.exe
  inputflow-agent.exe
  InputFlow.Settings.exe / .dll / .deps.json / .runtimeconfig.json / .pri
  InputFlow.Protocol.dll, InputFlow.Settings.Core.dll
  nethost.dll, Windows App SDK Bootstrap and dependency DLLs
  Assets/                   Windows icons and image resources
  Enable-InputFlow-Autostart.cmd
  Disable-InputFlow-Autostart.cmd
  Get-InputFlow-Autostart-Status.cmd
  Manage-InputFlow-Autostart.ps1
  README.md, README.zh-CN.md, RELEASE_NOTES.md
  LICENSE.txt, THIRD-PARTY-NOTICES.txt
  Licenses/DotNet/, Licenses/NuGet/, Licenses/Rust/
  package-manifest.json
~~~

`zip-files.txt` 逐条列出 ZIP 解压路径。`zip-native-imports.txt` 保存实际 PE 导入审计。
`runtimeconfig` 指向 x64 `Microsoft.NETCore.App` 和 `Microsoft.WindowsDesktop.App` `10.0.0`。
SDK Bootstrap 使用 release `0x00020005`、空标签和最低包版本 `0x0002000500010000`。
打包器验证了两个 PRI 语言和六个嵌入 XBF。独立解压复核列出了启动文件和许可载荷，安装器、共享运行时
本体、PDB、用户配置及日志均未入包。四个产品文件的 PE FileVersion 均为 `1.0.0.0`；Settings 的
ProductVersion 附带构建提交后缀。

## 发行组件与版权对账

| 来源 | 实际范围与许可材料 |
|---|---|
| 项目 | `LICENSE.txt` 与仓库 MIT 全文 SHA-256 一致。署名为 `Copyright (c) 2026 for-nobody`，已核对 EXE、Settings 程序集、清单、README 和发行说明。 |
| Windows x64 Rust release graph | `cargo tree --locked --target x86_64-pc-windows-msvc -e normal,no-proc-macro` 确认直接使用 itoa、memchr、serde、serde_core、serde_json、windows-link、windows-sys、zmij。`normal,build` 另有 serde_derive、proc-macro2、quote、syn、unicode-ident，作为生成代码工具留原许可。输出未携带工具二进制。 |
| .NET host | `nethost.dll` 实测的 ProductVersion 为 `10.0.15`，哈希与 SDK x64 apphost pack 中该 DLL 一致。Settings EXE 由同一 apphost pack 生成。 `Licenses/DotNet/Host-10.0.15/` 保存本机 SDK 随带条款及通知。[.NET host 构建来源](https://github.com/dotnet/runtime/blob/main/src/runtime/docs/workflow/testing/host/using-apphost.md) · [.NET 10.0.15 许可证](https://github.com/dotnet/runtime/blob/v10.0.15/LICENSE.TXT) |
| Windows App SDK | 有效 deps 列出 Foundation `2.3.12` 的原生和托管 Bootstrap、后台任务辅助 DLL 及投影，WinUI `2.3.9`，Interactive Experiences `2.1.9`。保留其 NuGet 带有的条款，适用文件来自 SDK 发布输出。Runtime `2.5.1` 提供 Bootstrap 版本头，Runtime 和 Base `2.0.4` 的通用条款／声明随包保留。BuildTools 与 BuildTools.MSIX 用于构建，未带对应程序文件。移除仅 BuildTools.MSIX 的通知副本。[Foundation 包](https://www.nuget.org/packages/Microsoft.WindowsAppSDK.Foundation/2.3.12) |
| Windows SDK .NET 投影 | deps 与 `Microsoft.Windows.SDK.NET.Ref/10.0.26100.57` 的 `RuntimeList.xml` 对账，实际含 `Microsoft.Windows.SDK.NET.dll`（文件版本 `10.0.26100.55`）和 `WinRT.Runtime.dll`（`2.2.0.48161`）。保留包内声明的上游许可 URL、本机对应 Windows SDK 的许可／第三方通知 RTF、C#/WinRT 上游链接。[投影包](https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/10.0.26100.57) · [C#/WinRT 许可](https://github.com/microsoft/CsWinRT/blob/master/LICENSE) |
| WebView2 SDK 依赖 | `Microsoft.Web.WebView2` `1.0.3719.77` 带入 `WebView2Loader.dll` 和 managed projections。保留该包的许可与通知。ZIP 不含 WebView2 Runtime。 |
| 共享前置条件 | Agent 的 PE 导入含 `VCRUNTIME140.dll`；启动器静态链接 CRT，PE 导入为 Windows 系统模块。系统共享 .NET、Windows App Runtime、VC++ 库由目标环境提供。 |

## 临时候选验收

桌面试次用独立解压路径和测试配置。启动链路基于项目既有启动器验证脚本。A01 暂存应用界面语言文件，
做真实窗口语言切换后恢复原偏好，哈希复核一致。源码级覆盖层、程序化桌面、真实 IPC、故障注入和实体证据按各表项记录。

| ID | 本机结果 | 证据与缺口 |
|---|---|---|
| R01 | `PASS` · 临时 ZIP 静态审计 | 配置／路径／依赖／资源和版权核对如上。校验单与包一致。 |
| R02 | `PASS` · 本机程序化冷启动。`NOT TESTED` · 干净系统 | 中文及空格解压目录、仓库作为不同工作目录。普通权限下 Agent `ready`、Settings 连接、零启用规则、托盘退出 `0`。干净 Windows 的环境取证仍待。 |
| R03 | `PASS` · 部分依赖分支。`NOT TESTED` · VC++ 等剩余场景 | 本机空 .NET 根和真实 x86 宿主触发单一关闭弹窗，均无 Agent 或 Settings。隔离账户的 `--check-only` 报 Windows App Runtime 不可用 `0x80670016`；叠加空 .NET 根同时报告 `0x80008083`。普通用户恢复正确环境后启动成功。仍需各依赖在干净环境的独立缺失、错误架构与其他兼容版本试次。 |
| R04、R05 | `PASS` · 程序化桌面与故障注入 | 缺 PRI、损坏 Agent 或 Settings、旧 Agent 冲突和约 12 秒就绪超时有对应诊断。并发启动同一 Agent 与一个设置窗，最小化后恢复原窗口并取得前台。托盘打开、托盘与启动器并发复用、托盘正常退出通过。测试配置哈希一致。闪烁分支本轮未触发。 |
| U01、V10 | `PASS` · 真实 IPC、磁盘读回与重启 | 已公开 v0.9.0（ZIP SHA-256 `D2C1BE…D2C`）Agent 将两条禁用规则实际保存为 v4；新 Agent 启动保留盘上字节，规则与旁路键字段相等，显式应用才写 v8。旧 Agent 可重开备份。v7 迁移经典布局 12 区，v8 对角区域及 `0.005` 间隙保留。未来 v9 零规则、输出关闭，应用返回 `persistence_failed`，原文件哈希保持。正常的空规则旁路仍报告 `suspended=false`，这是独立于手动暂停的状态。 |
| U02 | `PASS` · 隔离 Startup 目录。`NOT TESTED` · 真实登录 | 默认关闭，识别旧版路径，运行新版启用后指向新 Agent，重复启用仅一个快捷方式，禁用后读为关闭。隔离数据未修改。真实登录和干净机器移除待验。 |
| A01 | `PASS` · 本机原生双语 UIA。`NOT TESTED` · 实际 Narrator | 中英互切并重开，两语种各验证七个主要 UIA 名称及四个可获焦操作。本地 MIT 和第三方声明均打开。实际窗口缩为 480×400 px，UIA 提供滚动。Narrator 与实体键盘逐项待验。 |
| D02、T5 | `PASS` · 自动及真实 IPC 子集 | 新配置 Touch Click 默认关闭，旧已选偏好在实验总开关关闭时保留，`output_allowed=false`。`--live`、`--live-panel`、`--live-closeout` 均通过。实体接触、普通热键与混合使用仍以正式 ZIP 取证。 |

证据为 `build-5/verification-c7d5dea9/results.json`、`about-build-5-final.log`、
`upgrade-live-a013a311/results.json` 及同目录 IPC runner 日志、`autostart-912159f1/results.json`，
以及隔离预检的 `missing-windows-app-runtime.log`、`missing-dotnet-and-windows-app-runtime.log`。
试验工具初次出现两个判定口径问题。JSON 文本顺序不同导致规则比较误报，改用按字段规范化比较。
未来 Schema 检查改为零规则、写拒绝和哈希，UIA 关窗改为定位对话框专用 CloseButton。修正后使用同一 ZIP 复跑通过。

同窗和跨窗物理打字、指向／绘制、面板数字与四则、切层焦点、恢复、锁屏与睡眠均待操作者使用正式候选执行。
C02 历史 `FAIL` 原样保留。正式发行仍以最终包证据及维护者决定为准。

## 正式候选

按照维护者确认，创建本地提交 `d4e74c2cd682fa69feeb33626bb4e652ff974355`。使用普通用户会话，
从干净工作树执行 `scripts/package-release.ps1 -RequireClean -SkipRestore -OutputRoot target/acceptance/v1.0.0-release-candidate/package`，
退出 `0`。重复完整 Rust／WinUI 联合构建、资源检查、共享运行时预检及两语包内冒烟。

| 正式产物 | SHA-256 |
|---|---|
| `InputFlow-1.0.0-win-x64.zip` | `BA6FB1EB048D4C29E76F90BC1B67F58686C62E83035F82BF693495ECADE908DF` |
| `InputFlow.exe` | `E20C8EFE2C3FB1DD58A255C283B5FD8185EF0507FFE09466FBFDADDF0AFEC9B3` |
| `inputflow-agent.exe` | `8F0D01DDF9A754AF71702AEB020BD39CD82575DF6105A0A4E49ECF87A11BDBD6` |
| `InputFlow.Settings.exe` | `AE6552647B74651668B8B239CCF860A0ECBF77C277206F2C22318C4499BA594E` |
| `InputFlow.Settings.dll` | `5C79898D40133F02749EC2A763C1D4135E83B30046A5A0804FE27FC13803877A` |

目录为 `target/acceptance/v1.0.0-release-candidate/`。样本 ZIP 大小 **12,144,102 bytes**，解压
**45,679,183 bytes**。`package/SHA256SUMS.txt` 与独立解压复算一致。`zip-audit.json` 记录
`worktree_dirty=false`、98 个文件和 47 项实际启动文件。`zip-files.txt` 和 `zip-native-imports.txt`
记录路径及 PE 导入。依赖与目录布局沿用上节的审计结果。后续试次只引用本正式 ZIP。

### 正式候选分发和配置

| ID | 结果与证据 |
|---|---|
| R01 | `PASS` · `zip-audit.json` 确认发行渠道、清单、版本、x64 文件、解压和许可边界。ZIP 与 `package/SHA256SUMS.txt` 一致。 |
| R02 | `PASS` · 本机程序化冷启动。中文和空格解压路径，不同启动工作目录，普通权限下 Agent IPC 就绪、初始零启用规则、Settings 成功连接。实载 .NET Desktop Runtime `10.0.15`（CoreCLR `10,0,1526,53008`）、Windows App Runtime `2.7.0.0` x64（WinUI DLL 来自 `Microsoft.WindowsAppRuntime.2` 注册包）、Agent VC++ `14.52.37029.0`。`NOT TESTED` · 干净 Windows 客体。 |
| R03 | `PASS` · 桌面空 .NET 根及 x86 宿主分支均显示所缺的 x64 .NET 要求和单一关闭按钮，阻止应用启动，解除注入后成功。隔离账户 `--check-only` 验证 Windows App Runtime 不可用（`0x80670016`）与叠加 .NET 不可用（`0x80008083`）时退出 `2`。分别见 `app-runtime-absent.log`、`dotnet-and-app-runtime-absent.log`。`NOT TESTED` · 独立 VC++ 缺失、Windows App Runtime 弹窗及其它不兼容版本分支。 |
| R04、R05 | `PASS` · 缺 PRI、损坏 Agent／Settings、旧 Agent 冲突、Agent 约 12 秒就绪超时均可诊断，解除后重试可启动。并发启动和托盘打开复用同一 Agent 和一个 Settings 窗口，最小化复用同一窗口并回到前台，Settings 关闭后 Agent 继续，托盘退出 `0`，测试配置哈希相等。`NOT TESTED` · 操作系统拒绝前台激活后的任务栏闪烁。 |
| U01、V10 | `PASS` · 公开 v0.9.0 Agent 实际保存两条禁用规则为 v4，正式候选读取后盘上字节保持，显式保存为 v8，备份由旧 Agent 成功读回。v7 迁移经典布局 12 区并保留实验偏好，v8 几何和 `0.005` 间距一致。v9 和无法读取的独占锁配置均返回 `persistence_failed`、保持旧字节。见 `ipc-upgrade.log` 和 `upgrade-live-adefcee7/results.json`。 |
| U02 | `PASS` · `autostart-73624229/results.json`。在隔离 Startup 目录核对默认关闭、旧目标更新、重复启用只有一个快捷方式、禁用、配置数据保持。`NOT TESTED` · 通过真实重新登录验证只启动 Agent。 |
| A01 | `PASS` · 中英互切并重开关于页。两个语言各读到 7 项 UIA 名称、4 个可获焦操作，分别打开 2 篇本地许可文档，480×400 px 时各有滚动提供者。版本、x64 架构和版权与包一致，测试前后语言偏好哈希相等。`NOT TESTED` · Narrator 实际朗读、实体 Tab 顺序和其它缩放。见 `about-desktop.log`。 |

启动链路原始证据为 `package/verification-074f071b/results.json` 和 `launcher-desktop.log`。
`desktop-status.json` 记录启动器、双语 UIA、真实 IPC 与源码原生交互覆盖层的退出码均为 `0`。
正式包 Agent 通过 `--live`、`--live-panel` 和 `--live-closeout`，包含斜边布局保存／读回、
连续外部写入和过期确认、断线清除旧录制及恢复新录制的程序化场景。原生覆盖层用例记录于 `overlay.log`。

### 正式候选实体试次

操作者在本机直接操作。证据位于正式候选的 `operator-field/`。Agent 从正式 ZIP 的解压副本启动，
使用独立配置和有时限的测试进程。Windows 原生单指轻点开工读数为 `0`。检测到一台触控板，
有效板面 `126.9 × 71.2 mm`，一个 `2560 × 1440` 显示器，主屏原点 `(0,0)`。
双框目标记录 `96 DPI`、`HKL=0x08040804`，开工 Num Lock 开启。

| ID | 现场结果 | 证据 |
|---|---|---|
| T5 普通规则 | 触控板总开关关闭时，键加鼠标、两键组合、同键双击、四方向、前缀回放以及 F12 暂停／恢复均有目标消息。第一轮为 `3456789a1`。期间记录过一次 F10 的系统键消息，此后有一次动作日志完整插入 2 条而目标只记录到带标记的 `2` 抬起。操作者确认前几次未输入 `2`。清场后，`F8` 长按一次输入 `1`，`F5` 长按加右键的后两次各输入一次 `2`。保留第一次异常及其未确定的归因。 | `target-A.log`、`ordinary-before.json`、`ordinary-after.json`、`appdata/InputFlow/agent.log` |
| T5 · 触控板待机 | `PASS` · 实验总开关开启、Touch Click 关闭、面板与演示均未活动。操作者用 F12 恢复，三次 `F5` 长按加实体右键均命中。三个动作各完整插入 2 条，每次有一对标记键盘按放，左框为 `222`。此子集保留前述总开关关闭态首次异常。 | `ordinary-standby-before.json`、`target-A.log` 序号 3596–3609、`appdata/InputFlow/agent.log` |
| D01、D02 | 真实触控板后台采样累计 543 份报告时，报告全部来自后台输入，设备有效且使用物理尺度。板面模式打开期间 Touch Click 保持关闭，状态 `output_allowed=false`，点击请求和插入均为 0。单板与这次设备覆盖通过。 | `mode-output-ready.json`、`panel-calculator-first.json` |
| C01 · 短触／双触／长触 | 三次带 Agent 标记的左击和一次右击，累计请求／插入 `0/0 → 8/8`。计划的四次短触中有一次未形成输出。双触的第二次抬起仍带标记，双框工具未记录 `WM_LBUTTONDBLCLK`。长触得到一对右键及上下文菜单，随后没有标记左击。左右半板短触需单独重验。 | `click-on-before.json`、`target-A.log` 序号 980–987、`mode-status.jsonl` |
| C02 · 关闭态跨窗对照 | `PASS` · 约 35 秒，A 左框的 213 条字符消息均无 Agent 标记。指针停在 B 左框时，焦点留在 A，B 无字符或标记点击。Touch Click 始终关闭。 | `click-off-before.json`、`target-A.log` 序号 231–971、`target-B.log` |
| C02 · 实验开启跨窗首轮 | F6 标记间隔 **49.05 秒**，A 左框收到 432 条字符消息，B 未收字符。结束后 **1.987 秒**，B 左框收到一对带 `0x494E5055` 标记的左键按放，随后物理 F7 到达 B，确认焦点切换。本段点击请求／插入 `8/8 → 10/10`。操作者不确定其时是否主动轻触。该点击原样保留，和历史可确认的无意触 `FAIL` 一起列入证据。 | `target-A.log` 序号 995–2661、`target-B.log` 序号 4–7、`cross-window-paused.json` |
| C02 · 实验开启跨窗复试 | **24.46 秒**短样本。A 左框收到 140 条字符消息，焦点一直留在 A，B 无新增消息。F6 结束后至少五秒内无标记点击，请求／插入仍为 `10/10`。操作者确认没有跑焦。 | `target-A.log` 序号 2675–3228、`target-B.log`、`mode-status.jsonl` |
| C02 · 实验开启同窗 | 起始后 **12.34 秒**，A 左框已收到 86 条字符消息。操作者报告无意按下触控板。A 右框收到未标记的左键按放并获焦，随后收到一条字符消息。此段合成请求／插入仍为 `10/10`。试次在实际按压后中断，连续打字和定向擦碰仍需完整比较。 | `target-A.log` 序号 3234、3580–3583 及随后字符、`same-window-paused.json` |
| V08 | 持触时 Tab，左焦点转到右框后旧触零输出。重新触碰一次 `5` 只在右框出现一个字符，确认／请求／插入累计从 `12/24/24` 到 `13/26/26`。操作者确认此前左框的额外数字来自物理错格。 | `target-A.log`、`mode-status.jsonl` |
| O1 · Num Lock 开启 | Windows 标准计算器实际读到四式结果 `10、6、16、4`。操作者报告一次把 `2` 定位至 `0`。该段累计确认／请求／插入增加 `17/34/34`，含额外的定位触碰。 | `panel-calculator-first.json`、`mode-status.jsonl`、操作者现场反馈 |
| O1 · Num Lock 关闭 | Windows 标准计算器 UIA 按顺序记录 `10、6、16、4`，四项都为 Num Lock 关闭，目标 HKL 和 DPI 与双框一致。累计确认／请求／插入 `30/60/60 → 46/92/92`，正好 16 次单区操作。退出后系统恢复 Num Lock 开启。三组指定数字串完整复验仍待执行。 | `calculator-display.jsonl`、`mode-status.jsonl` |
| O1 · Excel Enter | `PASS` · 操作者确认 Num Lock 开启与关闭时，测试单元格 `A1`、`A2` 分别提交 `2`，Enter 将焦点移至后一格。一次 `0` 来自物理错格。累计确认／请求／插入 `48/96/96 → 53/106/106`，对应四次正确操作与一次额外触碰。单元格值和焦点由操作者现场读回。 | `mode-status.jsonl`、操作者现场反馈 |
| P01、P02 · 相对单屏 | 红环、黄点与蓝色常驻笔迹按预设进入。临时鼠标期间与返回后同为 336 段，清屏归零，Esc 后回 `ready`。操作者报告有一次再次按 `Alt+4` 后未能返回，随后复试正常。目标在临时鼠标试次还收到两次未标记的 `4`，具体物理组合与两次送达的对应关系未确认。保留间歇异常，P02 不给全项通过。 | `mode-status.jsonl`、`target-A.log` 序号 196–203、操作者现场反馈 |
| L01 · 两种锁屏恢复 | `PASS`。离板与保持接触锁屏都记录到 `active → session_inactive → ready → active`。每轮锁屏期间计数不增，解锁后第一次双击 `F9` 成功。两次新触 `5` 使计数 `46/92/92 → 47/94/94 → 48/96/96`，左框为 `55`。两次解锁后目标 HKL 均为 `0x04090409`。 | `mode-status.jsonl`、`target-A.log` 序号 204–229、操作者确认 |
| L02 · 初轮 | `NOT TESTED`。本机 `powercfg /a` 报告支持 S0 低电量待机，操作者在初轮暂缓睡眠。 | 随后的实际睡眠和唤醒见补充试次。 |

普通规则试次的测试 Agent 按托盘正常退出。面板阶段从同一正式包以同一隔离配置重启，清除只读观察参数，
所以两个进程的性能会话分别记录。最终隔离 Agent 和 A、B 均正常退出 `0`，日常配置哈希和原生轻点原值一致。
实体试次结束时 Num Lock 为关闭，包内程序化复验完成后将其恢复至开工的开启态并回读。见 `finish.json` 和
`keyboard-restoration.json`。

| 性能采样 | 时长／观测 | CPU 时间与采样末尾资源 | Hook 和查询 |
|---|---|---|---|
| `resource-samples.csv` · 普通规则 | 283.68 秒，365 个观测事件 | CPU 2.28 秒，工作集 14.17 MiB，私有 2.86 MiB，9 线程，193 句柄 | 回调 P95 118 µs，最大 315,313 µs，IPC RTT 最大 2.761 ms |
| `mode-resources.csv` · 后段混合与待机 | 440.50 秒，最后一次采样累计 3,843 个观测事件 | 进程累计 CPU 17.77 秒，工作集 19.53 MiB，私有 3.97 MiB，10 线程，229 句柄 | 回调 P95 108 µs，最大 4,088 µs，IPC RTT 最大 3.851 ms |

以上是两个独立进程的时段采样，第二段结束前切到待机并进行了三次普通规则试次。普通规则段的回调最大值
保留于原始样本，原因未定。30 分钟真实混合运行和 [G-POST 长测](../../../planning/POST_RELEASE_SOAK.md) 仍为 `NOT TESTED`。

### 同窗与激光笔补充复验

使用同一正式 ZIP，Agent 从新的隔离配置启动。证据位于 `operator-retest/`。原生轻点保持关闭，
双框使用同一个非提升权限的 `InputFlow Retest` 窗口。维护者选择保留同窗短样本并继续激光笔。

| ID | 复验结果 | 证据 |
|---|---|---|
| C02 · 同窗短样本 | `PASS` · 本样本焦点未跳转。排除最初两次 F6 之间的空记录，实际键入段 **24.58 秒**。指针停在右框上方，285 条字符消息留在左框，右框未获焦，Agent 请求／插入均为 `0`，采样收到 2,445 条触控板报告。C02 总项按既有跨窗失败保持 `FAIL`。 | `same-window-before.json`、`same-window-after.json`、`target-A.log` 序号 10–1134 |
| P02 · 完整按放后再触发 | `PASS` · 每次完整松开左 Alt 和 `4` 后再按，四轮 `drawing → mouse → drawing` 均成功。各轮往返笔迹数为 `200`、`394`、`534`、`710`，分别在两个状态中保持相同，左框无 `4`。操作者确认符合预期。 | `status.jsonl`、`appdata/InputFlow/agent.log`、`target-A.log` |
| P02 · 持续按住左 Alt | `FAIL` · 持左 Alt 先后短按两次 `4`，间隔约一秒。第一下切换模式，第二下没有切换，左框收到物理 `4` 的未标记按下、字符和抬起。本次从临时鼠标回到蓝笔，835 段保留。现行匹配器在首个组合命中后消耗左 Alt 并清除候选，Alt 抬起前下一次 `4` 未形成新的组合。该行为可解释早先的现象，早期试次当时的键序仍未知。维护者确认保留发现并继续同一候选的睡眠试次。 | `presentation-after.json`、`appdata/InputFlow/agent.log`、`target-A.log` 序号 1141–1144、操作者确认 |
| L02 · 面板活动、离板睡眠 | `PASS` · 手指离板、虚拟面板保持活动，操作者手动选择 Windows 睡眠。Kernel-Power 506 与 507 分别在 `23:15:26.026`、`23:15:28.726` 记录 S0 进入和退出，间隔 **2.70 秒**。状态为 `active → unavailable/session_inactive → ready`，旧面板退出，确认／请求／插入保持 `1/2/2`。解锁后首次双击 `F9` 进入面板，新触 `5` 一次，计数变为 `2/4/4`，左框为 `55`。前后均为 Num Lock 开启，Agent PID 和启动时间相同，日常配置哈希一致。操作者确认结果，隔离 Agent 和测试窗继续运行。 | `sleep-power-events.json`、`status.jsonl`、`sleep-after.json`、`sleep-process-proof.json`、`target-A.log` 序号 1148–1158 |

### 遗留试次与发行判断

| 项目 | 判定与最短复验 |
|---|---|
| C02 · 误触错投 | `FAIL` · 继承已确认的第四版跨窗错投。正式候选一次在 F6 后产生标记点击，是否主动轻触未确认。另一轮跨窗 24.46 秒无错投。同窗发生一次真实按压后换焦。保持指针跨窗悬停，在关闭和实验开启态各执行同窗／跨窗自然打字每组 5–10 分钟，随后另做定向擦碰、慢滑折返、拖选、滚动、物理键和外接鼠标。记录每轮停键后五秒和实际触碰意图。 |
| T5、P02 · 输出异常 | `FAIL` · T5 早期有一次动作报告插入完整、目标缺标记按下。后续关闭态两次和待机态三次均正确。复验时逐次标记 `F5` 持续时间和右键先后，比对焦点与同一批按放。P02 完整按放四轮通过，维持左 Alt 后按第二次 `4` 重现字符送达前台。 |
| D01、D02、C01、C03、C04、L03–L06 · 设备与取消 | `NOT TESTED` · 剩余实体分支。逐个复验左右半板主动短触、临界长触、持触时暂停／录制／改配置／换焦点／切模式，随后核对新触。验证原生轻点开启及未知、第二设备、可拔插板恢复、经授权的提升目标及 Explorer 重启。故障注入和 IPC 已有构建证据，实体设备和系统会话边界待补。 |
| P01–P06 · 演示 | `NOT TESTED` · 剩余分支。用正式包试限时墨迹、绝对边缘和缓冲上限，再用不同缩放的左侧副屏测试四角与热插拔，检查窗口及全屏可见性；分别从会议接收端观察整屏和单窗共享。 |
| O1、V01–V09、V11 · 面板 | `NOT TESTED` · 剩余实体或 UI 分支。两种 Num Lock 分别在双框、记事本和计算器输入 `2468`、`505`、`55`。完成移动斜边的 `aba`、混合几何、双入口草稿和 Manager 实际编辑、切层／录制及持触取消、媒体六键、演示翻页和参考布局／盲输计时。正式包的 IPC 和历史实机证据见上表。 |
| L01、L02 · 生命周期 | 面板两种锁屏及面板离板短时 S0 睡眠 `PASS`。`NOT TESTED` · 持触或长时睡眠、触控点击与激光笔活动态适用的锁屏和睡眠唤醒。分别核对旧接触取消、首次有效绑定和新触单次交付。 |
| R02、R03、R05、U02、A01 · 环境 | `NOT TESTED` · 剩余环境。准备隔离的干净 Windows x64 客体，逐个覆盖缺失或不兼容运行时、首次真实登录／移除与任务栏闪烁。在普通 Windows 上执行实体 Tab 和 Narrator 复验。 |

联合验收保持未结项。稳定路径异常和核心安全试次仍有缺口，干净 Windows 为 `NOT TESTED`。维护者确认本轮
复验结束后推送 GitHub 的 `main`，正式 Release 延后。冻结的提交和 ZIP 校验值继续作为本轮取证依据。

## 2026-12-04 · 发行前 UI 收口

[子任务卡](../tasks/PRE_RELEASE_UI_POLISH.md)限定了发行前剩余试次。维护者在 Windows 11 Pro 26H2 build 26300.9457 的 VMware 客体中验证了 `9d035c4` 验收包的 .NET 缺失提示与安装后恢复、Agent 与 Settings 连接、普通规则及托盘。部分分发分支仍未覆盖，实体触控板因设备映射受限。界面、构建、实机复验和 VM 结果见[子卡执行记录](PRE_RELEASE_UI_POLISH.md#2026-12-04--vm-验收回报与收口)。维护者确认母子卡联合归档并授权正式发行。本记录的历史试次各自对应原包，最终包的补验和发布证据单独追加。

最终 ZIP 来自干净提交 `12cdb00f21e3768ae87dc50c1b02e91738496fd9`，SHA-256 为 `CB625970971C28C093D6E6003A3C29AA456A88F29F95DE005779D74812B34C17`。维护者确认最终包的 VM 校验、解压、首启、重开、普通规则及从托盘退出通过。正式附件已公开下载回读，与冻结包一致。C02、P02 和 T5 的原试次仍保留，未覆盖的实体和分发分支进入发布后计划。详见[正式构建、补验与回读](PRE_RELEASE_UI_POLISH.md#2026-12-04--正式构建补验与回读)。
