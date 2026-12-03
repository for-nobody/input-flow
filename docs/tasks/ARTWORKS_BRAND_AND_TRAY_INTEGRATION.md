# InputFlow · v1.0.0 品牌资源、许可与原生托盘集成

> 文档类型：Codex 实施任务卡\
> 状态：维护者已确认设计方向，待实施与 Windows 实机验收\
> 建议位置：`docs/tasks/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md`\
> 发行目标：正式版 v1.0.0，Windows x64 便携 ZIP\
> 执行关系：先完成本卡，再冻结并执行 `docs/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md` 的最终发行候选回归。

## 1. 目标与实施边界

将维护者已绘制的 InputFlow 品牌 SVG 正式接入程序、Windows Shell 和文档；确立独立品牌版权与授权体系；以低开销的原生 Win32 托盘菜单提供状态与功能控制；统一各个可观察入口的真实状态和发行文案。

本卡是独立的 release 前置任务，不取代触控板联合验收卡，不新建安装器、不添加运行时自动安装、不引入常驻 UI 进程或第三方托盘框架，不重做防误触算法、不增加新的托盘状态类别、不重新设计现有手绘品牌图形。Touch Click 继续为默认关闭的实验功能，C02 跨窗错投历史 FAIL 不因本卡而改变。未经维护者明确授权，不提交 tag、不推送、不发布 Release。

### 1.1 开工检查

- 记录实际 HEAD、`git status --short`、已有改动；读取适用的 `AGENTS.md`（若存在）、`docs/governance/DOCUMENTATION_POLICY.md`、`docs/status/CURRENT_STATUS.md`、`docs/planning/RELEASE_ROADMAP.md`、`docs/tasks/TOUCHPAD_INTEGRATED_ACCEPTANCE.md` 和现有 artworks 提案。
- 以工作树为准核对下列快照定位点，不假定当前分支完全相同；保留维护者未提交的美术工作。
- 开工时创建 `docs/records/ARTWORKS_BRAND_AND_TRAY_INTEGRATION.md`，记录每阶段实际证据；结束时先更新记录，再更新当前状态与 README 摘要。通过后按文档治理归档本卡和记录。
- 联合验收卡曾将品牌资源、协议和 Schema 改动列为需独立授权范围。本卡授权品牌集成以及实现两项开关、状态同步与 Manager 激活所必需的最小变更；非必要的协议、Schema 或架构变化不在范围内。确有必要时记录兼容方案与影响；超出以下行为约定的变化由维护者决定。

### 1.2 已检查的快照定位点

| 位置 | 当前基线与工作入口 |
|---|---|
| `artworks/brand/logo-layered.svg`、`logo-symbol.svg` | 正式手绘主图形；保留编辑源 |
| `artworks/brand/legacy/` | 历史 SVG 与 PNG 导出，不作为正式构建输入 |
| `artworks/icons/tray/{dark,light}/` | 各 6 个状态 SVG，合计 12 个 |
| `artworks/icons/tray/experiments/touchpad-symbol.svg` | 独立实验图形，来源和用途需明确 |
| `artworks/figures/` | 7 张提案参考图，不能当作实际运行截图或正式图标 |
| `artworks/INPUTFLOW_ARTWORKS_PROPOSAL.md` | 仍含 GPL 候选及旧标语，待迁移并更新 |
| `crates/inputflow-windows/src/platform/shell.rs` | 现有 TrayHandle、Win32 菜单、Shell_NotifyIconW、IDI_APPLICATION、暂停通知 |
| `apps/inputflow-agent/src/main.rs`、`src/ipc.rs` | Agent 托盘事件循环、现有 Settings 激活与 IPC 服务、状态 revision |
| `crates/inputflow-runtime/src/lib.rs`、`crates/inputflow-config/src/config.rs` | RuntimeStatus、RuntimePhase、配置及应用机制；当前 Config 无独立普通规则总开关 |
| `apps/windows-version-resource.rs`、Agent/Launcher 的 `build.rs` | 现有 Windows VERSIONINFO/manifest 资源编译，可扩展 ICON 资源 |
| `apps/settings-winui/InputFlow.Settings/` | Assets、MainWindow、TouchpadManagerWindow、MainPage、AppResources、en-US/zh-CN .resw、项目与包 manifest |
| `scripts/build-windows.ps1`、`scripts/package-release.ps1` | 构建、ZIP 文件清单及本地法律文件复制；包内 README 来自双语用户指南 |

## 2. 许可与品牌治理（先实施）

### 2.1 已定许可

