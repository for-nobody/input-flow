# InputFlow 品牌资源、许可与原生托盘集成记录

> 历史执行记录 · 2026-12-04（Australia/Brisbane）经维护者确认归档。
>
> 验收范围见[任务卡](../tasks/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md)。

## 开工与历史授权核对

- `main` 与本地 `origin/main` 均为 `33efaff`。开工时只有维护者的任务卡未跟踪。仓库及上级目录未发现适用的 `AGENTS.md`。
- 核对当前状态、文档治理、发布路线、联合验收卡、现有美术提案、冻结候选与源码入口。冻结候选为 `d4e74c2`，本任务完成后由联合验收重新冻结。
- `git log --all -- LICENSE artworks` 显示 MIT 正文在 `6558bfb` 加入，`v0.9.0` tag 没有 `artworks/`。本地可见品牌提交作者均为 `for-nobody`。GPL 字样只出现在 `452c9bb` 的提案候选说明，提案明确当时未决定。当前政策尊重任何先前有效授权，历史及实验来源的未验证范围见资源清单。

## 配置与协议决定

Schema v9 添加普通键鼠规则总开关 `input_rules_enabled`。v1～v8 读入时默认开启，读取不改动磁盘，保存沿用原子替换及备份。继续以 v1 IPC 传输，通过能力声明识别 v9，正式配置读回包含提交修订号，设置草稿与托盘变更都可在同一个运行时提交锁内核对旧修订号。窗口与托盘消费同一状态事实。触控板模式绑定和逐条规则偏好继续独立于普通规则总开关。

## A · 政策与资源盘点

- 软件继续使用原 MIT 正文。加入双语 [InputFlow 品牌政策](../../../governance/BRAND_POLICY.md)和[美术许可](../../../../artworks/LICENSE.txt)，其中保留历史有效授权。政策正文待维护者审阅。实验 SVG、早期源和参考图按[资源清单](../../../reference/ARTWORKS_RESOURCES.md)登记，已明确其保留用途和证据缺口。
- 旧设计提案作为历史快照归档，概念图保留并修正相对链接，新增[现行设计说明](../../../planning/INPUTFLOW_ARTWORKS_PROPOSAL.md)。两个正式品牌 SVG 和十二个托盘 SVG 添加 title、desc 和 RDF/DC 元数据。
- 本机可用的栅格化工具为 Chromium 158.0.8127.107 和 Node.js 26.13.1。逐份对照 `33efaff`，去除新元数据后 SVG 内容一致。相同渲染器在 16、32、256 px 下取得 42 组逐字节一致的前后 PNG，22 个正式导出文件重复生成的 SHA-256 全部相同。复验清单为 `target/acceptance/artworks-integration/brand-export-sha256.json`。Inkscape CLI 分支和 Inkscape 界面编辑待对应工具环境复验。

## B · 程序与 Windows 资源

- 应用图标和主题状态图标共 81 个透明 ICO 帧。Launcher 和 Agent 的 PE 嵌入主图标，Agent 另嵌 12 组状态图标。检查脚本实际读取 Launcher、Agent、Settings 的 PE 图标组，并检查尺寸、帧数及透明通道。Settings manifest 引用的模板资产已替换为正式导出物。
- Settings 窗口在 UI 线程按当前主题和状态更新 Win32 大小图标，缓存每窗当前的图标及 DPI。自定义标题栏和「关于」显示品牌标识。首次便携桌面试次曾发生管理器窗口恢复时 Settings 异常退出。Windows 记录了 WinUI 的 `0xc000027b` 和 `0x80040111`。后续改用明确所有权的 `WM_SETICON`，将管理器打开安排在 UI 布局之后，已有实例直接激活目标窗口。隔离复验见下文。Shell 固定或分组任务栏图标的行为仍需专门实测。

## C／D · 状态、开关与原生菜单

- Agent 观察已提交配置、真实暂停及后端健康，使用现有状态观察路径发布轻量快照。Hook 线程没有新增主题、菜单或 IPC 工作。可观察的触控板缺失可显示警告并保留配置入口，启动时确认配置不可读时禁用提交。Settings 通过现有双连接和进程观察呈现连接降级或已确认的异常退出。
- 托盘通过 `Shell_NotifyIconW` 使用当前主题的图标和 Unicode tooltip，主题读取失败使用 dark。菜单保持标准 Win32 操作和勾选，状态位图跟随图标缓存，并在菜单跟踪结束之前保留有效句柄。Explorer 恢复沿用 `TaskbarCreated`。
- 两项总开关走现有原子应用和配置核对。全局暂停不会修改两项偏好。Settings 正式保存携带修订号，过期返回 `config_changed`。托盘菜单中的变更请求同样携带打开菜单时的修订号。Manager 复用 Settings 单实例和现有关闭流程。

