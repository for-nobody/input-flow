# InputFlow · v1.0.0 发行前 UI 微调与收口执行记录

> 2026-12-04（Australia/Brisbane）开工。范围见[子任务卡](../tasks/PRE_RELEASE_UI_POLISH.md)，历史试次见[母卡记录](TOUCHPAD_INTEGRATED_ACCEPTANCE.md)。

## 开工基线

- 分支 `main`，HEAD `aab162424e966e089787580b4ffa6b49a7d549b1`，与本地 `origin/main` 一致。开工时唯一工作树条目为 `?? docs/tasks/PRE_RELEASE_UI_POLISH.md`，保留维护者原文。仓库及上级目录未发现适用的 `AGENTS.md`。
- Windows x64 build `26300.9974`，系统显示版本 `26H2`。项目工具链为 .NET SDK `10.0.404`、Rust `1.98.1-x86_64-pc-windows-msvc`。工件与日志保存在 `target/acceptance/pre-release-ui-polish/`，正式包尚待冻结。
- 品牌与托盘专项以[归档证据](../../artworks/README.md)为继承基线。历史联合候选为 `d4e74c2cd682fa69feeb33626bb4e652ff974355`，ZIP SHA-256 为 `BA6FB1EB048D4C29E76F90BC1B67F58686C62E83035F82BF693495ECADE908DF`。
- C02 实验开启态跨窗口错投保持 `FAIL`，按子卡延期。RT01/P02 与 RT02/T5 的原始失败保留，复验结果单独记录。

## UI 改动

- 规则页为窄窗导航按钮留出连接提示的前导空间。长规则 ID 可以换行，草稿状态允许单独换行。筛选器的操作区与命令栏按钮对齐，规则行的开关与操作按钮垂直居中。规则开关的开关态使用中英资源。
- 设置页的诊断说明随可用宽度换行。触控板管理器的窄窗应用按钮避开导航按钮，预设侧栏与内容区顶部对齐。面板开关使用中英状态文字。
- 维护者在 VM 交接前指出了激光笔预设的样式框边界偏差。中文 850 × 670 窗口实测红环、黄点、蓝笔的「样式」框宽分别为 92、92、106 px。预设列表的选择按钮右边也因各行快捷键按钮宽度不同而相差约 4 px。下拉框使用表单列的可用宽度，预设列表共用列宽。调整前证据在 `pointer-alignment-before-zh/`，最终 VM 候选同尺寸复验见 `pointer-alignment-candidate-*/`。
- 布局改动集中在 Settings 的 XAML、窗口布局事件和两份资源。便携 Launcher、Agent、Settings Core 和 Protocol 二进制与调整前的同工具链基线逐字节一致，见 `baseline-local-binary-comparison.json`。

## 构建与候选身份

| 用途 | 基线提交 | ZIP SHA-256 | 证据 |
|---|---|---|---|
| 界面调整前 | `aab1624` 加已开始的文档工作树 | `8CD701A448123465A439083E6959D29B6A8E522B0A960F741928246223F28336` | `baseline-interactive-package/` |
| 初版界面改动 | `aab1624` 加工作树 | `3ED541991590E9E822C92A92882BAD25E2AA51CCC199C6D2DD5443C53276ADDC` | `working-tree-package/` |
| 本机复验包 | `aab1624` 加工作树，含管理器修正 | `7C6E1AA175D7981CD29190AE41443CC0359B50F4FD7546876ED3EE62409CB869` | `local-retest-package/` |

用正常 Windows 用户会话执行 `scripts/package-release.ps1 -SkipRestore -OutputRoot …`，使用已恢复的项目依赖。完整构建通过 Rust fmt、workspace（227 通过，默认忽略 1 项）、严格 Clippy、probe-cli、Release Agent/Launcher、协议 7 项、Settings Core 29 项、WinUI Debug/Release、双语资源和开发版与便携版启动冒烟。隔离账户基线构建完成到发布预检，Windows App Runtime Bootstrap 返回 `0x80670016`。同源代码在正常用户会话完整预检通过。日志见 `baseline-build.*.log`、`baseline-interactive.*.log` 和 `local-retest-build.*.log`。