| 范围 | 许可／政策 |
|---|---|
| 项目原创软件代码、构建脚本、测试及通常的技术文档 | MIT License |
| 现有 InputFlow 品牌图标、衍生状态图标及其导出物 | Copyright © 2026 for-nobody. All rights reserved. |
| 品牌使用授权 | InputFlow Brand Policy |
| 第三方代码、素材、参考图 | 各自原有许可和署名；不得擅自重新授权 |

不引入 CC BY 4.0，不修改 MIT 正文，不新增对 MIT 代码商用、修改或再分发的限制。All Rights Reserved 是保留版权声明；品牌政策是对特定使用授予许可的条款，两者配合，不将前者描述为 OSI 开源许可证。不要声明未核实的注册商标或使用 ®。

### 2.2 许可文件与品牌政策

- 根 `LICENSE` 保留 MIT 原文及 `Copyright (c) 2026 for-nobody`；双语 README 明确 MIT 适用软件，品牌图标另受政策约束，第三方资源按各自条款。
- 新建 `artworks/LICENSE.txt`，独立说明版权人、保留权利声明、具体覆盖路径与生成文件、品牌政策所在路径及项目 URL。可采用双语，至少覆盖英文和中文读者。实验图形若确属维护者品牌家族，一并管理；来源不明时标为待确认，不作原创归属承诺。参考图逐项登记来源和授权，不能仅因放在 artworks 就声称全部权利归属维护者。
- 新建 `docs/governance/BRAND_POLICY.md`（名称：InputFlow Brand Policy）。按文档治理不在根目录新增第三个 Markdown。英文与中文内容应语义一致，可在同一文件分节。政策至少明确：
  - 允许正常使用官方程序、分享或商业分发未修改官方软件、编译原样源码、Fork、私人开发测试及内部修改、真实的教程/评测/截图/报道、为提交贡献必要的品牌资源使用；要求不误导官方身份并保留适用声明。
  - 允许 MIT 代码独立衍生、重新命名及商业化；对外发行实质修改版时使用自己的标识，使用官方品牌标识作为修改版产品身份须获得维护者许可。准确说明来源的合理引用不等于冒充。
  - 不授权无关产品使用品牌标识、冒充官方发行方、虚假背书或合作关系；不限制法律本身允许的合理使用，不对软件 MIT 权利附加条件。
  - 明确授权范围、申请额外授权的项目联络入口（可采用真实 GitHub 仓库的联系/Issue 入口，不编造邮箱），历史有效授权不受追溯撤销。
- 对已公开历史资源，核对本地可用 Git 历史、tag、此前 MIT/GPL 许可范围和贡献来源。没有完整历史就记录 `NOT TESTED` 或待维护者确认；不得声称新声明撤销旧许可，也不得对未掌握权利的贡献或第三方素材单方面重新授权。政策不等同于商标注册或法律意见。维护者审阅最终政策文字后才进入发布候选。
- 发行 ZIP 同时提供 MIT 全文、品牌政策、美术许可及必要第三方声明；建议根目录 `LICENSE.txt`、`BRAND_POLICY.md`、`ARTWORKS-LICENSE.txt`（由 `artworks/LICENSE.txt` 原样复制）及现有 `THIRD-PARTY-NOTICES.txt` / `Licenses/`。包内政策的路径引用应适配 ZIP；不得产生无法打开的相对链接。

### 2.3 SVG 元数据

对确认属于维护者的正式品牌及状态 SVG（2 主标识 + 12 状态图标）、确认归属的实验 SVG，以及适用的历史品牌 SVG，补充或校正标准 SVG `title`、`desc` 与 RDF/DC metadata（如 `dc:title`、`dc:creator`、`dc:rights`）。记录具体图形名称、用途、`for-nobody`、版权声明、品牌政策 URL/仓库路径。不要使用虚构的 CC/SPDX 标识或让 Inkscape 错误显示为 CC 授权。第三方图形保留其许可元数据；历史源如果修改会造成历史失真，使用独立清单声明而非覆盖旧许可。

保留 Inkscape 图层、ID、路径、viewBox、透明度、颜色和编辑性。元数据编辑前后渲染比对，禁止重画、自动美化或意外修改外观。导出格式不能保存完整 SVG 元数据时，通过资源清单和随包许可延续声明。不得仅依赖 SVG 内部元数据传递授权。

## 3. Artworks 目录整理与设计提案更新

允许重组，建议优先保留已有可理解目录结构；以下为目标职责，不要求为追求目录形式制造空文件夹：

```text
artworks/
  LICENSE.txt
  brand/
    logo-layered.svg
    logo-symbol.svg
    legacy/                 # 历史资源，不参与正式构建
  icons/tray/
    dark/                   # 6 个 SVG
    light/                  # 6 个 SVG
    experiments/            # 非正式运行资源
  figures/                  # 概念图
  exports/                  # 仅在确有必要时存放可复现导出物
```