## E · 文档、发行与取证

- 根 README、用户指南和双语「关于」使用 **Flow your next input.**。便携包包含独立品牌政策、美术许可、MIT 正文和第三方声明。打包器校验 Windows 图标资源、PRI 和运行文件，并把包内链接映射到随包文件。
- 构建和试次使用 Windows x64 build `26300.9974`。开发联合构建使用 Rust `1.98.1` MSVC 和 .NET SDK `10.0.404`。沙箱用户未注册可解析的 Windows App Runtime，首轮便携预检返回 `0x80670016`。普通用户桌面重跑预检和双语冒烟成功。只使用隔离的程序解压目录、资料目录与测试配置。

## 本地候选与证据

本轮证据目录为 `target/acceptance/artworks-integration/`。正式验收须在维护者审阅后从干净提交重新冻结。

| 项目 | 结果 |
|---|---|
| 本地 ZIP | `verified-package/InputFlow-1.0.0-win-x64.zip`，12,500,037 bytes，基线 `33efaff`，`worktree_dirty=true` |
| SHA-256 | `1DCA2A861E3B9D5DB672A8DCCEE6AA25ACA036034F31BFD7F2A8A7D495EA3EF3` |
| 联合构建 | `scripts/package-release.ps1 -SkipRestore` 退出 0。Rust fmt、workspace 225 项通过／1 项默认略过、严格 Clippy、Release Agent／静态 CRT Launcher、WinUI Debug／Release、C# Protocol 7 项、Core 26 项、612 个双语资源键／156 个 x:Uid、开发和包内双语冒烟。见 `verified-package-build.log` |
| 程序化桌面 | `desktop-21006591/results.json`。从中文和空格目录、不同工作目录启动。同一包验证原生菜单、两个开关、暂停恢复、Manager 冷打开和原窗口最小化后重新激活，主窗及 Manager 正常关闭，托盘退出码 0 |
| 双语「关于」 | `about-718f51cc/results.json` 及两张实际窗体截图。两种语言均能获焦并打开四个离线许可入口，显示正确标语，480 × 400 px 有滚动提供者。Narrator 和实体 Tab 顺序待验 |
| 真实 IPC 与升级 | `upgrade-live-9f8bfe13/results.json`。公开 v0.9.0 Agent 保存的 v4 规则、v7 经典布局、v8 斜边布局迁入 v9 后保留语义。未来 v10 和独占锁文件拒绝应用并保留原始字节。`--live`、`--live-panel`、`--live-closeout` 全部通过，覆盖过期修订号拒绝、外部变更、保存读回及断线重连 |
| 独立复核 | ZIP 复算 SHA-256 一致，113 个文件和 60 项启动文件齐全。核对仓库及包内 15 份文档的本地链接。原生交互覆盖层的前台保留测试单独运行通过，见 `overlay.log` |

### 本机主题与高对比度复验

2026-12-04 在 Windows x64 `26300.9974`、96 DPI 下，以普通桌面用户执行 `scripts/package-release.ps1 -SkipRestore -OutputRoot target/acceptance/theme-acceptance/build-contrast`，退出码为 0。ZIP SHA-256 为 `302FF8B2A901B2F5072E7B1682D41051EDA3F1C9CD9767AAE47EF86AD7ABB358`。联合自动构建、包内双语冒烟及 81 帧图标审计均通过。

首次实测发现，黑色高对比度开启时，深浅偏好均为浅色，实际窗口背景却为 `#202020`，导致窗口选用了浅背景图标，菜单状态位图也难以辨认。修订后，Agent 和 Settings 在高对比度下按系统窗口背景选取状态图标，原生菜单用系统文字显示状态。

修正版经 Launcher 启动，同一 Agent、Settings 进程及 Settings 窗口依次经历深色、浅色、切回深色、黑色高对比度以及恢复原外观。每一步 Agent 均为 `ready`，通知区图标保持注册，原生菜单九行可读，两个开关的勾选保留。实际窗口小图标的哈希在深浅之间变化，在切回深色、高对比度及恢复后与初始深色一致。高对比度菜单状态行的位图为空，退出高对比度后恢复位图。回读确认系统自定义主题、深浅偏好、系统颜色和高对比度开关均恢复，InputFlow 用户配置 SHA-256 一致。验收结束后两个进程继续运行。

本机证据位于 `target/acceptance/theme-acceptance/`。`build-contrast.log` 记录构建，`desktop-e7658671/` 记录首次观测，`desktop-79b6f362/results.json` 及同目录 PNG 记录修正版。该试次覆盖 `All Active` 状态的窗口图标与标准菜单。Shell 通知区图标的像素、浅背景高对比度、主题读取失败和其他 DPI 仍待实测。

### T05 同环境菜单资源观察

