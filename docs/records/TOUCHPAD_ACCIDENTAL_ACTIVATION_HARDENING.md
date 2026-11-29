# 触控板防误触与接触生命周期加固执行记录

> 阶段执行记录 · 2026-11-30（Australia/Brisbane）
>
> 当前状态为 H1 参数决策待定。Touch Click 已接入 Confidence，现场已确认单独使用 Confidence 仍有误触。

## 开工基线

- 维护者授权迁移结项并开始本任务。迁移归档保留原有已知边界和未测项。[迁移结项记录](../archive/touchpad-subsystem-migration/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md)
- `main` 与本地 `origin/main` 为 `d4aeac9a41284a5bc3b0dec0b5f2de2a2b870c77`，工作区保留上一阶段的 Settings、测试和文档改动。无适用的 `AGENTS.md`。Windows x64 `26200.9974`，沿用 Rust MSVC x64 `1.98.1`、.NET SDK `10.0.404` 与 Visual Studio 18 Build Tools。
- 当前范围受[防误触任务卡](../tasks/TOUCHPAD_ACCIDENTAL_ACTIVATION_HARDENING.md)约束。键盘时长和默认行为待 H1 数据与维护者批准，联合验收排在本阶段之后。

## H1 · 源码和设备复核

| 编号 | 实际工作树复核 |
|---|---|
| R1 | 原版 `hid::Decoder` 选首个有效手指 link，复用 `HidP_GetUsages` 读 Tip。`contact::Contact` 原有 ID、Tip 和坐标。本机候选 PTP 的 VID／PID 为 `093a:300d`，43 字节并行报告 `0x54`，手指 links 1～5 各有 Tip `0x42` 和独立 Confidence button usage `0x47`。状态位的变化另见实体采样。 |
| R2 | `Tracker` 对有效同 ID 的显式 Tip 清除才交付 Up。`gesture::Recognizer` 短触含 400 ms 边界，长触 500 ms，移动依据峰值。原版缺少置信度与键盘活动判定，短距离的低置信完整接触可成为动作。 |
| R3 | `keyboard_proc` 已规范化按放与注入标志，跳过自身标记后更新模式上下文并追踪 repeat。`numpad::INPUT_REVISION` 只在面板活动时更新，职责为面板输出保护。 |
| R4 | Touch Click 的 `Target` 比较前台与指针命中窗口，允许前台 A、命中 B 在接触期间均稳定。跨窗口有意点击依赖这一语义。候选和定时器由 Raw Input worker 驱动。 |
| R5 | `record` 将识别结果交给有界队列。Hook 线程释放队列锁后再次检查资格，再用带标记按放对执行 `SendInput`。`TapsEnabled=0`、设备按键能力、物理尺寸、代际及模式检查是现有门槛。 |