- 维护源文件 → 导出产物 → 实际程序路径 → 用途 → 许可/来源映射清单，建议放在 `docs/reference/ARTWORKS_RESOURCES.md`；包括每个状态和主题、各个 manifest/PRI 资产与图标入口。不要在程序资产目录和 exports 中重复维护同一二进制；确定唯一可追踪导出路径。
- 将现有 `artworks/INPUTFLOW_ARTWORKS_PROPOSAL.md` 移至 `docs/planning/INPUTFLOW_ARTWORKS_PROPOSAL.md`（或若已完全替代则按治理归档并建立现行设计说明）；同步图片相对路径、README、引用及链接。保留原图和设计历史，明确概念图不代表最终实现。移除活动文档中 GPL 候选、旧标语及未确认菜单方案的现行效力，改为已定许可、六状态、主题回退、原生菜单与本卡引用。
- 网站、动画、完整功能图标库及未绘制的其他品牌变体不作为本次阻塞项。历史提案中的构想可标为未来计划；禁止将未实现事项标为已完成。

## 4. 正式图标导出与程序资源接入

### 4.1 可复现导出

优先复用现有 Windows 构建环境。建议提供显式 `scripts/export-artworks.ps1`（或等价轻量工具），使用维护者已用的 Inkscape CLI 导出 PNG，再用明确的可复现 ICO 打包流程。记录工具版本、命令、输入与输出路径、尺寸、透明通道和校验方式。导出工具仅供开发使用，不成为程序或便携 ZIP 的运行依赖；日常构建可使用已提交/已生成且可校验的正式资源，不隐式联网下载工具。构建缺失必要资源时明确报错，不回退发布模板图标。

- 应用图标从 `logo-layered.svg` 导出；About/README 优先按视觉适配使用 `logo-symbol.svg` 或主标识。不得随意改变维护者设计。
- 应用 ICO 建议覆盖 16、20、24、32、40、48、64、128、256 px；托盘 ICO 至少覆盖 16、20、24、32、40、48 px。验证实际多尺寸帧及 alpha 通道，不以单尺寸图片改扩展名。保留透明边距，分别在真实深浅背景查看小尺寸清晰度。
- 生成 12 套托盘 ICO（6 状态 × 2 主题）以及 Settings 窗口状态呈现所需的等价 PNG/ICO。尺寸和产物映射记录在资源清单中；不用设计提案截图或旧图标拼凑。
- 检查导出可重复性；若工具编码元数据导致字节变化，记录原因并验证尺寸/像素一致。普通 release 构建不得无理由重写 SVG。

### 4.2 Windows 入口与显示策略

| 入口 | 图标及行为 |
|---|---|
| ZIP 根 `InputFlow.exe`、Agent、Settings 的 PE 图标，资源管理器、Windows 搜索/开始菜单快捷方式 | 固定官方应用图标；不在运行时修改 EXE 或快捷方式，不依赖 Explorer 图标缓存强刷 |
| Settings、Touchpad Manager 及其他现有独立窗口的任务栏、Alt+Tab、窗口图标 | 使用对应当前六类状态的运行时窗口图标；若 Shell 固定/分组图标限制导致任务栏仍显示应用图标，记录实际系统行为，不伪造已实现。左上角标题栏使用品牌标识并与动态状态保持一致（有独立状态图标时可复用） |
| 系统托盘通知区域 | Agent 原生托盘，实时显示当前状态和主题对应图标，tooltip 同步 |
| About | 正式品牌标识、标语、版本、许可，不将瞬时状态误作固定品牌标识 |
| Settings Assets / manifest / PRI | 替换实际使用的模板占位图（含 AppIcon.ico、Square、Wide、Splash、LockScreen、Store 等现存条目）；为不同规格导出合适图形，核查实际使用情况后删除不必要项并同步引用 |

在 `apps/windows-version-resource.rs` 及两个 Rust build.rs 中复用现有 rc.exe 流程，为 Launcher 和 Agent 嵌入主 ICO；Agent 的托盘图标优先作为 PE 原生资源嵌入，避免常驻依赖外部文件及开发机绝对路径。使用稳定唯一资源 ID，确保 Cargo 对图标变化重新构建；保留 VERSIONINFO 与 manifest、非 Windows 编译分支。Settings 继续用 `<ApplicationIcon>`、`AppWindow.SetIcon` 等现有机制，必要时使用受支持的 Win32 窗口图标更新接口。检查 `.csproj`、复制路径及发布输出，确保无重复 Content 规则及资源缺失。