单屏 96 DPI，关闭 Settings 后，各次用同一工具在 Agent 自身打开及取消菜单 100 次。样本在菜单已关闭时读取。CPU 为进程累计时间差，工作集与私有字节为最后一个样本。

| 样本 | 时长／CPU | 工作集／私有字节 | 句柄／线程／GDI／USER |
|---|---|---|---|
| 前基线 `d4e74c2`，`desktop-3d512148` | 5.79 s／0.30 s | 15.42／2.54 MiB | 202／10／11／19 |
| 品牌包首次启动，`desktop-fad5a3fa` | 9.58 s／0.73 s | 18.25／2.66 MiB | 207／10／15／20 |
| 品牌包已完成 Manager 及开关复验，`desktop-21006591` | 9.57 s／0.95 s | 21.32／3.48 MiB | 242／10／15／24 |

程序化菜单压力试次中，品牌包的耗时、CPU 和收尾工作集高于旧候选。新包各段的 GDI 保持 15，
预热后的线程、句柄和私有字节样本没有单调增长。仍需实际深浅主题快速切换、长时间空闲和混合输入采样。

### 验收矩阵

| ID | 本轮结果和仍需验证的范围 |
|---|---|
| B01 | 本地历史、署名和包内文件 `PASS`。维护者政策审阅待完成。独立来源待确认的图形限于历史、实验及参考档案 |
| B02 | 元数据、42 组渲染等值、链接 `PASS`。Inkscape 编辑环境 `NOT TESTED` |
| B03 | 可重复导出、81 帧 alpha 与尺寸 `PASS`。96 DPI 的 `All Active` 窗口小图标已完成深浅与黑色高对比度复验 |
| B04 | 三个 PE 的应用图标组、Agent 的 12 组状态图标与 PRI 审计 `PASS`。固定、分组任务栏及 Alt+Tab 实际图标覆盖待补 |
| S01 | 六状态优先级、四种开关组合和警告／错误叠加的自动测试 `PASS` |
| S02–S04 | 普通规则与触控板绑定分离的确定性测试、两项开关持久化、暂停期间修改偏好和恢复的程序化桌面 `PASS`。实体按住、模式取消和 F12 联合试次 `NOT TESTED` |
| S05 | 触控板不可用的托盘 Warning 与 Settings 无连接状态有程序化证据。事件重连与读回见 IPC 记录。Agent 受控 IPC 服务降级与恢复 `NOT TESTED` |
| S06 | 正常托盘退出码 0，六状态 Error 映射有自动测试。受控 Hook 致命故障和异常退出的实窗 Error `NOT TESTED` |
| S07 | 托盘持久化、配置修订号竞争和既有草稿保存测试有证据。快速双端操作及 Manager 正在编辑时的界面试次待补 |
| T01 | 96 DPI 深浅切换、黑色高对比度以及恢复后的 Settings 图标和原生菜单 `PASS`。Shell 通知区图标持续注册。主题读取失败、浅背景高对比度及 Shell 通知区图标像素 `NOT TESTED` |
| T02–T03 | 原生菜单次序、勾选、不可用项、取消、Manager 冷启动／复用／最小化恢复、Settings 关闭和 Agent 退出 `PASS`。实体键盘导航及实际通知区溢出待补 |
| T04 | Explorer 重启、锁屏、睡眠、多个显示器和其余 DPI `NOT TESTED` |
| T05 | 100 次程序化菜单试次及旧候选对照见上。长时、真实输入和主题频繁切换 `NOT TESTED` |
| A01 | 双语 UIA、标语、版本／架构、四个本地许可和窄窗 `PASS`。Narrator 待验 |
| D01／P01 | 双语文案、链接、包内许可、中文和空格目录启动及资源审计 `PASS` |
| P02 | 联合自动构建和包内冒烟 `PASS`。实体输入与待复验的联合验收场景保持开放 |

此轮品牌包结果作为历史证据。正式候选从集成托盘专项修复的干净提交重新冻结，并按[联合验收任务](../../v1.0.0-release/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md)复验受影响路径。Touch Click 实验功能继续默认关闭，历史 C02 跨窗错投保留 `FAIL`。

### 托盘专项补充

维护者确认菜单顶部暂以原生只读文字显示状态，通知区继续使用两主题六状态品牌图标。专项包复验了 96 DPI 的深浅主题与黑色高对比度、原生菜单快照、关闭与重新打开，以及中英规则页和托盘开关的双向同步。原试次仍按各自候选和范围引用。维护者确认联合归档，额外 DPI 档位及混合显示器（T04／TR08–TR09）、实际 Narrator 朗读（A01／TR20）均为 `NOT TESTED`。品牌政策正文审阅仍单独保留，其他未覆盖分支见[托盘专项记录](FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md)。
