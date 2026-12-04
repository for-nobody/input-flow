# InputFlow 文档归档

> [!CAUTION]
> 本目录只保存历史证据和已完成任务。任何文件中的“当前状态”“下一步”、旧路径、旧行号或旧测试
> 数量都只代表记录产生时的快照。项目当前进度只看
> [`../status/CURRENT_STATUS.md`](../status/CURRENT_STATUS.md)。

## 目录

| 目录 | 内容 |
|---|---|
| `handoffs/` | 已完成职责的文档交接和一次性执行入口 |
| `plans/` | 被当前规划取代的历史全阶段计划 |
| [品牌与原生托盘](artworks/README.md) | 原始美术设计提案、品牌集成和托盘专项的两张任务卡、执行记录与未测范围 |
| [v1.0.0 发行收口](v1.0.0-release/README.md) | 便携发行与 UI 微调母子任务、执行记录、VM 回报及保留风险 |
| [首次 CodeQL 告警审查](security-codeql-initial-review/records/SECURITY_CODEQL_INITIAL_REVIEW.md) | 两条告警的误报判定、最终处置及[任务卡](security-codeql-initial-review/tasks/SECURITY_CODEQL_INITIAL_REVIEW.md) |
| `m6/` | M6 多轮可靠性任务、修复记录和最终基线 |
| `m7/` | M7 A～E 任务、设计、执行和联合验收记录 |
| `phase-f/` | 已完成的 Phase F 实施任务、现场验收任务和最终执行记录 |
| [首版发布](first-release/FIRST_RELEASE.md) | G-PRE、H、RC、[RC-01 实施任务](first-release/patches/tasks/RC-01-WinUI3-i18n-en-US.md)、[验证记录和截图](first-release/patches/records/RC-01-WinUI3-i18n-en-US-verification.md) |
| [触控板 Stage 1～6](touchpad/README.md) | 原始设计提案、逐阶段任务与实机记录、Stage 6 最终矩阵 |
| [触控板子系统迁移](touchpad-subsystem-migration/records/TOUCHPAD_SUBSYSTEM_MIGRATION_CLOSEOUT.md) | 主窗与管理器迁移、补充验收、维护者结项决定及保留限制 |
| [Touch Click 防误触](touchpad-accidental-activation/README.md) | 第四版发行选型、结项任务卡、实机验收与代表性接触轨迹 |
| [便携包启动器](portable-launcher/tasks/PORTABLE_LAUNCHER.md) | 启动器任务卡、[干净 Windows 11 复验及执行记录](portable-launcher/records/PORTABLE_LAUNCHER.md) |
| [规则页滚动与托盘打开设置](rules-scroll-and-tray-settings/README.md) | 修复任务与 Windows 桌面证据 |
| [文档归档与任务重置](docs-maintenance/tasks/DOCS_ARCHIVE_AND_TASK_RESET.md) | 本轮文档整理的原任务卡 |

## 2026-11-29 路径对照

| 旧位置 | 新位置 |
|---|---|
| `docs/tasks/TOUCHPAD_STAGE_*.md`、`docs/records/TOUCHPAD_STAGE_*.md` | [触控板归档](touchpad/README.md)的 `tasks/` 与 `records/`，逐件按表配对 |
| `docs/tasks/FIX_RULES_SCROLL_AND_TRAY_SETTINGS.md`、`docs/records/FIX_RULES_SCROLL_AND_TRAY_SETTINGS.md` | [规则页与托盘归档](rules-scroll-and-tray-settings/README.md)的 `tasks/` 与 `records/` |
| `docs/planning/InputFlow-Touchpad-Expansion-Proposal.md` | [触控板原始设计提案](touchpad/InputFlow-Touchpad-Expansion-Proposal.md) |
| `docs/tasks/POST_RELEASE_SOAK.md` | [延期长测计划](../planning/POST_RELEASE_SOAK.md) |
| `docs/releases/patches/` | [首版 RC-01 档案](first-release/patches/)，任务和记录分别进入 `tasks/`、`records/`，六张截图随记录进入 `records/assets/` |
| `docs/tasks/DOCS_ARCHIVE_AND_TASK_RESET.md` | [归档与任务重置卡](docs-maintenance/tasks/DOCS_ARCHIVE_AND_TASK_RESET.md) |

有效 ADR、模板、构建和用户指南继续从[文档索引](../README.md)访问。ADR-000 保留原编号和适用范围，
桌面 GUI 决策的替代来源见 [ADR-004](../decisions/ADR-004-Rust常驻Agent与WinUI3设置程序.md)。

## 使用规则

- archive 用于追溯为什么作出某项修复或判断，不用于决定今天要执行什么。
- 已接受且仍有效的架构约束保留在 `docs/decisions/`，不会因为实现阶段结束而归档。
- 历史文档可以包含当时真实存在的路径和状态；顶部 archive 提示具有优先级。
- 部分早期验收日志、历史工程包和 RC 本地 ZIP 已不在当前检出。历史记录保留原路径，已入库的截图可从对应验证记录打开。
- 当前任务不得直接复制历史测试数量。需要复用证据时，明确写为“继承历史基线”并链接具体记录。
- 阶段完成时，把对应 `tasks/` 和 `records/` 文件移动到此处的里程碑目录，并更新本索引。