本项目为便携 ZIP，不要求新增开始菜单快捷方式或注册安装包；“Windows 菜单栏实时状态”在本卡解释为运行中的窗口/任务栏及托盘，而不是静态开始菜单/EXE 图标。Windows Shell 对固定、分组、缓存图标有自身控制，应如实区分。

## 5. 六类状态、真实来源与同步契约

### 5.1 状态定义（固定六类）

| 状态 | 文件基名 | 判定 |
|---|---|---|
| Rules Active | `rules-active` | 普通键鼠规则总开关启用，触控板总开关关闭；无更高优先级状态 |
| Touchpad Active | `touchpad-active` | 普通规则总开关关闭，触控板总开关启用；无更高优先级状态 |
| All Active | `all-active` | 两类功能总开关都启用；无更高优先级状态 |
| Paused | `paused` | 全局暂停，或两项总开关均关闭；区分 tooltip/详情文案中的原因 |
| Warning | `warning` | IPC 通信失败/中断或其他可观察的功能降级，现有已生效的软件与配置仍可运行，或暂时不能确认运行健康；不是已经确认的致命后端故障 |
| Error | `error` | 有明确证据表明 Rust 后端无法继续维持已生效功能/安全运行，例如核心 Hook/Runtime 不可恢复失效、已确认的 Agent 异常退出或无法启动 |

优先级固定为 `Error > Warning > Paused > All Active / Rules Active / Touchpad Active`。无第七个 Running/Idle 图标；Running 只可作通用描述，不替代具体状态。功能开关状态不从 rule_count、用户当前有无书写规则、是否正在触摸或某一瞬时输入事件猜测；无规则时允许 Rules Active，tooltip 可附无可用规则的事实。设备确实不可用且用户已启用相关功能时，可按实际降级显示 Warning；用户主动关闭实验功能、录制、F12 安全旁路、正常锁屏/睡眠与短时恢复不得一律视为错误。F12 暂停按全局暂停语义显示。历史 last_error 或单次可恢复注入失败不可直接永久锁定 Error；建立明确健康分类、恢复条件和日志。

### 5.2 IPC 与进程生命周期边界

- Agent 是运行事实的权威来源，托盘窗口由 Agent 自身所有。Agent 不需要通过 IPC 向自己询问状态；直接消费 Runtime/IPC 服务健康与已提交的配置事实。Settings 使用现有 `AgentConnectionCoordinator`、状态订阅、重连及有界查询。
- Settings 未打开或正常关闭，不是 IPC 故障。仅在实际连接失败、事件通道故障、Agent 可观察的 IPC 服务异常等情况显示 Warning；Settings 侧 IPC 不通且无证据证明 Agent 已死时，Settings 自身显示 Warning（保留最后确认状态的说明、禁用不安全控制）。Agent 仅对自己可观察到的服务异常显示 Warning；无法传送的客户端局部错误不能假定已同步到托盘。
- 确认 Agent 异常退出或 Runtime 致命失效时，仍存活的 Settings 使用 Error；Agent 仍有健康的托盘线程时可在安全收尾期间显示 Error，并记录原因。若 Agent 进程整体退出/崩溃，托盘所有者已经不存在，Windows 将清理通知图标（可能暂时留有幽灵图标），不承诺继续显示 Error。正常退出不作为错误；Launcher 预检缺依赖/启动失败继续走原有可诊断提示，不新设监控进程。Settings 与 Agent 均退出后没有动态状态 UI。
- 连接恢复、后端重新就绪或降级解除后，重新获取完整状态，按同一映射恢复显示；禁止靠固定延时盲目清错。旧 revision/旧连接世代的更新不得覆盖新状态。没有新事实时保持状态，不每次触碰/按键刷新图标。

### 5.3 两项总开关与 Pause All