本机复验 ZIP 共 12,506,797 字节，解压得到 113 个文件，60 个为清单列出的启动文件。独立解压核对 SHA-256、版本、x64 入口、必需与禁止项、PE 导入、许可及包内文档链接通过，见 `local-zip-audit.json`、`local-zip-files.txt` 和 `local-zip-native-imports.txt`。包使用共享 x64 .NET Desktop Runtime 10、与 Windows App SDK 2.5.1 Bootstrap 兼容的 Windows App Runtime 和可加载 `VCRUNTIME140.dll` 的 VC++ 运行库。包中包括 SDK 引导和投影、实际依赖、MIT、美术许可、第三方声明、品牌政策和上游许可。品牌政策正文仍待维护者确认。

独立 `experiments/touchpad-probe` 的 fmt、4 项测试、严格 Clippy 和构建均通过。

## 桌面巡检及程序化回归

本机复验包在 96 DPI 单屏捕获了中英、深浅两色各 22 张截图。采样包括常用窗口、窄窗和最大化状态。浅色取证由维护者授权，Windows 应用主题恢复并读回原值，见 `theme-restoration.json`。

| 巡检 ID | 桌面结果及证据 |
|---|---|
| UI01 · 规则页 | 544 × 510 的长 ID 在卡片内换行，普通及最大化窗口筛选和操作区对齐。对照 `before-en-US/rules-narrow.png` 和四个 `local-{dark,light}-{en-US,zh-CN}/rules-narrow.png`。 |
| UI02、UI03 · 规则编辑与 KeyPicker | 实窗打开编辑，进入并取消录制。比较 `editor-normal.png`、`editor-recording.png`、`editor-recording-cancelled.png`、`editor-narrow.png`。保留 KeyPicker 原生行内布局。 |
| UI04 · 设置 | 实窗设置页的窄窗说明可换行、可滚动。见 `settings-narrow.png` 和 `settings-narrow-diagnostics.png`。 |
| UI05 · 触控板入口与 Manager | 实窗双入口可打开。544 × 510 管理器按钮避开导航按钮。对照 `desktop-after-en-US/manager-overview-narrow.png` 与 `local-dark-en-US/manager-overview-narrow.png`。 |
| UI06 · 激光笔 | 审查实际页和动态编辑器。预设选择按钮采用统一右边界，样式框与预设名称、颜色字段同列对齐。见 `manager-presentation.png`、`manager-presentation-editor.png` 和预设边界对照。 |
| UI07 · 虚拟面板预设 | 预设列表顶端与管理区对齐，切窄窗后列表和操作区可滚动到达，开关显示当前语言。对照 `desktop-after-en-US/manager-panel.png` 与最终本机截图。 |
| UI08 · 画布 | 画布的工具栏、板面、说明与区域列表在常用和窄窗实际渲染，继续使用现有工具栏及溢出菜单。见 `panel-canvas.png`、`panel-canvas-narrow.png`。 |
| UI09、UI10 · 关于、弹窗与动态提示 | 中英「关于」窄窗和本地 MIT 弹窗可打开。录制中与取消提示可见。保留现有弹窗、链接和动态通知。见 `about-narrow.png`、`about-license-dialog.png` 和录制截图。 |