Microsoft 的规范把 Confidence 定义为设备给出的接触意图信号，Windows 11 24H2 允许中途变化。`HidP_GetUsages`
只返回当前打开的 button usages，必须结合报告 ID 和 link 的 capability 才能把缺席视为 false。AAP 的分区和系统
灵敏度便于设计对照。低级键盘 Hook 的注入标志可排除合成键，最终送达仍由实际目标消息核对。
[Precision Touchpad 协议](https://learn.microsoft.com/en-us/windows-hardware/design/component-guidelines/touchpad-windows-precision-touchpad-collection) · [HidP_GetUsages](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/hidpi/nf-hidpi-hidp_getusages) · [PTP 调校](https://learn.microsoft.com/en-us/windows-hardware/design/component-guidelines/touchpad-tuning-guidelines) · [低级键盘事件](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-kbdllhookstruct) · [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput)

历史 Stage 2／3 保留偶发零报告与重复归因不足的试次。Stage 5 观察了系统轻点改变焦点的对照。Stage 6 的 `abaa`
和后来逐触 `a/b/a` 属于不同试次。H1 将意图、报告、识别、实际输出与目标响应分别记录。[触控板归档](../archive/touchpad/README.md)

## H1 · 基线启动

交互桌面隔离程序位于 `target/touchpad-hardening/b3-627fcf5c/`。使用基线 Release Agent SHA-256
`CCD337A43128E1358277A8CE636BE105BD910D445110DA2A9EFD338AA38DD1D0`。系统 `TapsEnabled=0`。
最初精简的 Schema v8 样例缺少必需的 `panel` 字段，Agent 以空规则和关闭功能启动，见 `initial.json`。
改用仓库 v8 fixture，通过正式 IPC 启用 Touch Click 并关闭面板，`ready.json` 确认输出资格。此后才开始 B3。
`descriptor.log`、`meta.json`、`samples.ndjson` 与 A/B 双目标日志存于同目录。

## H1 · 复现与首项实施决定

- B3 基线在 01:37:03.621 观察到 A 失去前台，01:37:03.627 B 左框收到 Agent 标记的左键 Down。01:38:06.200 A 右框收到带标记左键，紧随其后原左框离焦、右框进焦。逐次意图仍须与操作者核对，累计试次计数不能单独证明误触。Agent 到期正常退出，发送 26 批，失败及丢弃为 0。
- H1 诊断副本 `trace-5b65935f/` 只增加限时观测，发送条件沿用基线。现场于 01:40:26.146 读到右侧 `id=0` 的低置信 Down。随后至 01:40:26.174 的显式 Up 均为低置信，接触持续 27.6 ms，活跃键约早于 Down 106.8 ms。旧识别器仍判 Short 并插入 2 条左键事件。原始关联见 `InputFlow/agent.log`。此试次能证伪「设备不会交付低置信接触」和「旧规则已挡住低置信完整短触」两种假设。
- 01:40:39.176 的第二次接触在同一右侧区域，Down 至匹配 Up 全程为高置信，持续 28.6 ms，活动键早于 Down 128.5 ms，亦插入 2 条左键事件。两次均复用 Contact ID 0，试次 token 分别为 1 和 2。操作者回复已记不清两次各自意图。两笔只进入机制和计时证据，不用于计算误触率或主动点击错拒率。

| 方案 | 当前机制与代价 |
|---|---|
| P0 原逻辑 | 保留现有移动和时间阈值。已观察到低置信完整短触可合成左键，稳定的前台和命中窗口也可因此改变焦点。 |
| P1 Confidence | 优先实施仅限 Touch Click 的已知低置信活动接触取消。复用 `Tracker` 清场与现有输出资格，无人工等待。未声明该字段的设备继续沿用硬件门槛，声明后的异常值单独取消。仅在释放帧报告 false 时保持匹配 Up 语义，先以实际释放数据核对。 |
| P2 键盘活动 | 对无 Confidence 或仍为 true 的擦碰有效，预计会拒绝一部分打字后立即主动点击。候选窗口从任务卡的实验网格比较，不为传感器或系统设定默认。 |
| P3 组合 | 用 P1 判定活动置信度，再用 Touch Click 专用的键盘版本保护候选和队列。候选前保护窗口结束后，旧接触也需清场。模型避开其他模式，生产窗口仅在 H1 对比并获批后启用。 |

确认的修复范围先包括报告能力、置信数据链和明确低置信活动接触。保持短触 400 ms、长触 500 ms、位移阈值、
Schema 与协议。面板和激光笔的置信过滤保留待单独实机复验。P2/P3 的默认窗口和最终验收仍待数据。

### 键盘窗口的离线对照与批准状态

H1 在隔离源码副本为 P0～P3 加入可切换的试验策略，键值不入日志。候选范围严格限制在 `100/150/200/250/300 ms`。
用两条已观测到的接触回放门槛判定。两条接触的键盘戳从 Down 到发送均未更新。这里的结果是离线预测，
其中的「允许」只表示本方案的新增条件未拒绝，实际发送还依赖原有 guard。

| 离线策略 | 低置信，键领先 106.8 ms | 高置信，键领先 128.5 ms |
|---|---|---|
| P0 | 允许 | 允许 |
| P1 | 低置信拒绝 | 允许 |
| P2／100 ms | 允许 | 允许 |
| P2／150～300 ms | 近期键盘活动拒绝 | 近期键盘活动拒绝 |
| P3／100 ms | 低置信拒绝 | 允许 |
| P3／150～300 ms | 低置信拒绝 | 近期键盘活动拒绝 |

若高置信一笔是主动轻点，则 150 ms 及以上会错拒。若是非意图擦碰，则 P1 和 100 ms 对该笔不够。现有两条样本
缺少操作者对意图的确认，不能选生产默认值。与场景相符的方向是以触控板工作线程接收时间判断 Down，Hook
发布单调键盘活动戳。即使保护期已结束，候选与队列中旧戳仍可由变化取消。限时试验副本中另用两项确定性测试
验证 `< 窗口`、`等于`、`超过`、收到报告后键戳向前推进及排队后版本变化，退出 0，详见 `h1-policy-tests.log`。
试验副本设在 `target/touchpad-hardening/h1-src/`，二进制依次选择试验模式并保持原生输出保护。

试验中的键盘活动是未注入的编辑键按下和自动重复，包括字母数字、数字区数字、标点、空格、Enter、Backspace 和 Delete。仅释放、导航键、纯修饰和功能键不刷新活动。Hook 只发布同一单调时基的最新时间戳，试验日志不含全局键值。Worker 的 Down 和已确认动作检查时间戳，定时器与发送前 guard 也检查已保存戳是否被更新。自动验证只覆盖试验窗口边界和戳更新等确定性部分。

### B5 第一轮 · Confidence 修复实机复验

使用 `target/touchpad-hardening/p1-acd3dd55/` 的生产候选，配置哈希与 B3 细粒度采样相同，`TapsEnabled=0`，面板关闭。`samples.ndjson` 于 01:49:24 记录 `contact_untrusted` 和 0 个插入事件，证明实际设备报告经过新增分支。B 的合成消息另有两组，维护者逐次确认了意图。

| 本地时间 | 操作意图 | 实际输出和焦点 | 结果 |
|---|---|---|---|
| 01:49:26.660 | 打字期间的手掌擦碰 | A 在左框收到 `1212`。距最后一笔 `WM_KEYDOWN` 到 B 收到 Agent 标记左键 Down 约 208 ms。A 失去前台，B 收到带 `0x494E5055` 的按放对。 | **FAIL**，已确认一次 Agent 误触和跨窗口焦点跳转。 |
| 01:49:41.874 | 停顿后主动轻点 B | B 收到一组带标记左键按放，A 转为后台，计数没有重复。 | 这一笔主动轻点通过。 |

这版未记录逐帧值及误触的实际 Down 时刻。最后一次键盘消息到目标点击的间隔只能用来选取实验起点。全轮试次分母、擦碰区域、零报告数和延迟样本仍不完整，所以不能从这两笔推算通过率。隔离目标在本轮重复写了 `ACTIVATED` 和 `DEACTIVATED`，以上按 HWND 与时间去重，以独立的按放消息、状态计数和操作者意图交叉核对。Agent 到期退出，共发送 2 批、4 个输入事件，失败和丢弃均为 0。`after.json` 复核隔离及日常配置 SHA-256 均与启动时相同，`TapsEnabled` 仍为 0，读回本机 `AAPThreshold=2`。

因已确认的手掌擦碰通过了 Confidence 保护，P1 无法单独满足 T1。下一轮实验从 P3 的 250 ms 条件取样，依据是这次目标消息约 208 ms 的间隔，同时测打字后马上点击与停顿后点击。250 ms 仅作为本次实验参数。

### B5 第二轮 · P3 250 ms 限时诊断

`target/touchpad-hardening/p3-trial-3d7fa6f2/` 使用同一配置和 `TapsEnabled=0`，二进制 SHA-256 为 `F58548FD32547CA69DF714D47AFBA8480F4A1F6EAD70170856D5CCF71A878111`。A 窗用 F5、F8、F10 标记擦碰、键后立即主动点击、停顿后主动点击。各行使用实际 Trace 的键盘时刻和匹配目标消息。只有操作意图得到确认时才纳入对应的验收分母。

| 布里斯班时间 | 诊断版实际结果 |
|---|---|
| 01:53:43.764 → 01:53:43.795 | F5 分组。顶部高置信 Down，键盘先于 Down 1185.21 ms。17.64 ms 后读到同 ID 的低置信释放，成功放行一组左击。A 失去前台，B 收到标记点击，后续固定数字进了 B。 |
| 01:54:06.219 | 高置信候选在 Down 后 37.13 ms 因新的键盘活动取消，诊断原因为 `keyboard_activity_during_contact`。 |
| 01:54:34.017／.442 → .468 | F5 分组内，第一笔高置信 Down 距键 41.38 ms，被 `keyboard_recent_activity` 阻止。另一笔高置信 Down 距键 465.80 ms，低置信释放后 B 收到标记按放。 |
| 01:54:44.225 → .248 | F5 分组标记后的另一笔带标记点击。Down 距键 484.72 ms，低置信释放后 B 收到标记按放。 |
| 01:55:08.859～01:55:18.794 | F8 分组。4 个中心高置信 Down 的键龄为 129.14、103.17、75.60、81.51 ms，诊断版均以近期键盘活动拒绝。A 保持前台。 |
| 01:55:28.868／01:55:36.419 | F10 分组。两个中心高置信 Down 距键分别 683.60 和 2709.21 ms，Up 仍为高置信，B 实收各一组标记点击。 |

本机同时出现了高置信接触的低置信和高置信释放。按住期间保持高置信的接触可携带低置信 tip-clear，因此不能一概在释放帧用 false 阻止动作。本机当前报告的手指集合未声明 Width/Height，可从 `descriptor.log` 复查。键后间隔、接触位置和置信度仍需用明确意图、同区域的配对样本比较。

维护者确认擦碰组做了若干次，部分会激活 B，具体次数与三笔左击各自的意图未能确认。三笔到达 B 的候选均在最近键后 300 ms 之外。01:53:43 的带标记左击还导致一段固定测试数字进入 B。擦碰组为 **FAIL**，不报逐次比例。维护者确认立即点击组做了 3 次，B 没有收到标记左击，组内主动目标交付为 **0/3**。组内有 4 笔 HID 候选，不能把 4 笔逐一指定给 3 次操作。停顿组确认做了 2 次，B 收到 2 组独立按放，组内目标交付为 **2/2**。

正式状态采样共 959 个 HID 报告，8 个完整接触，8 次短触识别，并成功插入 16 个输入事件。其中 5 对在 B 日志中核实。Agent 01:56:48 到期退出，8 批发送、0 失败、0 丢弃。复查配置哈希和 `TapsEnabled=0`，日常状态与实验启动前相同。`after.json`、`contact-summary.log`、`A.log`、`B.log` 与 `InputFlow/agent.log` 留存本轮证据。

### H1 当前决策

保留已验证的 Touch Click 活动接触置信度过滤。当前键盘保护网格不能作为生产结论：250 ms 已观察到擦碰组跑焦，且明确丢掉了打字后立即主动轻点。用 100～300 ms 复算这次三笔已送达候选，固定 Down 窗口都来不及拦截。直接扩窗会覆盖更多主动点击，并且 683.60 ms 已有一笔停顿后的主动点击成功。该证据支持保留生产参数为待定，不能据此增加跨设备固定冷却、区域禁区或将释放帧一律当作新的置信拒绝。

250 ms 轮次中，三笔擦碰组的成功短触均有低置信 tip-clear，数毫秒后同 ID 又出现低置信 Down。停顿组两笔保持高置信至释放。这一差异提出了释放帧区分意图的假设，随后用同板短触做对照。

复核释放帧的补充配对使用 `release-pair-7f64100f/` 中已关闭 P1/P2 的 P0 诊断同构建，TapsEnabled 与隔离配置和 P3 主对照相同。A 上记录了 3 个 F5 和 1 个 F8 分组标记。目标时间以 A/B 日志为准，HID 时刻和单调键龄来自 `contact-summary.log`。

| B 收到带标记左键 | HID 接触及结果 |
|---|---|
| 02:07:33.210 | F5 后新 Down 从顶部开始，距最近编辑键 1945.77 ms，接触 46.52 ms。高置信 Down、低置信 Up 后 B 激活。 |
| 02:07:43.773 | F5 后左侧 Down 距键 37.93 ms，18.19 ms 后高置信释放，B 激活。同一段还有其他触点，不能按组内消息数反推手掌次数。 |
| 02:08:07.211 | F8 后顶部 Down 距键 121.03 ms，28.38 ms 后高置信 Up，B 激活。 |
| 02:08:13.217 | 后续另一笔顶部 Down 距键 82.49 ms，36.12 ms 后高置信 Up，B 激活。 |

维护者确认 F5 的 B 激活来自手掌擦碰，F8 的 B 激活来自主动轻点。第二笔已确认的擦碰在高置信 Down 后以高置信 Up 直接触发左击，因此单用释放置信度也会漏掉误触。顶部第一笔确认擦碰距键约 1946 ms，已远超 100～300 ms 网格。相同顶部分类的主动轻点在 82.49 和 121.03 ms 均成功，网格内任一固定窗口都会挡住 82.49 ms 的主动轻点。这轮同样没有完整覆盖同区域及相同键龄的正负样本，不能据此新增顶部禁区或按位置设默认值。

配对轮次状态采样有 597 个报告、12 个完整接触和 24 个插入事件。Agent 正常到期，实际 12 批发送，失败及丢弃均为 0。02:10:22 复查进程已退出，`TapsEnabled=0`、`AAPThreshold=2`，日常与隔离配置 SHA-256 保持一致。`after.json` 保存读数。未逐笔确认的额外事件保留在原始证据中。

生产键盘默认值、H3 剩余回归及 H4 最终候选均为 **BLOCKED**。后续需逐次标记意图，复测同一物理区域的高置信擦碰和主动点击，尤其覆盖近似键龄的试次。可在隔离采样中记录相邻编辑键间隔和真实接触轨迹，验证连续打字上下文是否能提供额外区分，同时核对快速主动点击的实际送达。候选必须经维护者审阅。

### B1／B2 · 输出来源对照

`target/touchpad-hardening/b1-b2-control-0db6a45a/` 以同一双窗口依次做关闭对照。B1 无 Agent，Windows `TapsEnabled=0`。A 于 01:58:50 按 F5 标记擦碰，试验数字保留在 A，B 未在该组激活。F10 标记之后，01:59:21.283 B 收到无 Agent 标记的左键 Down，随后收到 Up 并保持前台。维护者确认了组内焦点结果。B1 擦碰对照 **PASS**，轻点阶段的硬件输出路径未单独查明。

B2 于 02:00:03 启动同一 P1 候选，隔离配置关闭 Touch Click、面板及规则。真实 IPC 为 `rule_disabled`、`output_allowed=false`。第一次标记时焦点在 B，从对照剔除。重做时 A 于 02:01:29 标记 F5，打字期间 B 未激活。A 于 02:01:39 标记 F10，B 随后于 02:01:46.184 收到无 Agent 标记的左键。维护者确认打字未激活 B，最终点击激活 B，具体是哪一步点击未逐次区分。Agent 到期正常停止，发送、失败和丢弃均为 0。B2 擦碰对照 **PASS**，最终点击仅计作无 Agent 标记的对照。

### B0／B4 · 原生轻点开启对照

`target/touchpad-hardening/b0-b4-control-5af37d74/`。维护者在 Windows 中打开单指轻点。实机读回 `TapsEnabled=4294967295`（非零）、`AAPThreshold=2`。启动脚本首次将开启值限制为 1，读到不同值后安全退出，没有启动进程。将脚本的判定改为非零后重跑，生产读取逻辑原已按非零判断。

- B0 无 Agent。A 在 02:03:33 标记擦碰、02:03:40 标记主动轻点。维护者确认两次都未激活 B，B 同期无左右键消息。原生轻点正向样本未送达，原因未分辨。该设备目前只覆盖一档系统灵敏度。
- B4 隔离 P1，02:04:22 的真实 IPC 显示 `click_enabled=true`、`output_allowed=false`、`native_tap_enabled`。02:05:10.463 B 收到无 Agent 标记的左键并成为前台，维护者确认 B 被激活。参见 `b4-post-action-status.json`，同组采样到 74 个实体 HID 报告、9 个完整接触、8 个 Short、0 个请求输出和 0 个插入。实际退出为 0 批发送、0 失败、0 丢弃。已测实体互斥路径 **PASS**，读回未知另属未测。
- 维护者用 Windows 设置恢复关闭。02:06:12 复核无隔离 Agent，`TapsEnabled=0`、`AAPThreshold=2`，日常配置及隔离配置 SHA-256 与开工一致。见同目录 `after.json`。

## H2／H3 · 已实施 Confidence 分支

- `inputflow-touchpad` 按单指 report 与 link 识别未声明、button、布尔 value 或不合法 Confidence。button 复用已成功读取的 Digitizer usages。value 解码成功后只接受 0 和 1。能力缺失与声明后的解码错误分别使用 `Unknown` 与 `DecodeError`。
- `Frame::Single(Contact)` 继续保留实际 Tip 和 ID。Touch Click 观察到低置信活动帧时，立即中断 Tracker，取消识别器并撤销尚未发送的资格。正常清场后才接受新接触。已有长触若已实际发送则不会补发或撤销。Probe 可显示匹配 Down／Up 的 Confidence，面板和激光笔沿用原接触规则。
- Windows worker 复用现有队列、代际和 `last_cancel`。Touchpad Manager 在 `ready` 状态下用双语呈现最近一次低置信或字段解码取消。原生轻点、普通键鼠以及同键双击保持现有路径。

| 矩阵 | 当前证据 |
|---|---|
| A01～A04 | **INHERITED**，既有时间临界、移动折返、显式抬手、ID 复用、Multiple 清场、Gap、斜边和凹区域回归通过。慢滑、异常设备和边界手感仍依赖 H4。 |
| A05～A08 | **INHERITED**，已有 Hook 暂停、旁路、部分注入、覆盖层、激光笔断线、配置及双语测试通过。完整的中断后旧接触与 Touch Click 发送前资格组合仍待补。 |
| A09 | 试验副本直接覆盖 Down 时间早于、等于和超过窗口边界。生产策略待定。 |
| A10 | 试验分支以清场重启候选。保护期内开始、窗口过后抬手或定时触发的完整序列 **NOT TESTED**。 |
| A11 | 真机有 Down 后新键触发的取消。定时器、Up 和活动戳同时到达的确定性组合 **NOT TESTED**。 |
| A12 | **PASS**，新增接触轨迹回归覆盖低置信起手、恢复高置信仍拒绝，以及明确清场后 ID 复用。 |
| A13 | **PASS（已测分支）**，新增解析与轨迹用例覆盖 true→false→true、声明缺失、异常、报告／link 不吻合、释放帧。兼容设备的真实 value 布局与实体多指组合 **NOT TESTED**。 |
| A14 | 试验键盘分类与注入排除已静态核对。普通重映射、自动重复、真实面板连续输出的组合 **NOT TESTED**。 |
| A15 | B1／B2 手工来源对照覆盖关闭路径。外接鼠标、物理拖动、滚动与已启用键盘保护的交互 **NOT TESTED**。 |
| A16 | P3 实机 T4 已取证。完整双触、长触、修饰键组合和自动边界用例 **NOT TESTED**。 |
| A17 | 活动戳与模式切换、锁屏、睡眠或重连的专项交互 **NOT TESTED**。 |
| A18 | 试验副本验证已保存戳变化后拒绝。Hook 最终发送路径和队列取出后的完整竞态序列 **NOT TESTED**。 |
| A19 | P1／P3 实机目标消息覆盖跨窗口操作及跑焦。专用自动前台／命中 guard 组合 **NOT TESTED**。 |
| A20 | 既有识别器通过 Long 只触发一次、抬手不补短触的测试。加上已送达状态、Confidence 及键盘变化的组合 **NOT TESTED**。 |

## H5 · 构建与真实管道

将源码复制到 `target/touchpad-hardening/verified-src/`，用本机缓存还原 Debug 与 Release 后，运行
`scripts/build-windows.ps1 -SkipRestore`。工作区 Rust 215 项通过，1 项默认为 ignored。fmt、严格 Clippy、Probe、
Release Agent、WinUI 双配置及四组英中冒烟均通过。协议 7 项、Settings Core 25 项，582 个双语资源键、148 个
`x:Uid`。WinUI Debug 和 Release 均为零警告与错误。单独 `cargo test --locked --offline --manifest-path experiments/touchpad-probe/Cargo.toml`
通过 4 项。在用户交互桌面补跑原 ignored 的非激活覆盖层用例，1 项通过。

当前 Release Agent SHA-256 为 `8D3FAFBAFC0AD591F940EAC862615A54B4152BA84A36D89416587C10758A68CD`。
同一构建真实 IPC `--live`、`--live-panel`、`--live-closeout` 均退出 0。隔离试次的配置前后哈希在
`live-confidence/meta.json`。查看 `confidence-build.log`、`restore.log`、`touchpad-probe-tests.log`、
`p1-acd3dd55/interactive-overlay.log` 和 `live-confidence/` 的协议、Core 与 Agent 日志，均位于
`target/touchpad-hardening/`。

`cargo test --locked --offline -p inputflow-touchpad -p inputflow-windows` 独立复跑通过 18＋34 项，1 项默认忽略，退出 0。初次定向编译的测试形参误用了空指针，修正为 HID preparsed data 的 `isize` 类型后再跑。`confidence-targeted-tests.log` 保留通过结果。

双语取消原因措辞最终调整后，再次运行 `scripts/build-windows.ps1 -SkipRestore`，完整退出码为 0，见 `confidence-final-exit.log` 和 `confidence-final-exit-code.txt`。第一次复跑的外层启动器在构建日志结束后仍等待子进程。关闭该等待任务，并用禁用 MSBuild 节点复用的独立命令取得最终退出码。Release Agent 哈希与实机测试的二进制相同。

`git diff --check` 退出 0。规则限定的 Markdown 清单共 80 条，均在约定位置，活动文档无旧路径。核查 10 份入口、任务及归档文档的 94 条本地链接，无缺失。15 个已修改的源文件与联合构建的隔离副本 SHA-256 相同。

## 待完成的实体对照和验收

在同一台电脑上使用隔离配置、相同的实验窗口和系统灵敏度。用物理按压或外接鼠标让 A 左框获得焦点，将指针移到 B 左框或 A 的另一框。逐次标记开始，操作完成后确认意图、实际焦点、文本落点和实际动作数。打字只使用固定串 `12121212`。需中断时按 F12，结束后退出隔离 Agent 并复核配置 SHA-256、Windows 轻点设置和系统灵敏度。轻点设置需要维护者在 Windows 中操作并恢复。

| 对照 | 可重复步骤与当前状态 |
|---|---|
| B0 | Agent 退出，Windows 单指轻点开启，保留原灵敏度。**完成一次参考对照**，打字和主动轻点均未激活 B，原生正向结果需复测。 |
| B1 | 保持 Agent 退出和 Windows 单指轻点关闭。**已完成一轮**，擦碰未跳焦，主动点击激活 B，目标消息无 Agent 标签。 |
| B2 | 保持 Windows 单指轻点关闭，隔离 Agent 关闭 Touch Click、面板和无关规则。**已完成一轮有效擦碰对照**，焦点稳定，Agent 发送 0，最终无标记点击激活 B。 |
| B3 | Touch Click 开启且 Windows 单指轻点关闭。**已确认复现**，P0 配对版有带 Agent 标签的手掌擦碰左击与焦点变化。正式 H4 样本量待补。 |
| B4 | Touch Click 和 Windows 单指轻点同时开启。**PASS（已测的实体开启路径）**，无 Agent 合成输出，维护者已恢复系统设置。读回未知 **NOT TESTED**。 |
| B5 | 保持 Touch Click 打开、Windows 单指轻点关闭，使用与 B3 相同的意图标签和操作数。**P1 和 P3 250 ms 的擦碰组 FAIL，最终方案待定**。 |

| 样本 | 当前结论和剩余操作 |
|---|---|
| T1 | P1、P3 250 ms 的擦碰均 **FAIL**。固定指针并连续打字，每次手掌短擦一次，中心、顶部和侧边各约 10 次。逐次标记意图及 HID 关联。 |
| T2 | **NOT TESTED**。每版做 15 次打字中手掌停留再抬起，其中覆盖长触 deadline。 |
| T3 | 试验版已出现接触中新键取消，完整矩阵 **NOT TESTED**。先接触再打一个键，分别在短触范围内及长触 deadline 后抬起做对照，共 15 次。 |
| T4 | P1 停顿后 1 次交付，P3 250 ms 立即点击 **0/3**、停顿后 **2/2**。先打一个键再主动轻点 B，每个选定间隔桶至少 10 次，以实际键盘至接触 Down 间隔归桶。 |
| T5 | **NOT TESTED**。分别按住 Ctrl、Shift 轻点，再用外接鼠标点击、物理按压拖动、双指滚动各做 10 次，记录实际目标行为和输入标签。 |
| T6 | **NOT TESTED**。数字、媒体和自定义面板分别输入固定内容，激光笔连续落指划线和切模式至少 10 次。包含跨区、Gap 回返和旧接触抬手。 |
| T7 | **NOT TESTED**。做两组各 5 分钟自然打字，维护者记录实际手掌接触、主动点击、跑焦和试验串落点。对照同硬件的 B3、B5，登记未收到 HID 的试次。 |
| 中断和恢复 | **本阶段 NOT TESTED**。在每个可用场景保持实际接触，依次分开执行切层、切模式、Esc、F12、录制、配置应用和 Win+L。恢复后先抬起旧接触，再用第一次双击 F9 及新触摸验证。分别记录每类至少 3 次。睡眠、设备断开依可用硬件实测。 |

正式 H4 的 B3/B5 配对、区域／中断矩阵、可关联延迟及相同工作负载的 CPU、内存、线程、句柄比较仍为 **NOT TESTED**。提交参数前需要明示实际样本的误触及主动错拒分母，待维护者批准后才进入生产实现与相应的 H3 回归。