1. **Enable Input Rules**：独立的普通键鼠规则总开关，关闭时不删除规则、不逐条改写 `rule.enabled`、不改用户绑定，且不阻止触控板所需的模式快捷键和安全旁路。重新开启恢复原有逐规则选择。新配置及旧 Schema 迁移默认开启，以维持已有普通规则行为。
2. **Enable Touchpad**：复用现有触控板实验总开关 `touchpad.experimental_enabled` 或经核验等价的权威字段。关闭时所有该子系统输出和活动模式安全停用，保留 Touch Click、激光笔、虚拟面板和预设的独立偏好；重新开启不擅自开启默认关闭的 Touch Click。不从 `click_enabled` 单独推断总状态。
3. **Pause All / Resume All**：复用全局暂停/恢复路径和 F12 行为；暂停覆盖两项总开关但不改写它们，恢复保持暂停前/暂停期间明确设置的组合，不能把原来关闭的功能打开。菜单勾选反映已提交的偏好而不是暂停后的瞬时输出。两项都关闭但全局未暂停时显示 Paused，菜单仍根据真正的全局暂停标志显示 Pause All；两者均关闭时 Resume All 不擅自打开任何开关。
4. 建议总开关与现有配置持久化一致，普通规则总开关需要新增持久字段时，使用现有版本化迁移、Rust/C# 协议与配置契约、默认值、向后读取及未来 Schema 写保护机制；避免随意升级协议版本。先在记录中说明所需最小变更及兼容影响，再实现与测试；若无法在现有兼容设计内安全实现，保留现有行为并标 BLOCKED，而非重写整套规则引擎。
5. 托盘开关与 Settings 的对应控件/已保存状态必须可互相观察和控制。若普通规则总开关尚无设置入口，添加最小的双语控件。复用原有 validate/apply/persist/reconcile、权限和写保护；不能直接编辑 JSON 绕开 Runtime，不能丢失 Settings 尚未保存的草稿，也不能由陈旧草稿静默覆盖托盘新变更。处理快速点击、并发提交、失败与回滚：待确认期间禁用重复操作或合并请求，失败保留上一次已确认状态，显示可诊断信息。对有效按住的键、鼠标、触控模式使用现有安全取消与释放机制，禁止粘滞键、孤立注入或旧动作补发。
6. 将纯状态映射、已确认配置、健康等级和 revision 抽象成轻量 presentation snapshot，由 Agent 权威状态生成，Settings 通过现有 IPC 契约消费，并补充其本地可观察的连接健康。复用现有事件与通知，不为图标单独高频轮询。状态变化时非阻塞通知托盘消息线程，跨线程传递最小不可变快照；不得阻塞低级输入 Hook、Raw Input 或持有锁跨 UI/IPC 操作。

## 6. 深浅主题与 Win32 图标生命周期

- 首先检测 Windows 当前系统主题（托盘/任务栏系统主题与 Settings 应用主题可能不同；托盘按实际系统主题选择，窗口可结合实际背景），核实 `dark` 和 `light` 源图的背景适用含义。系统深色使用 `dark/`，浅色使用 `light/`；无法检测、值不合法或读取失败，一律回退 `dark/`，这是维护者确认的固定策略。不得用时钟猜主题，不更改用户系统设置。
- 监听适用的系统设置、主题/DPI/显示变更事件；按实际需要更新，不为主题增加后台轮询。高对比度下优先可辨性和原生菜单的系统设置，记录资产可读性，不自行增加第七状态。
- 扩展 `crates/inputflow-windows/src/platform/shell.rs` 的既有 `Shell_NotifyIconW` 路径：`NIM_ADD`、必要时 `NIM_SETVERSION`、`NIM_MODIFY`（图标/tooltip）、`NIM_DELETE`。复用或补齐 `TaskbarCreated` 恢复、锁屏/解锁、睡眠唤醒、Explorer 重启、DPI 切换和退出清理，保证单实例、无重复托盘图标。
- 资源缓存有界（状态 × 主题 × 必要尺寸），仅真正状态/主题变化才更新；菜单打开时取得最新确认快照。HICON/HBITMAP/HMENU 区分共享和自有句柄，按 Win32 契约管理生命周期，不能提前销毁仍被使用的句柄，也不能销毁共享系统图标。失败记录有界重试，不无限刷日志。保持现有低资源消耗目标、原生消息循环和正常双击打开设置。
- 实测多 DPI/显示器、图标尺寸、透明度及主题切换；对于 Settings `AppWindow.SetIcon` 和标题栏更新，必须走 UI 线程并正确清理资源。禁止通过频繁重启窗口、Agent 或 Explorer 来达到刷新效果。

## 7. 原生托盘右键菜单

维护者已选择标准原生 Win32 菜单（CreatePopupMenu/AppendMenuW 或等价原生接口、TrackPopupMenu），以性能和稳定性为先。之前 `figures/06-tray-menu-reference.png` 仅作为布局/语义参考。不开发自绘 Fluent 弹出面板，不引入 WinUI 依赖到 Rust Agent，不模拟同一行左右两套独立命令。

### 7.1 最终信息顺序（英文示例）

```text
[状态图标] InputFlow — All Active       # 不可点击状态标题
           Open Settings               # 独立命令
──────────────────────────────────────
         ✓ Enable Input Rules          # 原生勾选
         ✓ Enable Touchpad             # 原生勾选
           Open Touchpad Manager       # 独立命令
           Pause All                   # 暂停时 Resume All
──────────────────────────────────────
           Exit InputFlow
```

