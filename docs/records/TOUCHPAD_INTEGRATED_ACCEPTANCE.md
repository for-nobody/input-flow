# InputFlow · v1.0.0 便携发行与联合回归执行记录

> 2026-12-03（Australia/Brisbane）· 临时 ZIP 已构建，正式候选与实体联合验收待完成。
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

历史来源为[触控板 Stage 1～6](../archive/touchpad/README.md)、[迁移结项](../archive/touchpad-subsystem-migration/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md)、[防误触试次](../archive/touchpad-accidental-activation/README.md)和[启动器记录](../archive/portable-launcher/records/PORTABLE_LAUNCHER.md)。以下历史覆盖均为 `INHERITED`，C02 的既有失败为 `FAIL`。临时候选结果另记，正式候选仍须按任务卡重验。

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