| 试次 | 已验证范围与证据 |
|---|---|
| SUI01 | `PASS` · 四组主题与语言，包含上述实窗导航、窗口大小及滚动覆盖。对应目录 `local-dark-en-US/`、`local-dark-zh-CN/`、`local-light-en-US/`、`local-light-zh-CN/`。 |
| SUI02 | `PASS` · 录制取消、规则新建、编辑、停用、删除，以及正式 Schema v9 文件读回。实际桌面证据 `ui-behavior/results.json`。 |
| SUI03 | `PASS` · 两个窗口共享草稿，管理器预设更改在应用前保留在草稿中，应用后可从正式配置读回。双语托盘试次也验证总开关开关态、跨重启偏好及普通规则草稿保护。见 `ui-behavior/results.json`、`desktop-rules-cf11df2f/`、`desktop-rules-87c5f2d1/`。 |
| SUI04 | `PASS` · 实窗修改激光笔颜色与样式、清除一个可选绑定、应用并读回。预设新建、复制、重命名、设默认、删除和读回通过。画布区域名称修改支持撤销、重做、保存到共享草稿、应用读回和放弃未保存修改。几何还有 Settings Core 确定性用例。见 `ui-behavior-complete/results.json` 与构建日志。 |
| SUI05 | `PASS` · 从实际 ZIP 解压冷启，并发与最小化复用、关闭 Settings 后 Agent 存活、托盘重开/退出、双语原生菜单无状态位图。附带复验缺 PRI、隔离 .NET 根、损坏程序、旧 Agent 冲突、就绪超时和恢复。见 `local-retest-package/verification-33f73d01/results.json` 及双语托盘结果。 |
| SUI06～SUI08 | 见下节的独立实体试次。 |
| SUI09 | `PASS` · 真实旧版 v4、v7 和 v8 配置读取、v9 保存、旧版回退、未来 v10 与不可读文件写保护。真实 IPC 的 `--live`、`--live-panel`、`--live-closeout` 通过。中英关于与包内版本、许可和链接检查通过。见 `upgrade-live-7c448e55/`、桌面关于截图、资源冒烟与 ZIP 审计。 |

原生交互覆盖层测试实际执行 1 项并通过，验证绘制更新与前台窗口保持，见 `local-overlay.out.log`。本机启动实际加载 .NET Desktop Runtime 10.0.15、Windows App Runtime 2.7.0.0 x64、Agent VC++ 14.52.37029.0。干净 Windows VM 仍待维护者执行。

## 实体试次

实体试次使用本机复验 ZIP 的解压副本、独立 Schema v9 配置与两扇目标窗。证据在 `field-operator/`。输入由维护者操作。目标窗为普通权限，采样为单屏 96 DPI。

| 试次 | 实际结果 | 证据 |
|---|---|---|
| SUI07 · 总开关关闭 | `PASS` · 短时同窗及跨窗对照，维护者确认没有跑焦。B 没有收到测试字符，关闭态无 Touch Click 合成点击。 | `off-before.json`、`target-A.log`、`target-B.log` |
| RT02/T5 · 总开关关闭 | 较长的 F5 持键先出现一次 `queue_overflow`。16 个暂扣事件完整回放，Agent 进入旁路，之后的右键直通。F12 实体恢复后，约 0.5～0.7 秒的三次独立命中均请求、插入 2 条，左框各接收一个 `2` 和一对标记按放，历史缺失按下未复现。这两个结果分开保留。 | `off-overflow.json`、`off-after.json`、`target-A.log` 1067～1078、隔离 `agent.log` |
| RT02/T5 · 触控板待机 | `PASS` · 实验总开关开启，Touch Click 关闭，其他板面模式未活动。三次达阈值的 F5 加右键均命中，较早的右键触发回放且无 `2` 动作。维护者确认本轮正常。 | `standby-before.json`、`standby-after.json`、双框目标日志、隔离 `agent.log` 1073～1130 |
| SUI06 · 普通规则与 F12 | `PASS` · 实体 F8 长按、A+B、F4+右键、F3 双击、F2+鼠标向右各一次命中。此前实体 F12 使隔离 Agent 从队列保护旁路恢复。 | `standby-after.json`、`target-A.log`、隔离 `agent.log` |
| SUI07 · Touch Click 单独关闭 | `PASS` · 触控板待机，`output_allowed=false`。维护者短样本回报正常，B 无字符交付。 | `standby-before.json`、`standby-after.json`、双框目标日志 |
| RT01/P02 · 完整按放对照 | `PASS` · 三轮绘制与临时鼠标往返分别保留 126、333、446 段，对照期间 A 无多余 `4`。清屏后退出时段数为 0。 | 隔离 `agent.log` 1517～1556 |
| RT01/P02 · 持住左 Alt | `FAIL` · 确认一次完整复现键序。首个 `4` 切到临时鼠标，约一秒后第二个 `4` 到达 A 左框，目标记录未标记的按下、字符和抬起，模式没有切回。维护者确认相同现象。本轮证据支持这一组完整键序，三组独立样本覆盖仍为 `NOT TESTED`。 | 隔离 `agent.log` 1616～1624、`target-A.log` 1596～1599 |
| SUI08 · 模式运行 | `PASS` · 激光笔进入、绘制、清屏和退出，F9 实体双击进入虚拟面板。面板活动时确认 1 次、请求及插入各 2 条，A 左框收到标记的数字 `5` 按放。Alt+2、Alt+1 有实体按放记录，维护者确认切换正常。面板结束时计数保持 1／2／2。 | `modes-before.json`、`modes-observation.json`、`finish.json`、`target-A.log` 1604～1607 |
| SUI08 · 活动面板 F12 补测 | `PASS` · 独立会话中实体双击 F9、触一次数字、实体 F12。维护者确认面板退出后再次触原 `5` 区未输出。Agent 为 `suspended=true`，面板为 `unavailable/paused`，最终计数 1／2／2，托盘正常退出 0。 | `field-f12/start-before.json`、`field-f12/finish.json`、`field-f12/finished.json`、该会话的隔离 `agent.log` |