原生菜单支持时使用原生 item bitmap、默认项粗体等呈现能力；状态头优先显示图标及状态文字，Open Settings 紧随其后。标准菜单不能保证自定义大字号/字重、标题同一行右侧按钮或不同字号，本卡接受原生样式的自然限制；若装饰导致不可读或破坏勾选/高对比度，保留原生文字而不自绘。禁止为视觉布局牺牲性能、键盘访问和系统主题。

### 7.2 命令与行为

| 命令 | 行为与限制 |
|---|---|
| 状态标题 | 非交互；当前图标/状态语义与通知区和 tooltip 一致，必要时说明降级原因 |
| Open Settings | 复用现有 Agent 启动/单实例激活路径，恢复最小化/已有窗口；双击托盘继续执行相同操作 |
| Enable Input Rules | 原生勾选，按第 5 节提交开关请求，真正成功后更新 |
| Enable Touchpad | 原生勾选，按第 5 节复用实验总开关 |
| Open Touchpad Manager | 触控板总开关有效且连接/功能允许时启用；独立菜单项，不能隐式开启实验功能。复用现有 Settings 主窗/Manager 单实例及关闭保存逻辑。Settings 未运行时通过轻量激活参数启动并导航，已运行时转交激活请求；已有 Manager 聚焦复用，不能创建重复窗口或丢草稿。 |
| Pause All / Resume All | 依据真实全局暂停标志动态切换，保留功能偏好；复用安全释放和 F12 逻辑 |
| Exit InputFlow | 沿用安全停止、释放输入、移除托盘与清理逻辑；不强杀用户的 Settings 或抹去未保存草稿，按既有退出契约处理并记录实际行为 |

- 增加必要的 `TrayEvent` 事件及 Agent dispatch，菜单线程只发事件，不直接执行长耗时 IO。不能静默丢弃造成状态错误的命令；队列满、失败、断连应有安全可观察行为。菜单显示的快照与命令执行时的 revision 冲突时重新校验，而非盲切过期状态。
- Warning 时仍允许不依赖故障服务的安全命令及 Open Settings/Exit；不能安全提交的开关和 Manager 禁用并说明原因。Error 时优先安全停止，禁用不能保证安全的操作；仍能展示时保留退出和诊断入口，不在菜单中新增未经批准的功能。
- 保持原生菜单键盘导航、Esc/点击外部关闭、正确焦点归还、屏幕边缘定位、非主屏坐标、原生高对比度、Windows 通知区溢出区行为。确保弹出菜单期间状态变化不导致句柄失效；若无法安全更新打开中的菜单，则关闭后重开显示最新状态，点击时重验。
- 托盘菜单、tooltip、状态文字及诊断内容按项目既有 en-US/zh-CN 本地化策略实现；若 Agent 目前只有英文资源，建立最小可复用语言选择机制并与现有设置语言/系统回退契约对齐，不为了本地化增加常驻 Settings。资源切换按既有语言生效时机，记录实测。UTF-16 tooltip 按缓冲容量截断且不产生无效代理对。

## 8. 标语、双语 README 与 About

正式标语固定为 **Flow your next input.**（品牌文案为维护者选定的 `flow your next input`，此处采用英文句首大写和句号的展示格式）。中文界面可保留英文标语，中文功能说明独立本地化，不替换英文品牌标语。移除现行文档中的旧标语 `Your input. Your rules.`；历史记录可保留原文并标记历史。

- 更新根 `README.md`、`README.zh-CN.md`、`docs/guides/USER_GUIDE.en-US.md`、`docs/guides/USER_GUIDE.md`、现行美术提案及包内 README 的生成来源。核查其他现行 README 和文案，不机械替换历史归档。根 README 可以展示官方 Logo（相对路径、alt 文本和适当尺寸），ZIP 内 README 引用的本地资源必须真实随包存在，或改为明确的在线链接。简介仍准确说明 Windows 输入重映射、键鼠/触控板支持及实验边界。
- About 保持现有 WinUI 页面与 `.resw` 本地化，插入正式品牌图标，按正式软件信息组织：InputFlow、Flow your next input.、简短产品用途、真实构建版本与架构、作者/维护者、软件 MIT、品牌版权与政策、第三方声明、项目主页及问题反馈。
- 建议英文声明：`Software licensed under the MIT License.` / `Brand assets © 2026 for-nobody. All rights reserved. Use is subject to the InputFlow Brand Policy.`；中文对应语义准确，不宣称注册商标。使用真实版权归属，不在页面写死未发布版本；与联合验收卡统一版本源。
- 扩展现有 `AboutLegal_Click` 或等价实现，让 MIT、品牌政策、美术许可与第三方声明均可在离线便携包查看。保留项目 URL `https://github.com/for-nobody/input-flow` 与 Issues 入口。核对 `MainPage.xaml`、`MainPage.xaml.cs`、`LocalizationSmoke.cs`、`AppResources.cs`、双语 `.resw` 和 `InputFlow.Settings.csproj` 复制规则。验收窄窗滚动、键盘焦点、UIA/Narrator、深浅主题及 DPI 下文字/图标清晰度；不在 About 塞入详细安装步骤。

## 9. 构建与便携发行衔接

- 更新 `scripts/build-windows.ps1`、`scripts/package-release.ps1` 中必要资源校验、许可复制、PRI/manifest 内容、`package-manifest.json` 必需项及路径字段；在最终包检查主 EXE、Agent、Settings 图标、12 状态资源（若嵌入 PE，检查资源 ID/帧而非要求外置 ICO）、About 资源及法律文件。
- 保留现有 launcher 预检、framework-dependent、ZIP-only 的既定方案；包内不放 Inkscape、导出脚本依赖、源 SVG、legacy、提案图、运行时安装器或其他开发工具，除非明确有运行所需理由。开发源保留在仓库，分发物必须附适用许可。实际运行资源根据最终引用清单入包，不误删依赖。
- 本卡只产生本地品牌集成测试候选（若需要）；最终 v1.0.0 ZIP 的版本冻结、SHA-256、外部依赖、发布说明及完整回归由联合验收卡负责。将联合验收卡的许可、About、托盘、资源和打包测试补充为本卡的验收 ID/前置依赖，不制造两套互相冲突的发布规范。若联合验收已有旧候选，修改后重新冻结，不能将旧包 PASS 直接迁移为新包实测 PASS。

## 10. 分阶段实施顺序

| 阶段 | 工作 | 阶段门槛 |
|---|---|---|
| A · Audit & Policy | 资源盘点、历史授权审查、许可文件、品牌政策、提案更新、SVG 元数据 | 路径和授权范围明确；维护者审阅政策；无视觉变化 |
| B · Export & App Integration | 导出、资源编译、模板替换、窗口/任务栏/左上角、About 品牌图 | 三套 EXE 与实际 UI 使用正式资源；可复现构建 |
| C · State & Theme | 六状态纯映射、两项独立总开关、IPC 健康、暂停与状态同步、主题及句柄生命周期 | 单元/契约测试通过；安全输入行为及兼容性受控 |
| D · Native Tray Menu | 原生菜单、托盘事件、Settings/Manager 激活、双语、退出 | 菜单与实际状态一致，单实例且无自绘常驻开销 |
| E · Release-facing Integration | README/指南、About 法律入口、打包清单、整体静态与实机验证 | 本卡所有发布阻塞项关闭或经维护者明确处置；交接联合回归 |

每阶段先列实际改动和验证再进入下一阶段。允许 B/C 的依赖项小范围交叉实施，但不得跳过 A 或以模拟截图代替实际 Windows 验收。

## 11. 验收矩阵

使用 `PASS / FAIL / BLOCKED / NOT TESTED / INHERITED`，记录实际命令、退出码、工作树/候选哈希、OS build、DPI、主题、截图/日志路径。自动化与实体证据分开；禁止将未执行的实机试次记 PASS。手动锁屏、Explorer 重启、故障注入及配置迁移使用隔离环境并经操作者授权，不扰动日常 Agent、系统设置或真实用户配置。