关闭组的队列溢出触发了预期的防护旁路，也说明在本机键盘自动重复设置下，长时间持键可能早于右键操作触发旁路。六次有效命中均按预期交付，原 T5 单次缺失按下仍保留。这个区别需要进入维护者发行判断。隔离测试清场时 Agent 日志记录正常收尾，Hook 和日志线程均无 panic，输出失败及丢弃计数为零，双框和 Agent 进程已退出。

## 延期与遗留范围

原始状态及各子试次见[母卡执行记录](TOUCHPAD_INTEGRATED_ACCEPTANCE.md#遗留试次与发行判断)、[触控板 Stage 1～6](../../touchpad/README.md)和[托盘专项](../../artworks/records/FIX_TRAY_ICON_RENDERING_AND_INTERACTION.md#矩阵与剩余范围)。历史通过项在相应原候选下保留。本轮采样只覆盖执行过的分支。

| 原 ID | 仍保留的结果及处置 | 用户影响和后续复验 |
|---|---|---|
| C02 · 实验开启态 | `FAIL`，按子卡延期。历史第四版跨窗试次在约第 27 秒产生一次标记左击及 3 字符错投。 | 手动开启可能改变焦点。后续按同窗、跨窗自然打字和定向擦碰分别取证，延续实体目标与点击标记对照。 |
| D01、D02、C01、C03、C04 | 原矩阵未覆盖分支保持 `NOT TESTED`，延期。 | 补测第二设备、原生轻点开启与未知、临界长短触、持触期间暂停/录制/保存、真实提升窗口和部分插入。 |
| P01～P06 | 未覆盖的绝对定位、限时墨迹、缓冲上限、多屏多 DPI、热插拔、全屏可见性及会议共享分支保持 `NOT TESTED`，延期。 | 用独立屏幕拓扑和会议接收端逐项观察。P02 持键异常另记实体复验结果。 |
| O1、V01～V11 | 完整数字串、盲输计时、复杂几何及其它未覆盖场景保持 `NOT TESTED`，延期。 | 逐目标补测 Num Lock 两态数字串、区域边界、图层焦点、不同板面、媒体和放映。历史通过的四则、表格及几何样本仍引用原候选。 |
| L01～L06 | 长时/持触睡眠、更多活动模式及物理断连的剩余分支保持 `NOT TESTED`，延期。 | 对照旧接触零补发、首次绑定和恢复后新触的单次输出。原专项独立保留锁屏、S0 与 Explorer 的通过结果。 |
| R02、R03、R05、U02、A01 | 干净 Windows VM 的核心分发流程保留为发行前门槛。任务栏闪烁等扩展回退、125%／150%／200%、混合显示器、实体 Tab、高对比度和 Narrator 专项保持各自原状态。 | VM 记录实际运行库、预检、首启、重开、退出和可覆盖的自启动；显示和辅助功能扩展覆盖在发行后补测。 |
| T5 / G-POST | 30 分钟真实混合运行以及 1～2 小时、24 小时、72 小时和长期使用保持 `NOT TESTED`，延期。 | 继续使用[长测计划](../../../planning/POST_RELEASE_SOAK.md)，保留输入与资源趋势的会话和包身份。 |

## 2026-12-04 · VM 验收回报与收口

维护者完成 VM 验收并授权联合归档、构建和发布 v1.0.0。回报文件为
`target/acceptance/pre-release-ui-polish/vm-candidate-9d035c4-release/VM_HANDOFF.md`。
VM 候选来自干净提交 `9d035c418331cda68916e8731471449192c8fd87`，ZIP 12,507,274 字节。
本机复算 SHA-256 为 `F9A05D6823C9A8FD0FF689768571A468ACFD44B708BF87181DA6B1BDBC462D2A`，
与交接校验文件一致。原候选、校验文件和维护者原始回报独立保存。

| ID | 结果与覆盖 |
|---|---|
| VM01 | VMware 中的 Windows 11 Pro 26H2，build 26300.9457。维护者报告从 VM 桌面解压运行，并提供运行时实测值。VM 内独立哈希复算、含空格／中文路径和快照细节为 `NOT TESTED`。 |
| VM02 | `PASS` · 缺 .NET Desktop Runtime 时启动器显示 `0x80008083`，安装 .NET 10 后成功恢复。缺 Windows App Runtime、缺 VC++、不兼容架构、多项缺失、失败时进程状态及弹窗其它细节在该 VM 未单独取证。 |
| VM03 | `PASS` · 补齐 .NET 后从根入口运行，Agent 与 Settings 正常连接，普通规则和托盘可用。首启状态读回、重复启动、进程复用、配置写入后的重开和正常退出未逐项回报。 |
| VM04 | `NOT TESTED` · 不同工作目录、真实登录自启动、移动目录和移除。 |
| 实体触控板 | `BLOCKED` · VMware 将宿主触控板映射为鼠标，无法验证实体触控板功能。开启触控板偏好时观察到托盘警告，普通规则仍可运行。 |

VM 读回 Microsoft.WindowsDesktop.App `10.0.15`（通过 x64 SDK `10.0.404` 安装）、
Windows App Runtime `2.7.0.0` x64，以及 VC++ `14.40.33816.0`。这些值描述本次宿主条件。
早期 VM 候选的 Debug Settings 界面冒烟因本机应用控制策略为 `BLOCKED`。维护者当时授权用已构建的 Release 产物生成 VM 候选。该包的便携预检和中英启动冒烟均通过。

本轮发行范围收口，实验开启态 C02 和持续持左 Alt 的 P02 继续为 `FAIL`，T5 较长持键触发队列旁路的样本保留。未覆盖分支见[发布后计划](../../../planning/POST_V1_0_0_FOLLOW_UP.md)。正式发行包重新构建、审计并按子卡复核与 VM 候选的差异。

## 2026-12-04 · 正式构建、补验与回读

正式 ZIP 构建自干净提交 `12cdb00f21e3768ae87dc50c1b02e91738496fd9`。`package-release.ps1 -RequireClean` 完成 Rust fmt、227 项 Rust 测试（1 项默认忽略）、严格 Clippy、原生 Release 和 WinUI Debug/Release 编译、C# Protocol 7 项及 Settings Core 29 项。Windows 应用控制拦截 Debug Settings 界面冒烟，事件为 Code Integrity 3033、3077，该步骤记为 `BLOCKED`。经维护者批准，在同一干净提交以 `package-release.ps1 -SkipBuild -SkipRestore` 使用已编译的原生 Release 产物、构建便携 Settings 并打包。便携预检和中英启动冒烟均通过，打包退出码为 0。未修改系统应用控制策略。

独立解压审计核对了 113 个文件、60 个启动文件、x64 入口与 PE 导入、许可、依赖和包内链接。清单为 `v1.0.0`、`release`、`worktree_dirty=false`。最终 ZIP 和旧 VM ZIP 的文件路径完全相同，107 个文件内容一致，含 Launcher、Agent、PRI 和所装载的包内依赖。Settings EXE 与三份项目 DLL 的内容哈希和构建提交版本发生变化。其余两处变化为发行说明和包清单。两次构建之间的 Git 差异均为 Markdown。

| 产物 | 最终 SHA-256 |
|---|---|
| `InputFlow-1.0.0-win-x64.zip`（12,507,546 字节） | `CB625970971C28C093D6E6003A3C29AA456A88F29F95DE005779D74812B34C17` |
| `SHA256SUMS.txt`（95 字节） | `0DBAA30DA23BE2447204CC678CD845203F0ED3AD92F66DC45B78232B3A971336` |
| `InputFlow.exe` | `A6B5366F76EC8AD2C7A361596C1D354E64A77709A3F8F701CA0BB9AF2734BDD8` |
| `inputflow-agent.exe` | `BBBAF9A77C39FF790BCE9B83F62582F9F490F508E642E860348EF9AA15C9C591` |
| `InputFlow.Settings.exe` | `DF983DF4C16DC62C6369EFF2ABCFA4F61C5A24281F961D613F9C6C858BCC2472` |
| `InputFlow.Settings.dll` | `B1AF28D4BEE1486FBD158603C69036A918A0FF0C0AC8836B5ABFC7786D6C2954` |

| 试次 | 结果与边界 |
|---|---|
| R01 / 本机启动器 | `PASS` · 从含空格和中文的目录冷启、Agent 与 Settings 就绪、重复启动复用、最小化恢复、关闭后重开、托盘打开设置。程序化检出了缺 PRI、缺或架构不匹配的 .NET、损坏入口、旧 Agent 冲突和就绪超时。 |
| 本机双语 Settings | `PASS` · 中英「关于」和 MIT 弹窗、三组激光笔预设样式及选择行实际边界、代表性规则的新建、编辑、停用、删除和保存读回。另完成激光笔和面板草稿回归。 |
| 本机托盘退出自动化 | `BLOCKED` · 菜单辅助功能接口返回 `DISP_E_MEMBERNOTFOUND`，两种语言的隔离试次由测试工具清理。旧候选 Agent 已从原路径按原参数恢复。最终包正常托盘退出由下面的直接 VM 操作确认。 |
| 最终 ZIP 的 VM 补验 | `PASS` · 维护者核对同一 SHA-256 并完成解压、根入口首启、关闭后重开 Settings、一条普通规则及托盘退出，确认发布。未重新执行其它缺运行时、实际自启动或实体触控板分支。 |
| GitHub 正式发布 | `PASS` · 2026-12-04 17:44:59 AEST 发布，`isDraft=false`、`isPrerelease=false`。远端附注 tag 解引用为实际构建提交。两份公开附件未使用认证下载并逐份核对哈希、大小与 `SHA256SUMS.txt`。ZIP 回读 SHA-256 与 VM 补验及本机冻结值一致。[GitHub Release](https://github.com/for-nobody/input-flow/releases/tag/v1.0.0) |

证据在 `target/acceptance/pre-release-ui-polish/final-v1.0.0/`，含 `standard.*.log`、`release.*.log`、`final-audit.json`、`final-files.txt`、`final-native-imports.txt`、`package-differences.json`、`managed-versions.json`、`desktop-*/results.json`、`desktop-run.json`、`release/verification-6f3208c3/results.json`、`FINAL_VM_CHECK.md` 和 `github-public-verification.json`。本节通过发行后的文档提交补记，`v1.0.0` 指向 ZIP 的原构建提交。