| ID | 场景 | 通过条件 |
|---|---|---|
| B01 | MIT/品牌政策/美术许可/第三方来源/历史授权审计 | 作用域一致，旧许可不追溯撤销，政策经维护者审阅，未核实来源明确标记；发布资源无未解决权利阻塞 |
| B02 | 所有正式 SVG 元数据、目录重组及现行提案链接 | 元数据正确、渲染前后像素一致、Inkscape 可编辑、活动文档无旧 GPL 现行声明、资源映射完整 |
| B03 | 可复现导出与图标尺寸 | 主 ICO、多尺寸 12 状态 ICO/窗口资源均有效；透明度、主题及小尺寸对比清楚；缺件构建失败可诊断 |
| B04 | PE/Explorer、Launcher、Agent、Settings、实际窗口及 manifest | 无模板占位资源出现在实际运行入口；各处图标符合设计，静态/动态限制有真实证据 |
| S01 | 六状态纯函数与优先级表 | 两开关四组合、全局暂停、Warning、Error 及其叠加均确定；退出/恢复语义一致；无第七状态 |
| S02 | 普通规则总开关（含空规则/混合逐规则启用） | 关闭后普通规则不输出、触控板快捷方式仍可用；恢复原偏好；重启/升级保持正确 |
| S03 | 触控板总开关、Touch Click 默认关闭、激光笔与虚拟面板 | 关闭时安全退出并保留偏好；再开不擅自启用 Touch Click；普通规则继续工作 |
| S04 | Pause/Resume/F12，暂停期间修改开关，两开关均关闭 | 安全释放、不补发、恢复组合准确；勾选及命令文本反映真实偏好/全局暂停 |
| S05 | Settings IPC 控制/事件通道暂时断开、Agent IPC 服务受控降级与恢复 | 能观察到故障的 UI 显示 Warning；已生效功能继续运行；不可提交操作禁用；恢复后读取最新状态；Settings 正常关闭无 Warning |
| S06 | Runtime 可控致命故障、Agent 异常退出、正常退出、重新启动 | 仍存活 UI 依定义显示 Error；可安全停止；Agent 退出后不承诺持久托盘；正常退出无假 Error，恢复正确 |
| S07 | Settings/托盘双向变更、草稿冲突、快速操作、持久化失败及恢复 | 不丢草稿、不覆盖新版本、不改写逐规则偏好；已确认状态一致，失败回滚与提示正确 |
| T01 | 深色、浅色、主题检测失败、高对比度 | 正确主题图标；检测失败固定 dark；原生菜单遵循系统；图标/tooltip/窗口状态同步 |
| T02 | 右键菜单、原生勾选、键盘、Esc、双击与取消 | 顺序及语义符合第 7 节；无自绘依赖，焦点恢复与菜单关闭正常 |
| T03 | Open Settings / Open Touchpad Manager 的冷启动、已有、最小化、禁用和重复激活 | 单实例、目标窗口正确、草稿安全、不隐式启用触控板 |
| T04 | Explorer 重启、锁屏/解锁、睡眠/唤醒、通知区溢出、多显示器和 100%/125%/150%/200%（有条件覆盖） | 图标恢复，无重复或卡住的菜单、无孤立模式/输入、状态和资源持续正确；未覆盖环境如实记录 |
| T05 | 长时间空闲、频繁状态/主题切换、至少 100 次菜单打开/关闭 | 对照同环境改动前基线的 CPU、内存、线程、USER/GDI 句柄；不新增常驻进程、无持续高频轮询、无单调句柄/内存增长、无输入明显回退；记录实际数字与差异，不编造性能阈值 |
| A01 | 双语 About、品牌标识、版本和法律入口（离线） | 标语/署名一致、真实版本与架构、MIT/政策/美术许可/第三方声明可打开、链接正确，窄窗/焦点/UIA 可用 |
| D01 | 根 README、双语用户指南、当前提案、包内 README | 新标语与许可范围一致，旧标语和旧 GPL 不再是现行方案，实验状态真实，链接/图片有效 |
| P01 | 临时实际便携 ZIP 从中文/空格目录及不同工作目录启动 | 资源与许可完整，无额外运行时/导出工具、无源码绝对路径，启动器/Agent/Settings 与托盘工作正常 |
| P02 | 全部构建、契约与关键输入回归 | Rust fmt/workspace test/严格 Clippy、C# Core/Protocol、WinUI Debug/Release、双语 localization smoke、相关 Windows 实机测试、git diff --check 通过；真实测试入口以仓库现状为准 |

额外验证：对本卡影响到的普通规则按住/组合/键鼠/方向、Touch Click 禁用态、激光笔/虚拟面板模式取消、安全旁路和配置升级进行针对性复测。保留 C02 原始失败记录，不以本卡的小范围复测宣告触控板联合验收完成。

## 12. 完成条件与交付报告

- 资源与许可明确、维护者品牌图形未被无意改变，正式程序入口不再使用模板；两主题六状态与原生菜单、Settings 及已确认状态一致，开关行为安全且不破坏偏好。
- 记录所有必要资源的来源、导出、程序引用、法律文件和最终 ZIP 映射；更新双语文案及活动提案，保持文档治理一致。
- 报告变更文件、配置/协议影响（如有）、测试命令及结果、实机截图/日志、资源开销对比、未覆盖环境、历史授权待确认项、系统 Shell 限制与其他已知问题。对 release 阻塞项提供具体复验方法，不把无法验证的事项写作通过。
- 在维护者验收后更新 `docs/status/CURRENT_STATUS.md` 与双语 README 摘要，并按文档治理归档本卡及记录；将成果交接至 `TOUCHPAD_INTEGRATED_ACCEPTANCE.md`。最终候选必须从集成后的代码重新构建、打包、冻结并完整回归；只有维护者授权才发布 v1.0.0。
